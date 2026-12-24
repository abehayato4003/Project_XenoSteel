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

    public static class SocketDirectionExtensions
    {
        public static Quaternion ToLocalRotation(this SocketDirection direction) => direction switch
        {
            SocketDirection.PositiveX => Quaternion.Euler(0f, 90f, 0f),
            SocketDirection.NegativeX => Quaternion.Euler(0f, -90f, 0f),
            SocketDirection.PositiveY => Quaternion.Euler(-90f, 0f, 0f),
            SocketDirection.NegativeY => Quaternion.Euler(90f, 0f, 0f),
            SocketDirection.NegativeZ => Quaternion.Euler(0f, 180f, 0f),
            _ => Quaternion.identity
        };
    }

    // 武器や刀身のPrefabルートで、子階層内の装着点と発生点を指定する。
    public sealed class XenoSteelWeaponSocket : MonoBehaviour
    {
        public Transform gripSocket;
        [Tooltip("機体のWeapon Socketのローカル軸で握り姿勢を補正する。Gripの位置は変わらない。")]
        public Vector3 gripRotationOffset;
        public Transform effectSocket;
        public SocketDirection effectDirection;
    }
}
