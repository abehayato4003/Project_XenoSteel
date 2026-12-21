using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using XenoSteel.Combat;

namespace XenoSteel.Units
{
    public sealed class XenoSteelSkillRow : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private Button selectButton;
        [SerializeField] private Button confirmButton;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text skillName;
        [SerializeField] private TMP_Text cost;
        [SerializeField] private Image border;
        [SerializeField] private Image selection;
        [SerializeField] private CanvasGroup contents;
        [SerializeField] private Color normalColor = new Color32(104, 103, 96, 255);
        [SerializeField] private Color hoverColor = new Color32(238, 231, 212, 255);
        [SerializeField, Range(0f, 1f)] private float disabledAlpha = 0.45f;

        public SkillData Skill { get; private set; }
        private bool _hovered;

        public void Initialize(Action select, Action confirm)
        {
            selectButton.onClick.AddListener(select.Invoke);
            confirmButton.onClick.AddListener(confirm.Invoke);
        }

        public void Bind(SkillData skill)
        {
            Skill = skill;
            icon.sprite = skill != null ? skill.icon : null;
            icon.enabled = icon.sprite != null;
            skillName.text = skill != null ? skill.skillName : "-";
            cost.text = skill != null ? $"EN  {skill.energyCost}" : string.Empty;
            _hovered = false;
        }

        public void SetState(bool usable, bool selected)
        {
            selectButton.interactable = usable;
            float alpha = usable ? 1f : disabledAlpha;
            if (contents.alpha != alpha)
                contents.alpha = alpha;
            selection.enabled = selected;
            bool confirm = selected && usable && Skill.targetType == SkillTargetType.None;
            if (confirmButton.gameObject.activeSelf != confirm)
                confirmButton.gameObject.SetActive(confirm);
            UpdateBorder();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _hovered = true;
            UpdateBorder();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _hovered = false;
            UpdateBorder();
        }

        private void UpdateBorder()
        {
            border.color = _hovered && selectButton.interactable ? hoverColor : normalColor;
        }
    }
}
