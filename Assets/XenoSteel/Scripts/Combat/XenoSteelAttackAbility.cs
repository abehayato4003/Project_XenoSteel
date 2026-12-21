using System.Collections.Generic;
using System.Threading.Tasks;
using TurnBasedStrategyFramework.Common.Cells;
using TurnBasedStrategyFramework.Common.Controllers;
using TurnBasedStrategyFramework.Common.Controllers.GridStates;
using TurnBasedStrategyFramework.Common.Units;
using TurnBasedStrategyFramework.Common.Units.Abilities;
using TurnBasedStrategyFramework.Unity.Highlighters;
using TurnBasedStrategyFramework.Unity.Units;
using TurnBasedStrategyFramework.Unity.Units.Abilities;
using UnityEngine;
using XenoSteel.Core;
using XenoSteel.Information;

namespace XenoSteel.Combat
{
    public class XenoSteelAttackAbility : Ability
    {
        private SkillData _currentSkill;
        private HashSet<IUnit> _attackableUnits;
        private HashSet<ICell> _cellsInRange;
        private HashSet<ICell> _hoveredEffectCells;
        private ICell _highlightedTargetCell;
        private IGridController _gridController;
        private TaskCompletionSource<bool> _stateCleanupCompleted;
        private bool _deferRangeDisplay;

        public SkillData CurrentSkill => _currentSkill;

        [SerializeField]
        private XenoSteelAttackPresentation attackPresentation;

        [SerializeField]
        private XenoSteelInformationManager informationManager;

        public override void Initialize(IGridController gridController)
        {
            base.Initialize(gridController);
            _gridController = gridController;
            _currentSkill = null;
            _attackableUnits = null;
            _cellsInRange = null;
            _hoveredEffectCells = null;
            _highlightedTargetCell = null;
            _stateCleanupCompleted = null;
            _deferRangeDisplay = false;
        }

        public override void OnAbilitySelected(IGridController gridController)
        {
            _gridController = gridController;
        }

        public async Task SetCurrentSkill(SkillData skill)
        {
            if (skill == null ||
                _gridController == null ||
                UnitReference == null ||
                UnitReference.CurrentCell == null ||
                (skill.targetType == SkillTargetType.Cell &&
                 skill.targetMode != TargetMode.AllInRange))
            {
                return;
            }

            await ClearRangeHighlights();
            _currentSkill = skill;

            if (skill.targetType == SkillTargetType.Unit)
            {
                _attackableUnits = new HashSet<IUnit>(
                    XenoSteelAttackTargeting.GetAttackableTargets(
                        UnitReference,
                        skill,
                        _gridController
                    )
                );
            }

            if (skill.targetType != SkillTargetType.None)
            {
                _cellsInRange = new HashSet<ICell>(
                    XenoSteelAttackTargeting.GetReachableCells(
                        UnitReference,
                        skill,
                        _gridController
                    )
                );

            }

            _deferRangeDisplay = true;
            bool leavingSelectedState =
                _gridController.GridState is GridStateUnitSelected;

            if (leavingSelectedState)
            {
                _stateCleanupCompleted = new TaskCompletionSource<bool>(
                    TaskCreationOptions.RunContinuationsAsynchronously
                );
            }

            // Selecting a skill switches the active ability so MoveAbility no
            // longer redraws its range or intercepts cell clicks.
            _gridController.GridState =
                new GridStateUnitSelected(UnitReference, this);

            if (_stateCleanupCompleted != null)
            {
                await _stateCleanupCompleted.Task;
                await Awaitable.NextFrameAsync();
                _stateCleanupCompleted = null;
            }

            var cellsToClear = new HashSet<ICell>(
                _gridController.CellManager.GetCells()
            );
            if (cellsToClear.Count > 0)
            {
                await _gridController.CellManager.UnMark(cellsToClear);
            }

            _deferRangeDisplay = false;
            if (skill.targetType != SkillTargetType.None &&
                _cellsInRange != null &&
                _cellsInRange.Count > 0)
            {
                await _gridController.CellManager.MarkAsReachable(_cellsInRange);
            }
        }

