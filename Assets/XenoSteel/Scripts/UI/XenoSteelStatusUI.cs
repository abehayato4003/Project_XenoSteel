using UnityEngine;
using UnityEngine.UI;
using TMPro;

using TurnBasedStrategyFramework.Unity.Units;
using TurnBasedStrategyFramework.Common.Units;

using XenoSteel.Core;

namespace XenoSteel.Units
{
    public class XenoUnitStatusUI : MonoBehaviour
    {
        [SerializeField] private GameObject _panel;
        [SerializeField] private bool _hideOnEnemyTurn;

        [Header("表示")]
        [SerializeField] private TMP_Text _unitNameText;
        [SerializeField] private TMP_Text _pilotNameText;
        [SerializeField] private TMP_Text _hpText;
        [SerializeField] private TMP_Text _enText;

        [SerializeField] private Slider _hpBar;
        [SerializeField] private Slider _enBar;
        [SerializeField] private TMP_Text _attackText;
        [SerializeField] private TMP_Text _defenseText;

        [Header("アイコン")]
        [SerializeField] private Image _unitIcon;

        private Unit _currentUnit;
        private XenoSteelUnitStats _stats;

        private void Update()
        {
            if (_currentUnit != null && (_hpBar.value != _currentUnit.Health || _enBar.value != _stats.EN))
                UpdateResources();
        }

        public void SetCurrentUnit(IUnit unit)
        {
            // Battle_001では表示部を子に分け、敵ターン中も親を検索可能にする。
            if (unit == null || (unit.PlayerNumber != 0 && _hideOnEnemyTurn))
                Hide();
            else
                ShowUnit(unit as Unit);
        }

        public void ShowUnit(Unit unit)
        {
            if (unit == null)
            {
                Hide();
                return;
            }

            XenoSteelInitiative initiative =
                unit.GetComponent<XenoSteelInitiative>();

            if (initiative == null ||
                initiative.UnitData == null ||
                initiative.Stats == null)
            {
                Hide();
                return;
            }

            _currentUnit = unit;

            XenoUnitData data = initiative.UnitData;
            _stats = initiative.Stats;

            _panel.SetActive(true);

            _unitNameText.text = data.unitName;

            _pilotNameText.text =
                data.pilot != null
                    ? data.pilot.pilotName
                    : "-";

            UpdateResources();
            if (_attackText != null)
                _attackText.text = $"ATK {_stats.Attack}";
            if (_defenseText != null)
                _defenseText.text = $"DEF {_stats.Armor}";
        }

        private void UpdateResources()
        {
            _hpText.text =
                $"HP  {_currentUnit.Health} / {_stats.HP}";

            _enText.text =
                $"EN  {_stats.EN} / {_stats.MaxEN}";

            _hpBar.maxValue = _stats.HP;
            _hpBar.value = _currentUnit.Health;

            _enBar.maxValue = _stats.MaxEN;
            _enBar.value = _stats.EN;
        }

        public void Hide()
        {
            _currentUnit = null;

            if (_panel != null)
            {
                _panel.SetActive(false);
            }
        }

        public void SetUnitIcon(Sprite icon)
        {
            if (_unitIcon == null)
                return;

            _unitIcon.sprite = icon;
            _unitIcon.enabled = icon != null;
        }
    }
}
