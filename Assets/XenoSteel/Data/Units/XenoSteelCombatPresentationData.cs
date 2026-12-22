using UnityEngine;

namespace XenoSteel.Combat
{
    public enum PresentationType
    {
        None,
        SimpleMotion,
        NormalMotion,
        Special
    }

    [CreateAssetMenu(
        fileName = "NewCombatPresentationData",
        menuName = "XenoSteel/Combat Presentation Data"
    )]
    public class XenoSteelCombatPresentationData : ScriptableObject
    {
        [Header("演出方式")]
        public PresentationType presentationType =
            PresentationType.None;

        [Header("Animator")]
        public string animatorTriggerName;

        public AnimationClip attackAnimation;

        [Header("前後運動")]
        public float attackDistance = 0.5f;

        public float attackDuration = 0.15f;

        [Header("発動時刻（モーション開始 0 ～ 終了 1）")]
        [Range(0, 1)] public float impactTime = 0.5f;

        [Header("武器")]
        public GameObject weaponPrefab;
        public bool useBladeSocket;
        [Range(0, 1)] public float weaponShowTime;
        [Range(0, 1)] public float weaponHideTime = 1f;
        [Range(0, 1)] public float bladeExtendDuration;
        [Range(0, 1)] public float bladeRetractDuration;

        [Header("武器または機体のエフェクト")]
        public GameObject attackEffectPrefab;
        [Range(0, 1)] public float effectStartTime;
        [Range(0, 1)] public float effectStopTime = 1f;

        [Header("命中時（視認中の対象ごと）")]
        public GameObject hitEffectPrefab;

        [Header("効果音")]
        public SoundCue[] sounds;

        [System.Serializable]
        public struct SoundCue
        {
            [Range(0, 1)] public float time;
            public AudioClip clip;
        }
    }
}
