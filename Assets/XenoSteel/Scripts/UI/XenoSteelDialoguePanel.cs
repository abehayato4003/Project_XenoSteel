using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace XenoSteel.Combat.UI
{
    public sealed class XenoSteelDialoguePanel : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] private TMP_Text speaker;
        [SerializeField] private TMP_Text body;
        [SerializeField] private Image portrait;

        private DialogueData dialogue;
        private int lineIndex;

        public void Play(DialogueData data)
        {
            if (data == null || data.lines.Length == 0)
            {
                Hide();
                return;
            }

            dialogue = data;
            lineIndex = 0;
            ShowLine(data.lines[0]);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (dialogue == null || eventData.button != PointerEventData.InputButton.Left)
                return;

            lineIndex++;
            if (lineIndex >= dialogue.lines.Length)
                Hide();
            else
                ShowLine(dialogue.lines[lineIndex]);
        }

        public void Show(string speakerName, string message)
        {
            dialogue = null;
            ShowLine(new DialogueData.Line { speakerName = speakerName, message = message });
        }

        private void ShowLine(DialogueData.Line line)
        {
            speaker.text = line.speakerName;
            body.text = line.message;
            portrait.sprite = line.portrait;
            portrait.gameObject.SetActive(line.portrait != null);
            float inset = line.portrait != null ? portrait.rectTransform.rect.width + 5f : 0f;
            speaker.margin = body.margin = new Vector4(inset, 0, 0, 0);
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            dialogue = null;
            gameObject.SetActive(false);
        }
    }
}
