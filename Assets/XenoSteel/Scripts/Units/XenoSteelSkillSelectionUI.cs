using TurnBasedStrategyFramework.Common.Units;
using TurnBasedStrategyFramework.Unity.Units;
using UnityEngine;
using XenoSteel.Combat;
using XenoSteel.Core;

namespace XenoSteel.Units
{
    public class XenoSteelSkillSelectionUI : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private XenoSteelSkillRow[] rows = new XenoSteelSkillRow[4];

        private Unit _unit;
        private XenoSteelUnitStats _stats;
        private XenoSteelAttackAbility _ability;
        private XenoSteelSkillRow _selected;
        private bool _switching;
        private int _turn;

        private void Awake()
        {
            foreach (var row in rows)
            {
                if (row != null)
                    row.Initialize(() => Select(row), () => Confirm(row));
            }
        }

        public async void SetCurrentUnit(IUnit unit, bool isPlayerUnit)
        {
            int turn = ++_turn;
            _selected = null;
            _switching = false;
            _unit = isPlayerUnit ? unit as Unit : null;
            _ability = _unit != null ? _unit.GetComponent<XenoSteelAttackAbility>() : null;
            var initiative = _unit != null ? _unit.GetComponent<XenoSteelInitiative>() : null;
            if (_ability == null || initiative == null || initiative.UnitData == null)
            {
                Hide();
                return;
            }

            _stats = initiative.Stats;
            _switching = true;
            await _ability.ClearCurrentSkill();
            if (this == null || turn != _turn)
                return;

            _switching = false;
            var skills = initiative.UnitData.skills;
            for (int i = 0; i < rows.Length; ++i)
            {
                if (rows[i] != null)
                    rows[i].Bind(skills != null && i < skills.Length ? skills[i] : null);
            }
            panel.SetActive(true);
            Refresh();
        }

        private bool CanUse(SkillData skill)
        {
            return skill != null && _unit != null && _unit.Health > 0 && _unit.ActionPoints > 0 &&
                _ability != null && !_ability.IsExecuting && _stats != null &&
                skill.energyCost >= 0 && _stats.CanConsumeEN(skill.energyCost) &&
                (skill.targetType != SkillTargetType.Cell || skill.targetMode == TargetMode.AllInRange);
        }

        private async void Select(XenoSteelSkillRow row)
        {
            if (_switching || !CanUse(row.Skill))
                return;

            int turn = _turn;
            _switching = true;
            try
            {
                if (_selected == row && _ability.CurrentSkill == row.Skill)
                    await _ability.ClearCurrentSkill();
                else
                    await _ability.SetCurrentSkill(row.Skill);

                if (this != null && turn == _turn)
                    _selected = _ability.CurrentSkill == row.Skill ? row : null;
            }
            finally
            {
                if (this != null && turn == _turn)
                {
                    _switching = false;
                    Refresh();
                }
            }
        }

        private void Confirm(XenoSteelSkillRow row)
        {
            if (_switching || _selected != row || !CanUse(row.Skill) ||
                _ability.CurrentSkill != row.Skill || row.Skill.targetType != SkillTargetType.None)
                return;

            _ability.ConfirmCurrentSkill();
            Refresh();
        }

        private void LateUpdate()
        {
            if (!_switching && _ability != null)
                Refresh();
        }

        private void Refresh()
        {
            if (_selected != null && (_ability == null || _ability.CurrentSkill != _selected.Skill))
                _selected = null;

            foreach (var row in rows)
            {
                if (row == null)
                    continue;

                bool usable = CanUse(row.Skill);
                row.SetState(usable, usable && row == _selected);
            }
        }

        public void Hide()
        {
            ++_turn;
            _unit = null;
            _ability = null;
            _selected = null;
            panel.SetActive(false);
        }
    }
}
