using UnityEngine;

namespace XenoSteel.Information
{
    /// <summary>
    /// Radar探知結果を概略領域として保持する。
    /// この値の作成時に対象ユニットの正確なセル座標は破棄される。
    /// </summary>
    public sealed class XenoSteelRadarArea
    {
        public Vector2Int CenterCell { get; }
        public int Radius { get; }
        public int InformationPrecision { get; }

        private XenoSteelRadarArea(
            Vector2Int centerCell,
            int radius,
            int informationPrecision)
        {
            CenterCell = centerCell;
            Radius = radius;
            InformationPrecision = informationPrecision;
        }

        public static XenoSteelRadarArea FromDetectedCell(
            Vector2Int detectedCell,
            int informationPrecision)
        {
            if (informationPrecision <= 0)
            {
                return null;
            }

            informationPrecision = Mathf.Min(informationPrecision, 5);

            int zoneSize = informationPrecision <= 2
                ? 5
                : informationPrecision == 3
                    ? 3
                    : 2;

            int centerX = Mathf.FloorToInt(
                (float)detectedCell.x / zoneSize
            ) * zoneSize;
            int centerY = Mathf.FloorToInt(
                (float)detectedCell.y / zoneSize
            ) * zoneSize;

            Vector2Int center = new Vector2Int(centerX, centerY);

            // 既存の戦術マップと同様、領域中心が検出セルと一致する場合は
            // 右へずらして正確なセル位置を表示しない。
            if (center == detectedCell)
            {
                center += Vector2Int.right;
            }

            int radius = 6 - informationPrecision;

            return new XenoSteelRadarArea(
                center,
                radius,
                informationPrecision
            );
        }

        public bool Contains(Vector2Int cell)
        {
            int dx = cell.x - CenterCell.x;
            int dy = cell.y - CenterCell.y;
            return (dx * dx) + (dy * dy) <= Radius * Radius;
        }
    }
}
