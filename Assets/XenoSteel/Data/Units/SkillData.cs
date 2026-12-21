using UnityEngine;

namespace XenoSteel.Combat
{
    [CreateAssetMenu(
        fileName = "NewSkillData",
        menuName = "XenoSteel/Skill Data"
    )]
    public class SkillData : ScriptableObject
    {
        [Header("基本情報")]
        public string skillName;

        [Header("UI")]
        public Sprite icon;

        [Header("攻撃性能")]
        public int range = 1;

        [Header("EN")]
        public int energyCost = 0;

        [Header("射程形状")]
        public RangeShape rangeShape = RangeShape.Circle;

        [Header("射程幅")]
        [Min(1)]
        public int width = 1;

        [Header("対象モード")]
        public TargetMode targetMode = TargetMode.Single;

        [Header("対象選択")]
        public SkillTargetType targetType = SkillTargetType.Unit;

        [Header("セル対象範囲")]
        [Min(0)]
        public int cellTargetRange = 1;

        [Header("戦闘演出")]
        public XenoSteelCombatPresentationData presentation;

        [Header("Effects")]
        [SerializeReference]
        public XenoSteelEffect[] effects;

        private void OnValidate()
        {
            if (targetType == SkillTargetType.Cell)
            {
                targetMode = TargetMode.AllInRange;
            }
        }
    }

    public enum RangeShape
    {
        Circle,
        Line
    }

    public enum TargetMode
    {
        Single,
        AllInRange
    }

    public enum SkillTargetType
    {
        Unit,
        Cell,
        None
    }
}
