using UnityEngine;

namespace XenoSteel.Combat
{
    [ExecuteAlways]
    public class XenoSteelBeamBlade : MonoBehaviour
    {
        [SerializeField] private Color color = new(0.13f, 0.8f, 1f);
        [SerializeField, Min(0.01f)] private float length = 1.3f;
        [SerializeField, Min(0.01f)] private float thickness = 0.11f;
        [SerializeField, Min(0)] private float emission = 2f;

        [SerializeField] private LineRenderer core;
        [SerializeField] private LineRenderer glow;
        [SerializeField] private Transform tip;

        private static readonly int Tint = Shader.PropertyToID("_Tint");
        private MaterialPropertyBlock properties;
        private float extension = 1f;
        private bool refresh;

        private void OnEnable() => ApplyAppearance();

        private void OnValidate() => refresh = true;

        private void Update()
        {
            if (refresh)
                ApplyAppearance();
        }

        public void SetExtension(float value)
        {
            extension = Mathf.Clamp01(value);
            var end = Vector3.forward * (length * extension);
            SetEnd(core, end);
            SetEnd(glow, end);
            if (tip != null)
                tip.localPosition = end;
        }

        private void ApplyAppearance()
        {
            refresh = false;
            properties ??= new MaterialPropertyBlock();
            ConfigureLine(core, thickness, Color.Lerp(color, Color.white, 0.7f), 1f);
            ConfigureLine(glow, thickness * 2.5f, color, 0.45f);
            SetExtension(extension);
        }

        private void ConfigureLine(LineRenderer line, float width, Color tint, float opacity)
        {
            if (line == null)
                return;

            line.widthMultiplier = width;
            line.positionCount = 3;
            line.SetPosition(0, Vector3.zero);
            tint *= emission;
            tint.a = opacity;
            line.GetPropertyBlock(properties);
            properties.SetColor(Tint, tint);
            line.SetPropertyBlock(properties);
        }

        private static void SetEnd(LineRenderer line, Vector3 end)
        {
            if (line == null || line.positionCount != 3)
                return;

            line.SetPosition(1, end * 0.85f);
            line.SetPosition(2, end);
        }
    }
}
