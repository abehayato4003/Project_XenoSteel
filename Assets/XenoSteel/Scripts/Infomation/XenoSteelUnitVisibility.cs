using TurnBasedStrategyFramework.Common.Units;
using UnityEngine;

namespace XenoSteel.Information
{
    public class XenoSteelUnitVisibility : MonoBehaviour
    {
        [SerializeField]
        private GameObject visualRoot;

        [SerializeField]
        private GameObject highlightObject;

        [SerializeField]
        private GameObject visionLight;

        private bool _visible;

        // Radarや最終確認地点ではなく、描画側の表示許可を使う。
        public static bool CanPresent(IUnit unit)
        {
            var component = unit as Component;
            if (component == null || !component.gameObject.activeInHierarchy)
                return false;

            var visibility = component.GetComponent<XenoSteelUnitVisibility>();
            if (visibility == null || visibility.visualRoot == null)
                return unit.PlayerNumber == 0;

            return (unit.PlayerNumber == 0 || visibility._visible) &&
                   visibility.visualRoot.activeInHierarchy;
        }

        public void SetVisible(bool visible)
        {
            _visible = visible;
            if (visualRoot != null)
                visualRoot.SetActive(visible);

            if (highlightObject != null)
                highlightObject.SetActive(visible);

            if (visionLight != null)
                visionLight.SetActive(visible);
        }

        public void SetVisionLightVisible(bool visible)
        {
            if (visionLight != null)
                visionLight.SetActive(visible);
        }

        public void SetVisualOnlyVisible(bool visible)
        {
            _visible = visible;
            if (visualRoot != null)
                visualRoot.SetActive(visible);

            if (highlightObject != null)
                highlightObject.SetActive(false);

            if (visionLight != null)
                visionLight.SetActive(false);
        }
    }
}
