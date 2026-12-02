using System;
using System.Collections.Generic;
using FotF.State;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace FotF.View.UI
{
    /// <summary>
    /// Выбор пассивки 1 из 3 после этажа (Docs/design/Пассивки.md). Панель и 3 карточки собраны в сцене;
    /// код только заполняет их. Время на паузе, выбор — клик по карточке или 1/2/3. Пропустить нельзя.
    /// </summary>
    public sealed class PassiveChoiceView : MonoBehaviour
    {
        [Serializable]
        public sealed class Card
        {
            public Button button;
            public Image icon;
            public TextMeshProUGUI title;
            public TextMeshProUGUI description;
        }

        [SerializeField] GameObject panel;
        [SerializeField] Card[] cards = Array.Empty<Card>();

        List<PassiveInstance> _options;
        Action<PassiveInstance> _onPick;
        Func<string, (Sprite icon, string text)> _look;
        float _timeScale = 1f;

        public bool IsOpen => panel && panel.activeSelf;

        void Awake()
        {
            if (panel) panel.SetActive(false);
            for (int i = 0; i < cards.Length; i++)
            {
                int index = i;
                if (cards[i].button) cards[i].button.onClick.AddListener(() => Pick(index));
            }
        }

        /// <summary>Показать варианты. look — иконка и описание по id пассивки.</summary>
        public void Show(List<PassiveInstance> options, Func<string, (Sprite icon, string text)> look, Action<PassiveInstance> onPick)
        {
            if (options == null || options.Count == 0) { onPick?.Invoke(null); return; }
            _options = options; _onPick = onPick; _look = look;
            for (int i = 0; i < cards.Length; i++)
            {
                bool has = i < options.Count;
                if (cards[i].button) cards[i].button.gameObject.SetActive(has);
                if (!has) continue;
                var (icon, text) = look != null ? look(options[i].Id) : (null, "");
                if (cards[i].icon) { cards[i].icon.sprite = icon; cards[i].icon.enabled = icon != null; }
                if (cards[i].title) cards[i].title.text = $"{i + 1}. {options[i].DisplayName}";
                if (cards[i].description) cards[i].description.text = text;
            }
            _timeScale = Time.timeScale;
            Time.timeScale = 0f;
            if (panel) panel.SetActive(true);
        }

        void Update()
        {
            if (!IsOpen || _options == null) return;
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.digit1Key.wasPressedThisFrame) Pick(0);
            else if (kb.digit2Key.wasPressedThisFrame) Pick(1);
            else if (kb.digit3Key.wasPressedThisFrame) Pick(2);
        }

        public void Pick(int index)
        {
            if (!IsOpen || _options == null || index < 0 || index >= _options.Count) return;
            var chosen = _options[index];
            _options = null;
            if (panel) panel.SetActive(false);
            Time.timeScale = _timeScale <= 0f ? 1f : _timeScale;
            _onPick?.Invoke(chosen);
        }
    }
}
