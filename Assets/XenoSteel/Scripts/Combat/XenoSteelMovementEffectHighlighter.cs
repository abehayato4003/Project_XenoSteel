using System.Threading.Tasks;
using TurnBasedStrategyFramework.Unity.Highlighters;
using UnityEngine;

namespace XenoSteel.Combat
{
    [AddComponentMenu("XenoSteel/Movement Effect Highlighter")]
    public sealed class XenoSteelMovementEffectHighlighter : Highlighter
    {
        [SerializeField] private XenoSteelUnitEffects unitEffects;
        [SerializeField] private bool startMovement;

        public override Task Apply(IHighlightParams parameters)
        {
            if (isActiveAndEnabled && unitEffects != null)
                unitEffects.SetMoving(startMovement);

            return Task.CompletedTask;
        }
    }
}
