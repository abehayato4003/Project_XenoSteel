using UnityEngine;

namespace XenoSteel.Combat
{
    [ExecuteAlways]
    [AddComponentMenu("XenoSteel/Propulsion Mesh")]
    public sealed class XenoSteelPropulsionMesh : XenoSteelMovementEffect
    {
        [SerializeField] private MeshRenderer effectMesh;
        [SerializeField, ColorUsage(false)] private Color color = Color.white;
        [SerializeField, Min(0.01f)] private float width = 1f;
        [SerializeField, Min(0.01f)] private float height = 1f;
        [SerializeField, Min(0.01f)] private float length = 1f;
        [SerializeField, Range(0f, 1f)] private float opacity = 1f;
        [SerializeField, Min(0f)] private float emission = 1f;
        [SerializeField, Range(0f, 0.3f)] private float lengthVariation = 0.03f;
        [SerializeField, Range(0f, 0.3f)] private float widthVariation = 0.02f;
        [SerializeField, Min(0f)] private float variationFrequency = 3f;

        private static readonly int Tint = Shader.PropertyToID("_Tint");
        private MaterialPropertyBlock properties;
        private float intensity = 1f;
        private bool managed;
        private bool refresh;

        private void OnEnable() => ApplyAppearance();
        private void OnValidate() => refresh = true;

        private void Update()
        {
            if (refresh || (!managed && Application.IsPlaying(gameObject)))
                ApplyAppearance();
        }

        public override void SetIntensity(float value)
        {
            managed = true;
            intensity = Mathf.Clamp01(value);
            ApplyAppearance();
        }

        private void ApplyAppearance()
        {
            refresh = false;
            if (effectMesh == null)
                return;

            float variation = Application.IsPlaying(gameObject)
                ? Mathf.Sin(Time.time * variationFrequency * (2f * Mathf.PI))
                : 0f;
            float breadth = (1f + widthVariation * variation) * Mathf.Lerp(0.55f, 1f, intensity);
            float extension = (1f + lengthVariation * variation) * intensity;
            effectMesh.transform.localScale = new Vector3(width * breadth, height * breadth, length * extension);

            properties ??= new MaterialPropertyBlock();
            effectMesh.GetPropertyBlock(properties);
            var tint = color * emission;
            tint.a = opacity * intensity;
            properties.SetColor(Tint, tint);
            effectMesh.SetPropertyBlock(properties);
        }
    }
}
