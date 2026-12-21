using System.Threading.Tasks;
using TurnBasedStrategyFramework.Unity.Highlighters;
using UnityEngine;

namespace XenoSteel.Combat
{
    // TBSFの各状態で同じ平面を共有する。セルのUnMarkだけはMaterialを空にする。
    public sealed class BattlefieldHighlighter : Highlighter
    {
        [SerializeField] private MeshRenderer overlay;
        [SerializeField] private Material material;

        public override Task Apply(IHighlightParams @params)
        {
            if (overlay != null)
            {
                if (material != null)
                    overlay.sharedMaterial = material;

                // ユニットのGameObjectの表示許可はXenoSteelUnitVisibilityに任せる。
                overlay.enabled = material != null;
            }

            return Task.CompletedTask;
        }
    }
}
