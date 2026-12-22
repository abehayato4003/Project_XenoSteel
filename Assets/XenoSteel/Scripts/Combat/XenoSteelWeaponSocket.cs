using UnityEngine;

namespace XenoSteel.Combat
{
    public enum SocketDirection
    {
        [InspectorName("+Z")] PositiveZ = 0,
        [InspectorName("+X")] PositiveX,
        [InspectorName("-X")] NegativeX,
        [InspectorName("+Y")] PositiveY,
        [InspectorName("-Y")] NegativeY,
        [InspectorName("-Z")] NegativeZ
    }

    // 武器や刀身のPrefabルートで、子階層内の装着点と発生点を指定する。
    public sealed class XenoSteelWeaponSocket : MonoBehaviour
    {
        public Transform gripSocket;
        public Transform effectSocket;
        public SocketDirection effectDirection;
    }
}