        public async Task ClearCurrentSkill()
        {
            await ClearRangeHighlights();
            _currentSkill = null;

            if (_gridController != null)
            {
                _gridController.GridState = new GridStateAwaitInput();
            }
        }

        private async Task ClearRangeHighlights()
        {
            if (_gridController != null && _hoveredEffectCells != null)
            {
                await _gridController.CellManager.UnMark(_hoveredEffectCells);
            }

            if (_gridController != null && _cellsInRange != null)
            {
                await _gridController.CellManager.UnMark(_cellsInRange);
            }

            _cellsInRange = null;
            _attackableUnits = null;
            _hoveredEffectCells = null;
            _highlightedTargetCell = null;
        }

        public override async void Display(IGridController gridController)
        {
            if (_currentSkill == null ||
                _currentSkill.targetType == SkillTargetType.None ||
                _deferRangeDisplay ||
                _cellsInRange == null ||
                _cellsInRange.Count == 0)
            {
                return;
            }

            await gridController.CellManager.MarkAsReachable(_cellsInRange);
        }

        public override void CleanUp(IGridController gridController)
        {
            if (_stateCleanupCompleted != null)
            {
                _stateCleanupCompleted.TrySetResult(true);
                return;
            }

            if (_cellsInRange != null)
            {
                gridController.CellManager.UnMark(_cellsInRange);
            }

            if (_hoveredEffectCells != null)
            {
                gridController.CellManager.UnMark(_hoveredEffectCells);
            }

            _cellsInRange = null;
            _attackableUnits = null;
            _hoveredEffectCells = null;
            _highlightedTargetCell = null;
        }

        public override async void OnUnitClicked(
            IUnit unit,
            IGridController gridController)
        {
            if (_currentSkill == null ||
                _currentSkill.targetType != SkillTargetType.Unit ||
                UnitReference == null ||
                UnitReference.ActionPoints <= 0 ||
                _attackableUnits == null ||
                !_attackableUnits.Contains(unit))
            {
                return;
            }

            await ExecuteUnitSkill(unit, _currentSkill, gridController);
        }

        public override async void OnCellClicked(
            ICell cell,
            IGridController gridController)
        {
            if (_currentSkill == null ||
                _currentSkill.targetType != SkillTargetType.Cell ||
                UnitReference == null ||
                UnitReference.ActionPoints <= 0 ||
                _cellsInRange == null ||
                !_cellsInRange.Contains(cell) ||
                XenoSteelAttackTargeting.IsObstacleCell(cell) ||
                !XenoSteelAttackTargeting.IsCellInRange(
                    UnitReference.CurrentCell,
                    cell,
                    _currentSkill
                ))
            {
                return;
            }

            await ExecuteCellSkill(cell, _currentSkill, gridController);
        }

        public override async void OnCellHighlighted(
            ICell cell,
            IGridController gridController)
        {
            if (XenoSteelAttackTargeting.IsObstacleCell(cell))
            {
                await gridController.CellManager.UnMarkAsHighlighted(cell);
                return;
            }

            if (_currentSkill == null ||
                _currentSkill.targetType == SkillTargetType.None ||
                _cellsInRange == null ||
                !_cellsInRange.Contains(cell))
            {
                return;
            }

            if (_currentSkill.targetType == SkillTargetType.Cell)
            {
                if (_highlightedTargetCell != null &&
                    _highlightedTargetCell != cell)
                {
                    await ClearHoveredEffectRange();
                }

                _highlightedTargetCell = cell;
                _hoveredEffectCells = new HashSet<ICell>(
                    XenoSteelAttackTargeting.GetCellTargetRangeCells(
                        cell,
                        _currentSkill,
                        gridController
                    )
                );

                foreach (var effectCell in _hoveredEffectCells)
                {
                    await ApplySkillTargetHighlight(effectCell);
                }

                return;
            }

            await gridController.CellManager.MarkAsReachable(cell);
            await ApplySkillTargetHighlight(cell);
        }

