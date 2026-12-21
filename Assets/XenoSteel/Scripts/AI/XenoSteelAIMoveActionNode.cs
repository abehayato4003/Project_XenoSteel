using UnityEngine;
using System.Collections.Generic;

using System.Linq;

using System.Threading.Tasks;

using TurnBasedStrategyFramework.Common.AI.BehaviourTrees;

using TurnBasedStrategyFramework.Common.Cells;

using TurnBasedStrategyFramework.Common.Controllers;

using TurnBasedStrategyFramework.Common.Units;

using TurnBasedStrategyFramework.Common.Units.Abilities;

using XenoSteel.Core;

using XenoSteel.Units;

using XenoSteel.Information;

namespace XenoSteel.AI
{
    /// <summary>
    /// XenoSteel用のAI移動処理。
    /// 敵軍情報とPilotのAI Typeをもとに移動先を決定する。
    /// </summary>
    public class XenoSteelAIMoveActionNode : ITreeNode
    {
        private readonly IUnit _unit;
        private readonly IGridController _gridController;

        public XenoSteelAIDecision LastDecision { get; private set; }

        public XenoSteelAIMoveActionNode(
            IUnit unit,
            IGridController gridController)
        {
            _unit = unit;
            _gridController = gridController;
        }

        public Task<bool> Execute(bool debugMode)
        {
            if (_unit.ActionPoints <= 0)
            {
                return Task.FromResult(false);
            }

            if (_unit.CurrentCell == null)
            {
                return Task.FromResult(false);
            }

            var unit =
                _unit as TurnBasedStrategyFramework.Unity.Units.Unit;

            if (unit == null)
            {
                return Task.FromResult(false);
            }

            var initiative =
                unit.GetComponent<XenoSteelInitiative>();

            if (initiative == null ||
                initiative.UnitData == null ||
                initiative.UnitData.skills == null ||
                initiative.UnitData.skills.Length == 0)
            {
                return Task.FromResult(false);
            }

            var pilot = initiative.UnitData.pilot;

            if (pilot != null && pilot.aiType == XenoSteelAIType.Sniper)
            {
                return Task.FromResult(false);
            }

            var informationManager =
                UnityEngine.Object.FindFirstObjectByType<
                    XenoSteelEnemyInformationManager>();

            if (informationManager == null)
            {
                return Task.FromResult(false);
            }

            var knownPlayers = informationManager
                .GetLatestTargetPackets()
                .Where(packet =>
                    packet != null &&
                    packet.Information != null)
                .ToList();

            if (!knownPlayers.Any())
            {
                _unit.CachePaths(_gridController.CellManager);

                var searchCells =
                    _gridController.CellManager.GetCells();

                var searchCandidates = searchCells
                    .Where(cell =>
                        cell != null &&
                        !cell.Equals(_unit.CurrentCell) &&
                        _unit.IsCellMovableTo(cell))
                    .Select(cell =>
                    {
                        var path =
                            _unit.FindPath(
                                cell,
                                _gridController.CellManager)
                            .ToList();

                        return new
                        {
                            Cell = cell,
                            Path = path
                        };
                    })
                    .Where(candidate => candidate.Path.Any())
                    .Select(candidate =>
                    {
                        var availableDestinations =
                            _unit.GetAvailableDestinations(
                                candidate.Path);

                        if (availableDestinations == null ||
                            !availableDestinations.Any())
                        {
                            return null;
                        }

                        var reachableCell = candidate.Path
                            .Where(cell =>
                                availableDestinations.Contains(cell))
                            .LastOrDefault();

                        if (reachableCell == null)
                        {
                            return null;
                        }

                        var reachablePath = candidate.Path
                            .TakeWhile(cell =>
                                !cell.Equals(reachableCell))
                            .Append(reachableCell)
                            .ToList();

                        return new
                        {
                            Cell = reachableCell,
                            Path = reachablePath
                        };
                    })
                    .Where(candidate => candidate != null)
                    .ToList();

                if (!searchCandidates.Any())
                {
                    return Task.FromResult(false);
                }

                var selectedSearch = searchCandidates
                    .Select(candidate =>
                    {
                        Vector2Int position = new Vector2Int(
                            candidate.Cell.GridCoordinates.x,
                            candidate.Cell.GridCoordinates.y
                        );

                        float score = candidate.Path.Count;
                        bool isUnobserved =
                            !informationManager.IsObserved(position);
                        if (pilot != null &&
                            pilot.aiType == XenoSteelAIType.Recon &&
                            isUnobserved)
                        {
                            score += 100f;
                        }

                        return new
                        {
                            Candidate = candidate,
                            Score = score
                        };
                    })
                    .OrderByDescending(result => result.Score)
                    .First()
                    .Candidate;

                LastDecision = new XenoSteelAIDecision(
                    "Move",
                    "talkSearchGather",
                    new Vector2Int(
                        selectedSearch.Cell.GridCoordinates.x,
                        selectedSearch.Cell.GridCoordinates.y
                    ),
                    null,
                    XenoSteelInformationSource.None
                );

                var searchTcs =
                    new TaskCompletionSource<bool>();

                _unit.AIExecuteAbility(
                    new MoveCommand(
                        _unit.CurrentCell,
                        selectedSearch.Cell,
                        selectedSearch.Path
                    ),
                    _gridController,
                    searchTcs
                );

                return searchTcs.Task;
            }

            var mapCells = _gridController.CellManager
                .GetCells()
                .Where(cell => cell != null)
                .ToList();

            // Visualは確認したセルを使い、RadarはLastKnownCellではなく
            // Managerに保持した概略領域のマップセルを使う。
            var knownPlayerTargets = knownPlayers
                .Select(packet => new
                {
                    Information = packet.Information,
                    Cells = GetInformationCells(
                        packet.Information,
                        mapCells
                    )
                })
                .Where(x => x.Cells.Count > 0)
                .ToList();

            if (!knownPlayerTargets.Any())
            {
                return Task.FromResult(false);
            }

            // --------------------------------------------------
            // 1. AIが認識する対象を決定
            // --------------------------------------------------
            //
            // Visual:
            //   確認済みの対象セルを正確な位置情報として扱う。
            //
            // Radarは領域までの距離と精度で評価する。
            //
            var targetCandidates = knownPlayerTargets
                .Where(info =>
                    info.Information.Source ==
                    XenoSteelInformationSource.Visual ||
                    (info.Information.Source ==
                         XenoSteelInformationSource.Radar &&
                     info.Information.RadarArea != null &&
                     info.Information.InformationPrecision > 0))
                .Select(info =>
                {
                    bool isVisual =
                        info.Information.Source ==
                        XenoSteelInformationSource.Visual;
                    float informationWeight;
                    if (isVisual)
                    {
                        informationWeight =
                            info.Information.State ==
                            XenoSteelEnemyInformationState.Confirmed
                                ? 1f
                                : 0.5f;
                    }
                    else
                    {
                        informationWeight =
                            info.Information.InformationPrecision / 5f;
                    }

                    int distance = GetDistanceToCells(
                        _unit.CurrentCell,
                        info.Cells
                    );

                    float targetScore =
                        (1f / (distance + 1f)) *
                        informationWeight;

                    return new
                    {
                        Information = info.Information,
                        Cells = info.Cells,
                        Score = targetScore
                    };
                })
                .Where(target => target.Score > 0f)
                .OrderByDescending(target => target.Score)
                .ToList();

            if (!targetCandidates.Any())
            {
                return Task.FromResult(false);
            }

            var selectedTarget = targetCandidates.First();

            // --------------------------------------------------
            // 2. 最大攻撃射程
            // --------------------------------------------------

            int maxRange = initiative.UnitData.skills
                .Where(skill => skill != null)
                .Select(skill => skill.range)
                .DefaultIfEmpty(1)
                .Max();

            // --------------------------------------------------
            // 3. 移動可能セルを取得
            // --------------------------------------------------

            _unit.CachePaths(_gridController.CellManager);

            var cells =
                _gridController.CellManager.GetCells();

            var candidates = cells
                .Where(cell =>
                    cell != null &&
                    !cell.Equals(_unit.CurrentCell) &&
                    _unit.IsCellMovableTo(cell)
                )
                .Select(cell =>
                {
                    var path = _unit
                        .FindPath(
                            cell,
                            _gridController.CellManager)
                        .ToList();

                    return new
                    {
                        Cell = cell,
                        Path = path
                    };
                })
                .Where(candidate => candidate.Path.Any())
                .ToList();

            // --------------------------------------------------
            // 4. 今回の移動力で到達可能なセルへ変換
            // --------------------------------------------------

            var reachableCandidates = candidates
                .Select(candidate =>
                {
                    var availableDestinations =
                        _unit.GetAvailableDestinations(
                            candidate.Path);

                    if (availableDestinations == null ||
                        !availableDestinations.Any())
                    {
                        return null;
                    }

                    var reachableCell = candidate.Path
                        .Where(cell =>
                            availableDestinations.Contains(cell))
                        .LastOrDefault();

                    if (reachableCell == null)
                    {
                        return null;
                    }

                    var reachablePath = candidate.Path
                        .TakeWhile(cell =>
                            !cell.Equals(reachableCell))
                        .Append(reachableCell)
                        .ToList();

                    return new
                    {
                        Cell = reachableCell,
                        Path = reachablePath
                    };
                })
                .Where(candidate => candidate != null)
                .ToList();

            // --------------------------------------------------
            // 5. 「その場に留まる」も候補にする
            // --------------------------------------------------
            //
            // 留まる判断も候補として評価する。
            // これは警戒状態を付与する処理ではない。
            //

            var allCandidates =
                reachableCandidates
                    .Select(candidate => new
                    {
                        candidate.Cell,
                        candidate.Path
                    })
                    .ToList();

            allCandidates.Add(new
            {
                Cell = _unit.CurrentCell,
                Path = new System.Collections.Generic.List<ICell>()
            });

            // --------------------------------------------------
            // 6. AI Typeに応じた移動先評価
            // --------------------------------------------------

            var scoredCandidates = allCandidates
                .Select(candidate =>
                {
                    float score = 0f;

                    int distance = GetDistanceToCells(
                        candidate.Cell,
                        selectedTarget.Cells
                    );

                    bool hasConfirmedVisualPosition =
                        selectedTarget.Information.Source ==
                            XenoSteelInformationSource.Visual &&
                        selectedTarget.Information.State ==
                            XenoSteelEnemyInformationState.Confirmed;

                    bool isStaying =
                        candidate.Cell.Equals(
                            _unit.CurrentCell);
                    int currentDistance = GetDistanceToCells(
                        _unit.CurrentCell,
                        selectedTarget.Cells
                    );
                    bool shouldHoldPosition =
                        hasConfirmedVisualPosition &&
                        currentDistance <= maxRange;

                    if (shouldHoldPosition)
                    {
                        score = isStaying ? 10000f : -10000f;
                    }
                    else
                    {
                        int distanceReduced = currentDistance - distance;
                        score = distanceReduced * 100f +
                            (isStaying ? 0f : candidate.Path.Count * 0.01f);
                    }

                    return new
                    {
                        Candidate = candidate,
                        Score = score
                    };
                })
                .OrderByDescending(result => result.Score)
                .ToList();

            if (!scoredCandidates.Any())
            {
                return Task.FromResult(false);
            }

            var selected =
                scoredCandidates.First().Candidate;

            // --------------------------------------------------
            // 7. その場に留まる判断
            // --------------------------------------------------

            if (selected.Cell.Equals(_unit.CurrentCell))
            {
                LastDecision = new XenoSteelAIDecision(
                    "Stay",
                    "talkSearchGather",
                    new Vector2Int(
                        selected.Cell.GridCoordinates.x,
                        selected.Cell.GridCoordinates.y
                    ),
                    null,
                    selectedTarget.Information.Source
                );

                return Task.FromResult(true);
            }

            // --------------------------------------------------
            // 8. AIが決定した内容を保存
            // --------------------------------------------------

            LastDecision = new XenoSteelAIDecision(
                "Move",
                "talkSearchGather",
                new Vector2Int(
                    selected.Cell.GridCoordinates.x,
                    selected.Cell.GridCoordinates.y
                ),
                null,
                selectedTarget.Information.Source
            );

            // --------------------------------------------------
            // 9. 実際の移動
            // --------------------------------------------------

            var tcs =
                new TaskCompletionSource<bool>();

            _unit.AIExecuteAbility(
                new MoveCommand(
                    _unit.CurrentCell,
                    selected.Cell,
                    selected.Path
                ),
                _gridController,
                tcs
            );

            return tcs.Task;
        }

