using TMPro;
using UnityEngine;

namespace XenoSteel.Combat.UI
{
    public sealed class XenoSteelDialoguePanel : MonoBehaviour
    {
        [SerializeField] private TMP_Text speaker;
        [SerializeField] private TMP_Text body;

        public void Show(string speakerName, string message)
        {
            speaker.text = speakerName;
            body.text = message;
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }
    }
}
