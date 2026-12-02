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
    /// Экран выбора 1 из N карточек: пассивка после этажа (Docs/design/Пассивки.md), дар фонтана, сделка святилища.
    /// Панель и карточки собраны в сцене; код только заполняет их. Время на паузе, выбор — клик или 1/2/3.
    /// Пассивку пропустить нельзя; фонтан и святилище — Esc (отказ).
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

        /// <summary>Карточка выбора. Disabled — серая, не выбирается (подпись объясняет почему).</summary>
        public struct Option
        {
            public string Title, Text;
            public Sprite Icon;
            public bool Disabled;
        }

        [SerializeField] GameObject panel;
        [SerializeField] TextMeshProUGUI header;
        [SerializeField] Card[] cards = Array.Empty<Card>();

        IReadOnlyList<Option> _options;
        Action<int> _onPick;
        bool _cancellable;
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

        /// <summary>Пассивки после этажа. look — иконка и описание по id пассивки.</summary>
        public void Show(List<PassiveInstance> options, Func<string, (Sprite icon, string text)> look, Action<PassiveInstance> onPick)
        {
            if (options == null || options.Count == 0) { onPick?.Invoke(null); return; }
            var list = new List<Option>();
            foreach (var p in options)
            {
                var (icon, text) = look != null ? look(p.Id) : (null, "");
                list.Add(new Option { Title = p.DisplayName, Text = text, Icon = icon });
            }
            ShowOptions("Выбери пассивку (1 / 2 / 3)", list, false, i => onPick?.Invoke(i >= 0 ? options[i] : null));
        }

        /// <summary>Общий выбор: onPick(индекс) или onPick(-1) при отказе (Esc, если cancellable).</summary>
        public void ShowOptions(string headerText, IReadOnlyList<Option> options, bool cancellable, Action<int> onPick)
        {
            if (options == null || options.Count == 0) { onPick?.Invoke(-1); return; }
            _options = options; _onPick = onPick; _cancellable = cancellable;
            if (header) header.text = headerText;
            for (int i = 0; i < cards.Length; i++)
            {
                bool has = i < options.Count;
                if (cards[i].button) { cards[i].button.gameObject.SetActive(has); if (has) cards[i].button.interactable = !options[i].Disabled; }
                if (!has) continue;
                if (cards[i].icon) { cards[i].icon.sprite = options[i].Icon; cards[i].icon.enabled = options[i].Icon != null; }
                if (cards[i].title) cards[i].title.text = $"{i + 1}. {options[i].Title}";
                if (cards[i].description) cards[i].description.text = options[i].Text;
            }
            if (!IsOpen) _timeScale = Time.timeScale;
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
            else if (_cancellable && kb.escapeKey.wasPressedThisFrame) Close(-1);
        }

        public void Pick(int index)
        {
            if (!IsOpen || _options == null || index < 0 || index >= _options.Count || _options[index].Disabled) return;
            Close(index);
        }

        void Close(int index)
        {
            var onPick = _onPick;
            _options = null; _onPick = null;
            if (panel) panel.SetActive(false);
            Time.timeScale = _timeScale <= 0f ? 1f : _timeScale;
            onPick?.Invoke(index);
        }
    }
}
