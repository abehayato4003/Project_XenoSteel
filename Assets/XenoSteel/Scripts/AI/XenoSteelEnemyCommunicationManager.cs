
using System.Collections.Generic;
using UnityEngine;
using TurnBasedStrategyFramework.Common.Units;

namespace XenoSteel.AI
{
    /// <summary>
    /// 敵ユニットごとの最新通信を管理する。
    /// </summary>
    public class XenoSteelEnemyCommunicationManager : MonoBehaviour
    {
        public static XenoSteelEnemyCommunicationManager Instance
        {
            get;
            private set;
        }

        /// <summary>
        /// 敵ユニットごとの最新通信。
        /// </summary>
        private readonly Dictionary<IUnit, EnemyCommunicationData>
            communications =
                new Dictionary<IUnit, EnemyCommunicationData>();

        /// <summary>
        /// 1機分の通信データ。
        /// </summary>
        public class EnemyCommunicationData
        {
            public IUnit Unit { get; }
            public string PilotId { get; }
            public string Category { get; }
            public string Text { get; }
            public Vector2Int? TargetCell { get; }

            public EnemyCommunicationData(
                IUnit unit,
                string pilotId,
                string category,
                string text,
                Vector2Int? targetCell)
            {
                Unit = unit;
                PilotId = pilotId;
                Category = category;
                Text = text;
                TargetCell = targetCell;
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogError(
                    "XenoSteelEnemyCommunicationManagerが" +
                    "複数存在しています。"
                );

                enabled = false;
                return;
            }

            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>
        /// 指定した敵ユニットの通信を新しい内容に更新する。
        /// </summary>
        public void UpdateCommunication(
            IUnit unit,
            string pilotId,
            string category,
            string text,
            Vector2Int? targetCell = null)
        {
            if (unit == null)
            {
                Debug.LogWarning(
                    "通信を保存できません。ユニットがnullです。"
                );
                return;
            }

            if (string.IsNullOrWhiteSpace(text))
            {
                Debug.LogWarning(
                    "通信を保存できません。通信テキストが空です。"
                );
                return;
            }

            communications[unit] = new EnemyCommunicationData(
                unit,
                pilotId,
                category,
                text,
                targetCell
            );
        }

        /// <summary>
        /// 指定したユニットの最新通信を取得する。
        /// </summary>
        public bool TryGetCommunication(
            IUnit unit,
            out EnemyCommunicationData data)
        {
            data = null;

            if (unit == null)
            {
                return false;
            }

            return communications.TryGetValue(unit, out data);
        }

        /// <summary>
        /// 指定したユニットの通信を削除する。
        /// </summary>
        public void RemoveCommunication(IUnit unit)
        {
            if (unit == null)
            {
                return;
            }

            communications.Remove(unit);
        }

        /// <summary>
        /// 保存されている通信の件数を取得する。
        /// </summary>
        public int CommunicationCount => communications.Count;
    }
}
