using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using TurnBasedStrategyFramework.Common.AI.BehaviourTrees;
using TurnBasedStrategyFramework.Common.Controllers;
using TurnBasedStrategyFramework.Common.Units;

using XenoSteel.Combat;
using XenoSteel.Core;
using XenoSteel.Information;
using XenoSteel.Units;

using UnityEngine;

namespace XenoSteel.AI
{
    public class XenoSteelAIAttackActionNode : ITreeNode
    {
        private const float AlternativeSkillSelectionChance = 0.3f;

        private readonly IUnit _unit;
        private readonly IGridController _gridController;

        private class AttackCandidate
        {
            public SkillData Skill;
            public IUnit Target;
            public int Damage;
        }

        public XenoSteelAIAttackActionNode(
            IUnit unit,
            IGridController gridController)
        {
            _unit = unit;
            _gridController = gridController;
        }

        public async Task<bool> Execute(bool debugMode)
        {
            if (_unit.ActionPoints <= 0)
            {
                return false;
            }

            var unit =
                _unit as TurnBasedStrategyFramework.Unity.Units.Unit;

            if (unit == null)
            {
                return false;
            }

            var initiative =
                unit.GetComponent<XenoSteelInitiative>();

            if (initiative == null ||
                initiative.UnitData == null ||
                initiative.UnitData.skills == null ||
                initiative.UnitData.skills.Length == 0 ||
                initiative.Stats == null)
            {
                return false;
            }

            var attackAbility =
                unit.GetComponent<XenoSteelAttackAbility>();

            if (attackAbility == null)
            {
                return false;
            }

            var enemyInformationManager =
                UnityEngine.Object.FindFirstObjectByType<
                    XenoSteelEnemyInformationManager>();

            if (enemyInformationManager == null)
            {
                return false;
            }

            var enemyUnits =
                _gridController.UnitManager.GetEnemyUnits(
                    _unit.PlayerNumber
                )
                .Where(target => HasCurrentVisualInformation(
                    enemyInformationManager,
                    target
                ))
                .ToList();

            if (enemyUnits.Count == 0)
            {
                return false;
            }

            var candidates =
                new List<AttackCandidate>();

            // ----------------------------------------
            // Skill × Target の候補を作る
            // ----------------------------------------

            foreach (var skill in initiative.UnitData.skills)
            {
                if (skill == null)
                {
                    continue;
                }

                if (skill.targetType != SkillTargetType.Unit)
                {
                    continue;
                }

                // EN不足
                if (!initiative.Stats.CanConsumeEN(
                        skill.energyCost))
                {
                    continue;
                }

                // DamageEffectを取得
                var damageEffects =
                    skill.effects?
                        .OfType<XenoSteelDamageEffect>()
                        .ToList();

                // ダメージを与えないSkillは
                // このAttackActionNodeでは使用しない
                if (damageEffects == null || damageEffects.Count == 0)
                {
                    continue;
                }

                // 実際に攻撃可能な対象を取得
                var attackableTargets =
                    XenoSteelAttackTargeting
                        .GetAttackableTargets(
                            _unit,
                            skill,
                            _gridController
                        );

                var evaluatedLineDirections =
                    new HashSet<Vector2Int>();

                bool evaluatedCircleAllInRange = false;

                foreach (var target in attackableTargets)
                {
                    if (target == null)
                    {
                        continue;
                    }

                    if (!enemyUnits.Contains(target))
                    {
                        continue;
                    }

                    if (skill.targetMode == TargetMode.AllInRange &&
                        skill.rangeShape == RangeShape.Circle)
                    {
                        if (evaluatedCircleAllInRange)
                        {
                            continue;
                        }

                        evaluatedCircleAllInRange = true;
                    }
                    else if (skill.targetMode == TargetMode.AllInRange &&
                             skill.rangeShape == RangeShape.Line)
                    {
                        int dx = target.CurrentCell.GridCoordinates.x -
                                 _unit.CurrentCell.GridCoordinates.x;
                        int dy = target.CurrentCell.GridCoordinates.y -
                                 _unit.CurrentCell.GridCoordinates.y;

                        Vector2Int direction =
                            Mathf.Abs(dx) >= Mathf.Abs(dy)
                                ? new Vector2Int(dx > 0 ? 1 : -1, 0)
                                : new Vector2Int(0, dy > 0 ? 1 : -1);

                        if (!evaluatedLineDirections.Add(direction))
                        {
                            continue;
                        }
                    }

                    var targetUnit =
                        target as TurnBasedStrategyFramework
                            .Unity.Units.Unit;

                    if (targetUnit == null)
                    {
                        continue;
                    }

                    var targetInitiative =
                        targetUnit.GetComponent<XenoSteelInitiative>();

                    if (targetInitiative == null ||
                        targetInitiative.Stats == null)
                    {
                        continue;
                    }

                    var affectedTargets =
                        XenoSteelAttackTargeting.GetAffectedTargets(
                            _unit,
                            target,
                            skill,
                            _gridController
                        );

                    int damage = 0;

                    foreach (var affectedTarget in affectedTargets)
                    {
                        // 範囲内にいるが共有情報で現在位置を確認できていない
                        // ユニットは、AIの予測ダメージに含めない。
                        if (!enemyUnits.Contains(affectedTarget))
                        {
                            continue;
                        }

                        var affectedUnit =
                            affectedTarget as TurnBasedStrategyFramework
                                .Unity.Units.Unit;

                        if (affectedUnit == null)
                        {
                            continue;
                        }

                        var affectedInitiative =
                            affectedUnit.GetComponent<XenoSteelInitiative>();

                        if (affectedInitiative == null ||
                            affectedInitiative.Stats == null)
                        {
                            continue;
                        }

                        foreach (var damageEffect in damageEffects)
                        {
                            damage +=
                                XenoSteelDamageCalculator.CalculateDamage(
                                    initiative.Stats,
                                    damageEffect.power,
                                    affectedInitiative.Stats
                                );
                        }
                    }

                    candidates.Add(
                        new AttackCandidate
                        {
                            Skill = skill,
                            Target = target,
                            Damage = damage
                        }
                    );
                }
            }

            // 攻撃候補がなければ攻撃しない
            if (candidates.Count == 0)
            {
                return false;
            }

            // ----------------------------------------
            // Skillごとに最も有効な対象候補を残す。
            // ----------------------------------------

            var bestCandidatePerSkill = candidates
                .GroupBy(candidate => candidate.Skill)
                .Select(group => group
                    .OrderByDescending(candidate => candidate.Damage)
                    .First())
                .OrderByDescending(candidate => candidate.Damage)
                .ToList();

            // ----------------------------------------
            // 通常は予測ダメージが最大のSkillを選ぶ。
            // 別Skillの候補がある場合、30%で最良以外から均等に選ぶ。
            // ----------------------------------------

            AttackCandidate selectedCandidate = bestCandidatePerSkill[0];
            bool selectedAlternativeSkill = false;

            if (bestCandidatePerSkill.Count > 1 &&
                Random.value < AlternativeSkillSelectionChance)
            {
                int alternativeIndex = Random.Range(
                    1,
                    bestCandidatePerSkill.Count
                );
                selectedCandidate = bestCandidatePerSkill[alternativeIndex];
                selectedAlternativeSkill = true;
            }

            // ----------------------------------------
            // 選択された攻撃を実行
            // ----------------------------------------

            if (debugMode && XenoSteelUnitVisibility.CanPresent(_unit))
            {
                Debug.Log(
                    $"AI Selected Skill: {selectedCandidate.Skill.skillName}, " +
                    $"PredictedDamage={selectedCandidate.Damage}, " +
                    $"Selection={(selectedAlternativeSkill ? "Alternative" : "BestEstimate")}"
                );
            }

            return await attackAbility.ExecuteAISkill(
                selectedCandidate.Skill,
                selectedCandidate.Target,
                _gridController
            );
        }

        private static bool HasCurrentVisualInformation(
            XenoSteelEnemyInformationManager informationManager,
            IUnit target)
        {
            if (informationManager == null ||
                target == null ||
                target.CurrentCell == null ||
                !informationManager.TryGetInformation(
                    target,
                    out var information
                ))
            {
                return false;
            }

            return information.Source == XenoSteelInformationSource.Visual &&
                   information.State ==
                       XenoSteelEnemyInformationState.Confirmed &&
                   information.LastKnownCell.x ==
                       target.CurrentCell.GridCoordinates.x &&
                   information.LastKnownCell.y ==
                       target.CurrentCell.GridCoordinates.y;
        }
    }
}
