using System.Collections.Generic;
using System.Linq;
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
    // TBSFの盤面入力に加え、ボタンなどからのEndTurnも発動中は遮断する。
    internal sealed class SkillExecutionState : GridStateBlockInput
    {
        public override void EndTurn(GridController gridController, bool isNetworkInvoked = false) { }
    }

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

        public bool IsExecuting => _gridController?.GridState is SkillExecutionState;

        public SkillData CurrentSkill => _currentSkill;

        [SerializeField]
        private XenoSteelAttackPresentation attackPresentation;

        [SerializeField]
        private XenoSteelInformationManager informationManager;

        public override void Initialize(IGridController gridController)
        {
            base.Initialize(gridController);
            if (informationManager == null && UnitReference?.PlayerNumber == 0)
                informationManager = FindFirstObjectByType<XenoSteelInformationManager>();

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
            if (IsExecuting || skill == null ||
                _gridController == null ||
                UnitReference == null ||
                UnitReference.CurrentCell == null ||
                (skill.targetType == SkillTargetType.Cell &&
                 skill.targetMode != TargetMode.AllInRange))
            {
                return;
            }

            await ClearRangeHighlights();
            if (IsExecuting)
                return;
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
            if (IsExecuting)
                return;

            await ClearRangeHighlights();
            if (IsExecuting)
                return;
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

            await ExecuteSkill(_currentSkill, unit, null, gridController);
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

            await ExecuteSkill(_currentSkill, null, cell, gridController);
        }

        // 機体のCollider上ではセルにポインターイベントが届かない。
        public override void OnUnitHighlighted(IUnit unit, IGridController gridController)
        {
            if (unit?.CurrentCell != null && _attackableUnits?.Contains(unit) == true &&
                XenoSteelUnitVisibility.CanPresent(unit))
            {
                OnCellHighlighted(unit.CurrentCell, gridController);
            }
        }

        public override void OnUnitDehighlighted(IUnit unit, IGridController gridController)
        {
            if (unit?.CurrentCell != null && _attackableUnits?.Contains(unit) == true)
                OnCellDehighlighted(unit.CurrentCell, gridController);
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
                ? marker.GetComponent<Highlighter>()
                : null;

            if (highlighter != null)
            {
                await highlighter.Apply(null);
            }
        }

        public async void ConfirmCurrentSkill()
        {
            if (_currentSkill != null && _currentSkill.targetType == SkillTargetType.None)
                await ExecuteSkill(_currentSkill, null, null, _gridController);
        }

        public Task<bool> ExecuteAISkill(
            SkillData skill, IUnit selectedTarget, IGridController gridController,
            ICell targetCell = null)
        {
            return ExecuteSkill(skill, selectedTarget, targetCell, gridController);
        }

        private List<IUnit> ResolveTargets(
            SkillData skill, IUnit selected, ICell cell, IGridController grid)
        {
            switch (skill.targetType)
            {
                case SkillTargetType.Unit:
                    if (selected == null || selected.PlayerNumber == UnitReference.PlayerNumber ||
                        selected.Health <= 0 || !XenoSteelAttackTargeting.IsCellInRange(
                            UnitReference.CurrentCell, selected.CurrentCell, skill))
                        return null;

                    var targets = XenoSteelAttackTargeting.GetAffectedTargets(
                        UnitReference, selected, skill, grid);
                    return targets.Count == 0 ? null : targets.Distinct().ToList();

                case SkillTargetType.Cell:
                    if (skill.targetMode != TargetMode.AllInRange ||
                        !XenoSteelAttackTargeting.IsCellInRange(UnitReference.CurrentCell, cell, skill))
                        return null;

                    var cells = new HashSet<ICell>(
                        XenoSteelAttackTargeting.GetCellTargetRangeCells(cell, skill, grid));
                    return grid.UnitManager.GetEnemyUnits(UnitReference.PlayerNumber)
                        .Where(enemy => enemy?.CurrentCell != null && cells.Contains(enemy.CurrentCell))
                        .Distinct().ToList();

                case SkillTargetType.None:
                    return new List<IUnit>();

                default:
                    return null;
            }
        }

        private async Task<bool> ExecuteSkill(
            SkillData skill, IUnit selected, ICell cell, IGridController grid)
        {
            var user = UnitReference as Unit;
            if (skill == null || grid == null || user == null || user.ActionPoints <= 0 ||
                user.Health <= 0 || grid.TurnContext.PlayableUnits == null ||
                grid.GridState is SkillExecutionState or GridStateGameEnded ||
                grid.TurnResolver is not XenoSteelTurnResolver resolver ||
                !grid.TurnContext.PlayableUnits().Contains(user))
                return false;

            var initiative = user.GetComponent<XenoSteelInitiative>();
            if (initiative == null || initiative.Stats == null ||
                !initiative.Stats.CanConsumeEN(skill.energyCost))
                return false;

            if (skill.targetType != SkillTargetType.Unit)
                selected = null;
            if (skill.targetType != SkillTargetType.Cell)
                cell = null;

            var targets = ResolveTargets(skill, selected, cell, grid);
            if (targets == null || !initiative.Stats.ConsumeEN(skill.energyCost))
                return false;

            var state = new SkillExecutionState();
            grid.GridState = state;
            _currentSkill = null;
            bool applied = false;

            void ApplyTo(IUnit target)
            {
                if (skill.effects == null)
                    return;

                var context = new XenoSteelEffectContext(user, target, cell, grid,
                    resolver, user.PlayerNumber == 0 ? informationManager : null, resolver.CurrentRound);
                foreach (var effect in skill.effects)
                    effect?.Execute(context);
            }

            void ApplyOnce()
            {
                if (applied || user == null || grid.GridState != state)
                    return;

                applied = true;
                // 空のCellはセルContextを1回、Noneは対象なしで1回。
                if (targets.Count == 0)
                    ApplyTo(null);

                foreach (var target in targets)
                {
                    if (skill.targetType == SkillTargetType.Unit &&
                        (target is not Unit unit || unit == null || unit.Health <= 0 ||
                         unit.GetComponent<XenoSteelInitiative>()?.Stats == null))
                        continue;

                    ApplyTo(target);
                }
            }

            try
            {
                // HumanExecuteAbilityの自動再選択を避け、AP用Commandを1回だけ通知。
                int cost = (int)user.ActionPoints;
                ICommand command = selected != null
                    ? new XenoSteelAttackCommand(selected, cost)
                    : new XenoSteelCellSkillCommand(cost);
                await user.ExecuteAbility(command, _ => Task.CompletedTask, _ => Task.CompletedTask);

                if (attackPresentation == null)
                    attackPresentation = GetComponent<XenoSteelAttackPresentation>();

                if (attackPresentation != null)
                {
                    try
                    {
                        await attackPresentation.PlayAttackPresentation(
                            skill, user, selected, cell, targets, ApplyOnce);
                    }
                    catch (System.Exception ex)
                    {
                        Debug.LogException(ex);
                    }
                }
                // 設定なし、遷移失敗、命中前にClipが終了した場合も適用する。
                ApplyOnce();
                return true;
            }
            finally
            {
                if (this != null && grid.GridState == state)
                    grid.MakeTurnTransition();
            }
        }
    }
}
