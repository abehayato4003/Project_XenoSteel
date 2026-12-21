using UnityEngine;
using UnityEngine.UI;
using TurnBasedStrategyFramework.Unity.Controllers;
using TurnBasedStrategyFramework.Unity.Units;

namespace XenoSteel.Combat.UI
{
    public class XenoSteelEndTurnUI : MonoBehaviour
    {
        [SerializeField] private Button _endTurnButton;
        [SerializeField] private UnityGridController _gridController;

        private Unit _currentUnit;

        public void SetCurrentUnit(Unit unit)
        {
            _currentUnit = unit;
            LateUpdate();
        }

        private void LateUpdate()
        {
            if (_endTurnButton == null)
                return;

            _endTurnButton.interactable = CanEndTurn();
        }

        private bool CanEndTurn()
        {
            return _currentUnit != null && _currentUnit.PlayerNumber == 0 &&
                _gridController != null && _gridController.GridState is not SkillExecutionState;
        }

        public void EndTurn()
        {
            if (CanEndTurn())
                _gridController.EndTurn();
        }
    }
}
