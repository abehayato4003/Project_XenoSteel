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

    public enum ShotType
    {
        None,
        Beam,
        Projectile
    }

    public enum FirePattern
    {
        Alternating,
        Simultaneous
    }

    [System.Serializable]
    public class WeaponMount
    {
        public GameObject prefab;
        [Tooltip("機体の Weapon Sockets に登録した名前。")]
        public string socketName;
        [Range(0, 1)] public float showTime;
        [Range(0, 1)] public float hideTime = 1f;
        public Vector3 gripRotationOffset;
        [Tooltip("射撃元に含める。交互射撃は配列の上から順番。")]
        public bool fires;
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
        [Tooltip("1件以上で単一武器設定に優先。先頭を刀身・攻撃エフェクトの基準に使用。")]
        public WeaponMount[] weapons;

        [Header("単一武器（Weapons が空のとき）")]
        public GameObject weaponPrefab;
        [Tooltip("Weapon Prefabの装着に機体のBlade Socketを使う。")]
        public bool useBladeSocket;
        [Range(0, 1)] public float weaponShowTime;
        [Range(0, 1)] public float weaponHideTime = 1f;

        [Header("刀身")]
        [Tooltip("独立して表示する刀身。空ならWeapon Prefab上のBeam Bladeと武器の表示時刻を使う。")]
        public GameObject bladePrefab;
        [Range(0, 1)] public float bladeShowTime;
        [Range(0, 1)] public float bladeHideTime = 1f;
        [Range(0, 1)] public float bladeExtendDuration;
        [Range(0, 1)] public float bladeRetractDuration;

        [Header("武器または機体のエフェクト")]
        public GameObject attackEffectPrefab;
        [Range(0, 1)] public float effectStartTime;
        [Range(0, 1)] public float effectStopTime = 1f;

        [Header("射撃")]
        public ShotType shotType;
        [Tooltip("Beamはルートの原点からローカル+Zへ1単位の素材。Projectileは+Zが正面。")]
        public GameObject shotPrefab;
        [Min(0.01f)] public float shotScale = 1f;
        [Range(0, 1)] public float fireTime = 0.5f;
        [Min(0.01f)] public float projectileSpeed = 20f;
        [Min(0.01f)] public float beamDuration = 0.12f;
        public FirePattern firePattern;
        public GameObject muzzleEffectPrefab;
        [Min(0.01f)] public float muzzleDuration = 0.05f;
        [Tooltip("交互は全武器の合計発数。同時は各武器の発数。スキル効果は発動ごとに1回。")]
        [Range(1, 32)] public int shotCount = 1;
        [Min(0)] public float shotInterval = 0.1f;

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
