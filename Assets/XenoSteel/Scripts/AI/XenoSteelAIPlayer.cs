using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using TurnBasedStrategyFramework.Common.Controllers;
using TurnBasedStrategyFramework.Common.Controllers.GameResolvers;
using TurnBasedStrategyFramework.Common.Players;
using TurnBasedStrategyFramework.Unity.AI;
using TurnBasedStrategyFramework.Unity.Players;
using UnityEngine;
using UnityEngine.InputSystem;

namespace XenoSteel.AI
{
    /// <summary>
    /// Runs the framework AI turn while treating turn-end cancellation as normal flow.
    /// </summary>
    public class XenoSteelAIPlayer : Player
    {
        [SerializeField] private bool _debugMode;
        [SerializeField] private int _turnStartDelay;
        [SerializeField] private int _unitDelay = 250;
        [SerializeField] private UnityUnitSelector _unitSelector;

        private CancellationTokenSource _activeTurn;
        private GridController _gridController;

        public override PlayerType PlayerType { get; set; } = PlayerType.AutomatedPlayer;

        public override void Initialize(GridController gridController)
        {
            CancelActiveTurn();
            if (_gridController != null)
            {
                _gridController.GameEnded -= OnGameEnded;
                _gridController.TurnEnded -= OnTurnEnded;
            }

            _gridController = gridController;
            _activeTurn = new CancellationTokenSource();
            gridController.GameEnded += OnGameEnded;
            gridController.TurnEnded += OnTurnEnded;
        }

        public override async void Play(GridController gridController)
        {
            CancelActiveTurn();
            _activeTurn = new CancellationTokenSource();
            CancellationTokenSource turn = _activeTurn;
            CancellationToken token = turn.Token;

            try
            {
                await Awaitable.WaitForSecondsAsync(
                    Mathf.Max(0, _turnStartDelay) / 1000f,
                    token
                );

                if (_unitSelector == null || token.IsCancellationRequested)
                {
                    return;
                }

                var playableUnits = gridController.TurnContext
                    .PlayableUnits()
                    .ToList();

                foreach (var playableUnit in _unitSelector.SelectNext(
                             () => playableUnits,
                             gridController))
                {
                    if (token.IsCancellationRequested)
                    {
                        return;
                    }

                    await gridController.UnitManager.MarkAsSelected(playableUnit);
                    playableUnit.InvokeUnitSelected();

                    if (_debugMode)
                    {
                        await WaitForKeypress(token);
                    }

                    await Awaitable.WaitForSecondsAsync(
                        Mathf.Max(0, _unitDelay) / 1000f,
                        token
                    );

                    if (token.IsCancellationRequested)
                    {
                        return;
                    }

                    await playableUnit.BehaviourTree.Execute(_debugMode);

                    if (token.IsCancellationRequested)
                    {
                        return;
                    }

                    await gridController.UnitManager.MarkAsFriendly(
                        new[] { playableUnit }
                    );
                    await gridController.UnitManager.MarkAsFinished(
                        new[] { playableUnit }
                    );
                    playableUnit.InvokeUnitDeselected();
                }

                if (!token.IsCancellationRequested)
                {
                    gridController.EndTurn();
                }
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                // A turn or game transition canceled the pending AI work.
            }
            finally
            {
                if (ReferenceEquals(_activeTurn, turn))
                {
                    _activeTurn.Dispose();
                    _activeTurn = null;
                }
            }
        }

        private async Task WaitForKeypress(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                if (Keyboard.current != null &&
                    Keyboard.current[Key.N].wasPressedThisFrame)
                {
                    return;
                }

                await Awaitable.NextFrameAsync();
            }
        }

        private void OnTurnEnded(TurnTransitionParams transition)
        {
            CancelActiveTurn();
        }

        private void OnGameEnded(GameResult result)
        {
            CancelActiveTurn();
        }

        private void CancelActiveTurn()
        {
            if (_activeTurn == null)
            {
                return;
            }

            // CancelでPlayのfinallyが同期的に走っても同じCTSを二重解放しない。
            var turn = _activeTurn;
            _activeTurn = null;
            turn.Cancel();
            turn.Dispose();
        }

        private void OnDestroy()
        {
            CancelActiveTurn();
            if (_gridController != null)
            {
                _gridController.GameEnded -= OnGameEnded;
                _gridController.TurnEnded -= OnTurnEnded;
            }
        }
    }
}
