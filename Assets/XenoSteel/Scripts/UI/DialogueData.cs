using System;
using UnityEngine;

namespace XenoSteel.Combat.UI
{
    [CreateAssetMenu(menuName = "XenoSteel/Dialogue Data")]
    public sealed class DialogueData : ScriptableObject
    {
        [Serializable]
        public struct Line
        {
            public string speakerName;
            [TextArea(2, 5)] public string message;
            public Sprite portrait;
        }

        public Line[] lines = Array.Empty<Line>();
    }
}