        public override async void OnCellDehighlighted(
            ICell cell,
            IGridController gridController)
        {
            if (_currentSkill == null ||
                _currentSkill.targetType == SkillTargetType.None ||
                XenoSteelAttackTargeting.IsObstacleCell(cell))
            {
                return;
            }

            if (_currentSkill.targetType == SkillTargetType.Cell)
            {
                if (cell == _highlightedTargetCell)
                {
                    await ClearHoveredEffectRange();
                    if (_cellsInRange != null)
                    {
                        await gridController.CellManager.MarkAsReachable(
                            _cellsInRange
                        );
                    }
                }

                return;
            }

            if (_cellsInRange == null || !_cellsInRange.Contains(cell))
            {
                return;
            }

            await gridController.CellManager.UnMarkAsHighlighted(cell);
            await gridController.CellManager.MarkAsReachable(cell);
        }

        private async Task ClearHoveredEffectRange()
        {
            if (_gridController != null && _hoveredEffectCells != null)
            {
                await _gridController.CellManager.UnMark(_hoveredEffectCells);
            }

            _hoveredEffectCells = null;
            _highlightedTargetCell = null;
        }

        private static async Task ApplySkillTargetHighlight(ICell cell)
        {
            var cellComponent = cell as Component;
            if (cellComponent == null)
            {
                return;
            }

            Transform marker = cellComponent.transform.Find(
                "Highlighters/MarkAsSkillTarget"
            );
            var highlighter = marker != null
                ? marker.GetComponent<RendererHighlighter>()
                : null;

            if (highlighter != null)
            {
                await highlighter.Apply(null);
            }
        }

        private async Task<bool> ExecuteUnitSkill(
            IUnit selectedTarget,
            SkillData skill,
            IGridController gridController)
        {
            if (selectedTarget == null ||
                skill == null ||
                skill.targetType != SkillTargetType.Unit ||
                gridController == null ||
                UnitReference == null ||
                UnitReference.ActionPoints <= 0)
            {
                return false;
            }

            var attackerUnit = UnitReference as Unit;
            var attackerInitiative = attackerUnit != null
                ? attackerUnit.GetComponent<XenoSteelInitiative>()
                : null;
            var turnResolver =
                gridController.TurnResolver as XenoSteelTurnResolver;

            if (attackerInitiative == null ||
                attackerInitiative.Stats == null ||
                turnResolver == null)
            {
                return false;
            }

            var affectedTargets = XenoSteelAttackTargeting.GetAffectedTargets(
                UnitReference,
                selectedTarget,
                skill,
                gridController
            );

            if (affectedTargets.Count == 0 ||
                !attackerInitiative.Stats.CanConsumeEN(skill.energyCost) ||
                !attackerInitiative.Stats.ConsumeEN(skill.energyCost))
            {
                return false;
            }

            foreach (IUnit target in affectedTargets)
            {
                var targetUnit = target as Unit;
                if (targetUnit == null || targetUnit.Health <= 0)
                {
                    continue;
                }

                var targetInitiative =
                    targetUnit.GetComponent<XenoSteelInitiative>();
                if (targetInitiative == null || targetInitiative.Stats == null)
                {
                    continue;
                }

                if (attackPresentation != null)
                {
                    await attackPresentation.PlayAttackPresentation(
                        skill.presentation
                    );
                }

                await UnitReference.HumanExecuteAbility(
                    new XenoSteelAttackCommand(
                        target,
                        (int)attackerUnit.ActionPoints
                    ),
                    gridController
                );

                ExecuteEffects(
                    skill,
                    new XenoSteelEffectContext(
                        UnitReference,
                        target,
                        null,
                        gridController,
                        turnResolver,
                        informationManager,
                        turnResolver.CurrentRound
                    )
                );
            }

            gridController.EndTurn();
            return true;
        }