        private static List<ICell> GetInformationCells(
            XenoSteelEnemyInformation information,
            IEnumerable<ICell> mapCells)
        {
            if (information == null || mapCells == null)
            {
                return new List<ICell>();
            }

            if (information.Source == XenoSteelInformationSource.Radar)
            {
                if (information.RadarArea == null)
                {
                    return new List<ICell>();
                }

                return mapCells
                    .Where(cell => information.RadarArea.Contains(
                        new Vector2Int(
                            cell.GridCoordinates.x,
                            cell.GridCoordinates.y
                        )
                    ))
                    .ToList();
            }

            if (information.Source != XenoSteelInformationSource.Visual)
            {
                return new List<ICell>();
            }

            ICell knownCell = mapCells.FirstOrDefault(cell =>
                cell.GridCoordinates.x == information.LastKnownCell.x &&
                cell.GridCoordinates.y == information.LastKnownCell.y);

            return knownCell != null
                ? new List<ICell> { knownCell }
                : new List<ICell>();
        }

        private static int GetDistanceToCells(
            ICell origin,
            IEnumerable<ICell> targetCells)
        {
            if (origin == null || targetCells == null)
            {
                return int.MaxValue;
            }

            int minimumDistance = int.MaxValue;
            foreach (ICell targetCell in targetCells)
            {
                if (targetCell == null)
                {
                    continue;
                }

                int distance = origin.GetDistance(targetCell);
                if (distance < minimumDistance)
                {
                    minimumDistance = distance;
                }
            }

            return minimumDistance;
        }

    }
}
