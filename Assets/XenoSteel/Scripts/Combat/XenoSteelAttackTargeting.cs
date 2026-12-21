using System;
using System.Collections.Generic;
using TurnBasedStrategyFramework.Common.Cells;
using TurnBasedStrategyFramework.Common.Controllers;
using TurnBasedStrategyFramework.Common.Units;

namespace XenoSteel.Combat
{
    /// <summary>
    /// Skillの射程形状から対象ユニットを抽出する。
    /// </summary>
    public static class XenoSteelAttackTargeting
    {
        public static List<IUnit> GetAttackableTargets(
            IUnit attacker,
            SkillData skill,
            IGridController gridController)
        {
            var targets = new List<IUnit>();

            if (attacker == null ||
                skill == null ||
                skill.targetType != SkillTargetType.Unit ||
                gridController == null ||
                attacker.CurrentCell == null)
            {
                return targets;
            }

            var enemyUnits = gridController.UnitManager
                .GetEnemyUnits(attacker.PlayerNumber);

            foreach (var enemy in enemyUnits)
            {
                if (enemy == null || enemy.CurrentCell == null)
                {
                    continue;
                }

                if (IsTargetInRange(
                    attacker.CurrentCell,
                    enemy.CurrentCell,
                    skill))
                {
                    targets.Add(enemy);
                }
            }

            return targets;
        }

        public static List<ICell> GetReachableCells(
            IUnit attacker,
            SkillData skill,
            IGridController gridController)
        {
            var cells = new List<ICell>();

            if (attacker == null ||
                skill == null ||
                skill.targetType == SkillTargetType.None ||
                gridController == null ||
                attacker.CurrentCell == null)
            {
                return cells;
            }

            foreach (var cell in gridController.CellManager.GetCells())
            {
                if (cell != null &&
                    !IsObstacleCell(cell) &&
                    IsCellInRange(attacker.CurrentCell, cell, skill))
                {
                    cells.Add(cell);
                }
            }

            return cells;
        }

        public static List<ICell> GetCellTargetRangeCells(
            ICell centerCell,
            SkillData skill,
            IGridController gridController)
        {
            var cells = new List<ICell>();
            if (centerCell == null ||
                skill == null ||
                skill.targetType != SkillTargetType.Cell ||
                skill.targetMode != TargetMode.AllInRange ||
                gridController == null)
            {
                return cells;
            }

            int range = Math.Max(0, skill.cellTargetRange);
            foreach (var cell in gridController.CellManager.GetCells())
            {
                if (cell == null || IsObstacleCell(cell))
                {
                    continue;
                }

                int dx = cell.GridCoordinates.x - centerCell.GridCoordinates.x;
                int dy = cell.GridCoordinates.y - centerCell.GridCoordinates.y;
                if ((dx * dx) + (dy * dy) <= range * range)
                {
                    cells.Add(cell);
                }
            }

            return cells;
        }

        public static bool IsCellInRange(
            ICell originCell,
            ICell targetCell,
            SkillData skill)
        {
            if (originCell == null || targetCell == null || skill == null)
            {
                return false;
            }

            if (IsObstacleCell(targetCell))
            {
                return false;
            }

            int dx = targetCell.GridCoordinates.x - originCell.GridCoordinates.x;
            int dy = targetCell.GridCoordinates.y - originCell.GridCoordinates.y;

            if (skill.rangeShape == RangeShape.Circle)
            {
                return (dx * dx) + (dy * dy) <= skill.range * skill.range;
            }

            return IsInLine(dx, dy, skill.range, skill.width);
        }

        public static bool IsObstacleCell(ICell cell)
        {
            return cell != null &&
                   cell.IsTaken &&
                   cell.CurrentUnits != null &&
                   cell.CurrentUnits.Count == 0;
        }

        public static List<IUnit> GetAffectedTargets(
            IUnit attacker,
            IUnit selectedTarget,
            SkillData skill,
            IGridController gridController)
        {
            var targets = new List<IUnit>();

            if (attacker == null ||
                selectedTarget == null ||
                skill == null ||
                gridController == null ||
                attacker.CurrentCell == null ||
                selectedTarget.CurrentCell == null)
            {
                return targets;
            }

            if (skill.targetMode == TargetMode.Single)
            {
                if (IsTargetInRange(
                    attacker.CurrentCell,
                    selectedTarget.CurrentCell,
                    skill))
                {
                    targets.Add(selectedTarget);
                }

                return targets;
            }

            var enemyUnits = gridController.UnitManager
                .GetEnemyUnits(attacker.PlayerNumber);

            if (skill.rangeShape == RangeShape.Circle)
            {
                foreach (var enemy in enemyUnits)
                {
                    if (enemy != null &&
                        enemy.CurrentCell != null &&
                        IsTargetInRange(
                            attacker.CurrentCell,
                            enemy.CurrentCell,
                            skill))
                    {
                        targets.Add(enemy);
                    }
                }

                return targets;
            }

            AddLineTargets(
                targets,
                enemyUnits,
                attacker.CurrentCell,
                selectedTarget.CurrentCell,
                skill
            );

            return targets;
        }

        private static bool IsTargetInRange(
            ICell attackerCell,
            ICell targetCell,
            SkillData skill)
        {
            return IsCellInRange(attackerCell, targetCell, skill);
        }

        private static void AddLineTargets(
            List<IUnit> targets,
            IEnumerable<IUnit> enemyUnits,
            ICell attackerCell,
            ICell selectedTargetCell,
            SkillData skill)
        {
            int dx =
                selectedTargetCell.GridCoordinates.x -
                attackerCell.GridCoordinates.x;

            int dy =
                selectedTargetCell.GridCoordinates.y -
                attackerCell.GridCoordinates.y;

            bool horizontal = Math.Abs(dx) >= Math.Abs(dy);
            int directionX = horizontal ? (dx > 0 ? 1 : -1) : 0;
            int directionY = horizontal ? 0 : (dy > 0 ? 1 : -1);
            int halfWidth = GetLineHalfWidth(skill.width);

            foreach (var enemy in enemyUnits)
            {
                if (enemy == null || enemy.CurrentCell == null)
                {
                    continue;
                }

                int targetDx =
                    enemy.CurrentCell.GridCoordinates.x -
                    attackerCell.GridCoordinates.x;

                int targetDy =
                    enemy.CurrentCell.GridCoordinates.y -
                    attackerCell.GridCoordinates.y;

                int forwardDistance = horizontal
                    ? targetDx * directionX
                    : targetDy * directionY;

                int lateralDistance = horizontal
                    ? Math.Abs(targetDy)
                    : Math.Abs(targetDx);

                if (forwardDistance >= 1 &&
                    forwardDistance <= skill.range &&
                    lateralDistance <= halfWidth)
                {
                    targets.Add(enemy);
                }
            }
        }

        private static bool IsInLine(
            int dx,
            int dy,
            int range,
            int width)
        {
            int halfWidth = GetLineHalfWidth(width);

            bool inHorizontalLine =
                Math.Abs(dx) >= 1 &&
                Math.Abs(dx) <= range &&
                Math.Abs(dy) <= halfWidth;

            bool inVerticalLine =
                Math.Abs(dy) >= 1 &&
                Math.Abs(dy) <= range &&
                Math.Abs(dx) <= halfWidth;

            return inHorizontalLine || inVerticalLine;
        }

        private static int GetLineHalfWidth(int width)
        {
            width = Math.Max(1, Math.Min(width, 10));
            return (width - 1) / 2;
        }
    }
}