        private async Task<bool> ExecuteCellSkill(
            ICell targetCell,
            SkillData skill,
            IGridController gridController)
        {
            if (skill == null ||
                skill.targetType != SkillTargetType.Cell ||
                gridController == null ||
                UnitReference == null ||
                UnitReference.ActionPoints <= 0 ||
                skill.targetMode != TargetMode.AllInRange ||
                targetCell == null ||
                XenoSteelAttackTargeting.IsObstacleCell(targetCell) ||
                !XenoSteelAttackTargeting.IsCellInRange(
                    UnitReference.CurrentCell,
                    targetCell,
                    skill
                ))
            {
                return false;
            }

            var context = CreateEffectContext(null, targetCell, gridController);
            if (context == null || !TryConsumeSkillEnergy(skill))
            {
                return false;
            }

            var affectedCells = new HashSet<ICell>(
                XenoSteelAttackTargeting.GetCellTargetRangeCells(
                    targetCell,
                    skill,
                    gridController
                )
            );
            var affectedUnits = new List<IUnit>();
            foreach (var enemy in gridController.UnitManager.GetEnemyUnits(
                         UnitReference.PlayerNumber))
            {
                if (enemy != null &&
                    enemy.CurrentCell != null &&
                    affectedCells.Contains(enemy.CurrentCell))
                {
                    affectedUnits.Add(enemy);
                }
            }

            if (affectedUnits.Count == 0)
            {
                ExecuteEffects(skill, context);
            }
            else
            {
                foreach (var affectedUnit in affectedUnits)
                {
                    ExecuteEffects(
                        skill,
                        CreateEffectContext(
                            affectedUnit,
                            targetCell,
                            gridController
                        )
                    );
                }
            }

            await UnitReference.HumanExecuteAbility(
                new XenoSteelCellSkillCommand((int)UnitReference.ActionPoints),
                gridController
            );
            gridController.EndTurn();
            return true;
        }

        public async void ConfirmCurrentSkill()
        {
            SkillData skill = _currentSkill;
            if (skill == null ||
                skill.targetType != SkillTargetType.None ||
                UnitReference == null ||
                UnitReference.ActionPoints <= 0)
            {
                return;
            }

            var context = CreateEffectContext(null, null, _gridController);
            if (context == null || !TryConsumeSkillEnergy(skill))
            {
                return;
            }

            ExecuteEffects(skill, context);
            await UnitReference.HumanExecuteAbility(
                new XenoSteelCellSkillCommand((int)UnitReference.ActionPoints),
                _gridController
            );
            _gridController.EndTurn();
        }

        private XenoSteelEffectContext CreateEffectContext(
            IUnit target,
            ICell targetCell,
            IGridController gridController)
        {
            var turnResolver =
                gridController != null
                    ? gridController.TurnResolver as XenoSteelTurnResolver
                    : null;

            if (UnitReference == null || turnResolver == null)
            {
                return null;
            }

            return new XenoSteelEffectContext(
                UnitReference,
                target,
                targetCell,
                gridController,
                turnResolver,
                informationManager,
                turnResolver.CurrentRound
            );
        }

        private bool TryConsumeSkillEnergy(SkillData skill)
        {
            var attackerUnit = UnitReference as Unit;
            var initiative = attackerUnit != null
                ? attackerUnit.GetComponent<XenoSteelInitiative>()
                : null;

            return skill != null &&
                   initiative != null &&
                   initiative.Stats != null &&
                   initiative.Stats.CanConsumeEN(skill.energyCost) &&
                   initiative.Stats.ConsumeEN(skill.energyCost);
        }

        private static void ExecuteEffects(
            SkillData skill,
            XenoSteelEffectContext context)
        {
            if (skill.effects == null)
            {
                return;
            }

            foreach (var effect in skill.effects)
            {
                effect?.Execute(context);
            }
        }

        public async Task<bool> ExecuteAISkill(
            SkillData skill,
            IUnit selectedTarget,
            IGridController gridController)
        {
            if (skill == null ||
                skill.targetType != SkillTargetType.Unit ||
                selectedTarget == null)
            {
                return false;
            }

            _currentSkill = skill;
            return await ExecuteUnitSkill(
                selectedTarget,
                skill,
                gridController
            );
        }
    }
}
