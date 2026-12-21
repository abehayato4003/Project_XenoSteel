using System.Collections.Generic;
using System.Linq;

using UnityEngine;

using TurnBasedStrategyFramework.Common.Units;

namespace XenoSteel.Information
{
    /// <summary>
    /// 敵軍が取得したプレイヤー情報を管理する。
    /// 視認・レーダーなど、情報取得方法そのものとは分離して管理する。
    /// 敵軍全体で情報を共有する。
    /// </summary>
    public class XenoSteelEnemyInformationManager : MonoBehaviour
    {
        private readonly Dictionary<object, XenoSteelEnemyInformation> _playerInformations
            = new Dictionary<object, XenoSteelEnemyInformation>();

        private readonly Dictionary<object, XenoSteelEnemyInformationPacket>
            _visualPackets =
                new Dictionary<object, XenoSteelEnemyInformationPacket>();

        private readonly List<XenoSteelEnemyInformationPacket> _radarPackets =
            new List<XenoSteelEnemyInformationPacket>();

        private int _nextPacketId = 1;

        public void ConfirmPlayer(
            IUnit observer,
            IUnit player,
            XenoSteelInformationSource source,
            Vector2Int cell,
            int round)
        {
            if (observer == null || player == null)
            {
                return;
            }

            bool shouldPublish = false;

            if (_playerInformations.TryGetValue(
                player,
                out var information))
            {
                shouldPublish =
                    information.Source != source ||
                    information.State != XenoSteelEnemyInformationState.Confirmed ||
                    information.LastKnownCell != cell;

                information.UpdateInformation(
                    source,
                    cell,
                    round);
            }
            else
            {
                shouldPublish = true;
                _playerInformations.Add(
                    player,
                    new XenoSteelEnemyInformation(
                        XenoSteelEnemyInformationState.Confirmed,
                        source,
                        cell,
                        round));
            }

            if (shouldPublish || !_visualPackets.ContainsKey(player))
            {
                _visualPackets[player] = CreatePacket(
                    observer.UnitID,
                    player,
                    _playerInformations[player]
                );
            }

            Debug.Log(
                $"Enemy Visual Confirm: " +
                $"Player={player}, " +
                $"Source={source}, " +
                $"Cell={cell}, " +
                $"Round={round}"
            );
        }

        public bool TryGetInformation(
            object player,
            out XenoSteelEnemyInformation information)
        {
            return _playerInformations.TryGetValue(
                player,
                out information);
        }

        public IReadOnlyDictionary<object, XenoSteelEnemyInformation>
            GetAllInformations()
        {
            return _playerInformations;
        }

        public IReadOnlyList<XenoSteelEnemyInformationPacket>
            GetLatestTargetPackets()
        {
            return _visualPackets.Values
                .Concat(_radarPackets)
                .Where(packet => packet != null && packet.Information != null)
                .ToList();
        }

        public void MarkUnseenVisualInformationsLastKnown(
            IEnumerable<IUnit> currentlyVisiblePlayers)
        {
            HashSet<IUnit> visiblePlayers =
                currentlyVisiblePlayers != null
                    ? new HashSet<IUnit>(currentlyVisiblePlayers)
                    : new HashSet<IUnit>();

            foreach (var pair in _playerInformations)
            {
                var player = pair.Key as IUnit;
                var information = pair.Value;

                if (player == null || information == null ||
                    information.Source != XenoSteelInformationSource.Visual ||
                    information.State != XenoSteelEnemyInformationState.Confirmed ||
                    visiblePlayers.Contains(player))
                {
                    continue;
                }

                information.SetLastKnown();
            }
        }

        public void ConfirmRadarArea(
            IUnit observer,
            Vector2Int cell,
            int round,
            int informationPrecision)
        {
            if (observer == null)
                return;

            XenoSteelRadarArea radarArea =
                XenoSteelRadarArea.FromDetectedCell(
                    cell,
                    informationPrecision
                );
            if (radarArea == null)
            {
                return;
            }

            XenoSteelEnemyInformationPacket existingPacket = _radarPackets
                .FirstOrDefault(packet =>
                    packet.Information.RadarArea != null &&
                    packet.Information.RadarArea.CenterCell ==
                        radarArea.CenterCell &&
                    packet.Information.RadarArea.Radius == radarArea.Radius &&
                    packet.Information.InformationPrecision ==
                        radarArea.InformationPrecision);

            if (existingPacket != null)
            {
                existingPacket.Information.SetRadarAreaInformation(
                    radarArea,
                    round
                );
                return;
            }

            var radarInformation = new XenoSteelEnemyInformation(
                XenoSteelEnemyInformationState.Confirmed,
                XenoSteelInformationSource.Radar,
                radarArea.CenterCell,
                round
            );
            radarInformation.SetRadarAreaInformation(
                radarArea,
                round
            );

            _radarPackets.Add(CreatePacket(
                observer.UnitID,
                null,
                radarInformation
            ));

            Debug.Log(
                $"Enemy Radar Detection: " +
                $"Observer={observer.UnitID}, " +
                $"AreaCenter={radarArea.CenterCell}, " +
                $"Precision={informationPrecision}"
            );
        }

        public void RemoveExpiredInformations(int currentRound)
        {
            List<object> expiredPlayers =
                new List<object>();

            foreach (
                KeyValuePair<object, XenoSteelEnemyInformation> pair
                in _playerInformations)
            {
                XenoSteelEnemyInformation information =
                    pair.Value;

                if (information == null)
                    continue;

                // 最終更新から3ラウンド経過した情報を削除
                if (currentRound - information.LastUpdatedRound >= 3)
                {
                    expiredPlayers.Add(pair.Key);
                }
            }

            foreach (object player in expiredPlayers)
            {
                _playerInformations.Remove(player);
                _visualPackets.Remove(player);

                Debug.Log(
                    $"Player Information Expired: Player={player}"
                );
            }

            _radarPackets.RemoveAll(packet =>
                packet == null ||
                packet.Information == null ||
                currentRound - packet.Information.LastUpdatedRound >= 3);
        }

        private readonly HashSet<Vector2Int> _observedCells =
            new HashSet<Vector2Int>();

        public void RegisterObservedCells(
            IEnumerable<Vector2Int> cells)
        {
            foreach (Vector2Int cell in cells)
            {
                _observedCells.Add(cell);
            }
        }

        public bool IsObserved(Vector2Int cell)
        {
            return _observedCells.Contains(cell);
        }

        public void RemovePlayerInformation(IUnit player)
        {
            if (player == null)
                return;

            _playerInformations.Remove(player);
            _visualPackets.Remove(player);
        }

        private XenoSteelEnemyInformationPacket CreatePacket(
            int senderUnitId,
            IUnit target,
            XenoSteelEnemyInformation information)
        {
            return new XenoSteelEnemyInformationPacket(
                _nextPacketId++,
                senderUnitId,
                XenoSteelEnemyInformationPacketType.TargetFound,
                target,
                information
            );
        }
    }
}
