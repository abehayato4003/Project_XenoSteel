using TurnBasedStrategyFramework.Common.Controllers;
using TurnBasedStrategyFramework.Common.Units.Abilities;
using TurnBasedStrategyFramework.Common.Units;
using TurnBasedStrategyFramework.Unity.Units;
using TurnBasedStrategyFramework.Unity.Units.Abilities;
using XenoSteel.Core;
using UnityEngine;

namespace XenoSteel.Information
{
    public class XenoSteelRadarAbility : Ability
    {
        private IGridController _gridController;

        private int _lastUsedRound = -1;
        private int _lastUsedTurnIndex = -1;

        public bool CanUseRadar()
        {
            if (_gridController == null || _gridController.GridState is Combat.SkillExecutionState)
                return false;

            var turnResolver =
                _gridController.TurnResolver
                    as XenoSteel.Core.XenoSteelTurnResolver;

            if (turnResolver == null)
                return false;

            if (turnResolver.TurnOrder == null)
                return false;

            if (turnResolver.CurrentIndex < 0 ||
                turnResolver.CurrentIndex >= turnResolver.TurnOrder.Count)
                return false;

            IUnit currentUnit =
                turnResolver.TurnOrder[turnResolver.CurrentIndex];

            if (currentUnit != UnitReference)
                return false;

            if (_lastUsedRound != turnResolver.CurrentRound ||
                _lastUsedTurnIndex != turnResolver.CurrentIndex)
            {
                return true;
            }

            return false;
        }

        public override void Initialize(IGridController gridController)
        {
            base.Initialize(gridController);
            _gridController = gridController;

            _lastUsedRound = -1;
            _lastUsedTurnIndex = -1;
        }

        public override bool CanPerform(IGridController gridController)
        {
            return true;
        }

        public void ExecuteRadar(IGridController gridController)
        {
            if (gridController?.GridState is Combat.SkillExecutionState)
                return;

            var unit = UnitReference as Unit;

            if (unit == null)
                return;

            XenoSteelInformationManager informationManager =
                Object.FindFirstObjectByType<XenoSteelInformationManager>();

            if (informationManager == null)
            {
                Debug.Log("Radar: InformationManager not found");
                return;
            }

            XenoSteelRadarSystem radarSystem =
                new XenoSteelRadarSystem();

            var turnResolver =
                gridController.TurnResolver
                    as XenoSteel.Core.XenoSteelTurnResolver;

            if (turnResolver == null)
            {
                Debug.Log("Radar: TurnResolver not found");
                return;
            }

            radarSystem.UpdateRadarInformation(
                unit,
                gridController,
                informationManager,
                turnResolver.CurrentRound
            );

            XenoSteelVisionManager visionManager =
                Object.FindFirstObjectByType<XenoSteelVisionManager>();

            if (visionManager != null)
            {
                visionManager.UpdateTacticalMapEnemyMarkers();
            }

            _lastUsedRound = turnResolver.CurrentRound;
            _lastUsedTurnIndex = turnResolver.CurrentIndex;

            Debug.Log(
                $"Manual Radar: Unit={unit.UnitID}, " +
                $"Round={_lastUsedRound}, " +
                $"TurnIndex={_lastUsedTurnIndex}"
            );
        }

        public void ExecuteFromUI()
        {
            if (_gridController == null)
            {
                Debug.LogError("Radar: GridController not initialized.");
                return;
            }

            OnAbilitySelected(_gridController);
        }
    }
}
