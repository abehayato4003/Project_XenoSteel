using System;
using UnityEngine;

namespace XenoSteel.Information
{
    [DisallowMultipleComponent]
    [AddComponentMenu("XenoSteel/Vision Light Receivers")]
    public sealed class XenoSteelVisionLightReceivers : MonoBehaviour
    {
        [SerializeField] private Transform[] terrainRoots = Array.Empty<Transform>();
        [SerializeField] private RenderingLayerMask receiverLayer = 2u;

        private void Awake()
        {
            foreach (var root in terrainRoots)
            {
                if (root == null)
                    continue;

                foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
                    renderer.renderingLayerMask |= (uint)receiverLayer;
            }
        }
    }
}
