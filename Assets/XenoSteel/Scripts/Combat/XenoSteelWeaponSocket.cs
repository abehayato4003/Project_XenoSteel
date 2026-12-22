using UnityEngine;

namespace XenoSteel.Combat
{
    // 武器や刀身のPrefabルートで、子階層内の装着点と発生点を指定する。
    public sealed class XenoSteelWeaponSocket : MonoBehaviour
    {
        public Transform gripSocket;
        public Transform effectSocket;
    }
}
