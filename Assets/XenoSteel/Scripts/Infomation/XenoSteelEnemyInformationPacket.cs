using TurnBasedStrategyFramework.Common.Units;

namespace XenoSteel.Information
{
    public enum XenoSteelEnemyInformationPacketType
    {
        TargetFound
    }

    /// <summary>
    /// 敵軍内で共有する最新の探知情報。
    /// Radar packetには対象ユニットを保持しない。
    /// </summary>
    public sealed class XenoSteelEnemyInformationPacket
    {
        public int PacketId { get; }
        public int SenderUnitId { get; }
        public XenoSteelEnemyInformationPacketType Type { get; }
        public IUnit Target { get; }
        public XenoSteelEnemyInformation Information { get; }

        public XenoSteelEnemyInformationPacket(
            int packetId,
            int senderUnitId,
            XenoSteelEnemyInformationPacketType type,
            IUnit target,
            XenoSteelEnemyInformation information)
        {
            PacketId = packetId;
            SenderUnitId = senderUnitId;
            Type = type;
            Information = information;
            Target = information != null &&
                     information.Source == XenoSteelInformationSource.Visual
                ? target
                : null;
        }
    }
}
