using UnityEngine;

namespace XenoSteel.Combat
{
    /// <summary>Optional prefab behaviour driven from zero to one and back during movement.</summary>
    public abstract class XenoSteelMovementEffect : MonoBehaviour
    {
        public abstract void SetIntensity(float intensity);
    }
}
