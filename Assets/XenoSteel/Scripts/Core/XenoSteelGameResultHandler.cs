using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

using TurnBasedStrategyFramework.Common.Controllers.GameResolvers;
using TurnBasedStrategyFramework.Unity.Controllers;
using XenoSteel.Combat;

namespace XenoSteel.Core
{
    public class XenoSteelGameResultHandler : MonoBehaviour
    {
        [SerializeField] private UnityGridController _gridController;
        [SerializeField] private StageData _stageData;

        private void OnEnable()
        {
            Debug.Log("XenoSteelGameResultHandler: OnEnable");

            if (_gridController != null)
            {
                _gridController.GameEnded += HandleGameEnded;
                Debug.Log("XenoSteelGameResultHandler: GameEndedを購読しました。");
            }
            else
            {
                Debug.LogError("XenoSteelGameResultHandler: GridControllerが設定されていません。");
            }
        }

        private void OnDisable()
        {
            if (_gridController != null)
            {
                _gridController.GameEnded -= HandleGameEnded;
            }
        }

        private void HandleGameEnded(GameResult gameResult)
        {
            Debug.Log("XenoSteelGameResultHandler: HandleGameEndedが呼ばれました。");


            
            if (_stageData == null)
            {
                Debug.LogError("StageDataが設定されていません。");
                return;
            }

            foreach (var winner in gameResult.Winners)
            {
                if (winner.PlayerNumber == 0)
                {
                    XenoSteelStageProgress.ClearStage(_stageData);

                    Debug.Log(
                        $"Stage Clear: {_stageData.stageId}"
                    );

                    StartCoroutine(ReturnAfterDestructionEffects());
                    return;
                }
            }

            Debug.Log(
                $"Stage Defeat: {_stageData.stageId}"
            );

            StartCoroutine(ReturnAfterDestructionEffects());
        }

        private IEnumerator ReturnAfterDestructionEffects()
        {
            // UnitRemoved can resolve the result before other UnitDestroyed listeners run.
            yield return null;
            var scene = gameObject.scene;
            var effects = FindObjectsByType<XenoSteelExplosionPlayback>(FindObjectsSortMode.None)
                .Where(effect => effect.gameObject.scene == scene)
                .ToArray();
            while (effects.Any(effect => effect != null))
                yield return null;

            Debug.Log("ReturnToStageSelect: StageSelectへ移動します。");
            SceneManager.LoadScene("StageSelect");
        }
    }
}
