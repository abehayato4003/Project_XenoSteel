using UnityEngine;

namespace XenoSteel.Information
{
    /// <summary>
    /// 一方の陣営が取得した1体の敵情報。
    /// 実際の敵ユニットそのものではなく、
    /// 情報管理側が保持している探知情報を表す。
    /// </summary>
    [System.Serializable]
    public class XenoSteelEnemyInformation
    {
        public XenoSteelEnemyInformationState State { get; private set; }

        public XenoSteelInformationSource Source { get; private set; }

        public Vector2Int LastKnownCell { get; private set; }

        public int LastUpdatedRound { get; private set; }

        public int InformationPrecision { get; private set; }

        /// <summary>
        /// 敵側Radar情報の概略領域。
        /// 視界情報とプレイヤー側Radar情報ではnull。
        /// </summary>
        public XenoSteelRadarArea RadarArea { get; private set; }

        public XenoSteelEnemyInformation(
            XenoSteelEnemyInformationState state,
            XenoSteelInformationSource source,
            Vector2Int cell,
            int round)
        {
            State = state;
            Source = source;
            LastKnownCell = cell;
            LastUpdatedRound = round;
        }

        public void UpdateInformation(
            XenoSteelInformationSource source,
            Vector2Int cell,
            int round)
        {
            State = XenoSteelEnemyInformationState.Confirmed;
            Source = source;
            LastKnownCell = cell;
            LastUpdatedRound = round;
            InformationPrecision = 0;
            RadarArea = null;
        }

        public void SetRadarInformation(
            Vector2Int cell,
            int round,
            int informationPrecision)
        {
            State = XenoSteelEnemyInformationState.Confirmed;
            Source = XenoSteelInformationSource.Radar;
            LastKnownCell = cell;
            LastUpdatedRound = round;
            InformationPrecision = informationPrecision;
            RadarArea = null;
        }

        public void SetRadarAreaInformation(
            XenoSteelRadarArea radarArea,
            int round)
        {
            if (radarArea == null)
            {
                return;
            }

            State = XenoSteelEnemyInformationState.Confirmed;
            Source = XenoSteelInformationSource.Radar;
            // 互換用フィールドにも実セルではなく概略領域の中心を設定する。
            LastKnownCell = radarArea.CenterCell;
            LastUpdatedRound = round;
            InformationPrecision = radarArea.InformationPrecision;
            RadarArea = radarArea;
        }

        public void SetLastKnown()
        {
            if (Source != XenoSteelInformationSource.Visual)
                return;

            State = XenoSteelEnemyInformationState.LastKnown;
        }
    }
}
