using System;
using System.Collections.Generic;
using FotF.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using FotF.Utils.Localization;
using FotF.View.UI.Localization;

namespace FotF.View.UI
{
    /// <summary>Выбор пассивки 1 из 3 после этажа и после босса (GDD §7.2). Три кнопки собраны в префабе панели.</summary>
    public sealed class PassiveChoiceView : MonoBehaviour
    {
        [Serializable]
        public sealed class Option
        {
            public Button button;
            public TextMeshProUGUI title;
            public TextMeshProUGUI description;
            public Image icon;
        }

        [SerializeField] GameObject panel;
        [SerializeField] TextMeshProUGUI header;
        [SerializeField] Option[] options = new Option[3];
        [SerializeField] Button skipButton;

        Action<string> _picked;

        void Awake() { if (panel) panel.SetActive(false); }

        public bool Visible => panel && panel.activeSelf;

        public void Show(string title, IReadOnlyList<PassiveDefinition> passives, Action<string> picked)
        {
            _picked = picked;
            if (header) header.text = title;
            for (int i = 0; i < options.Length; i++)
            {
                var o = options[i];
                bool on = i < passives.Count && passives[i] != null;
                if (o.button) o.button.gameObject.SetActive(on);
                if (!on) continue;
                var p = passives[i];
                if (o.title) o.title.text = Names.Of(p.id, p.displayName);
                if (o.description) o.description.text = Loc.TryGet(p.id + ".desc", out var desc) ? desc : p.effect;
                if (o.icon) { o.icon.sprite = p.icon; o.icon.enabled = p.icon; }
                string id = p.id;
                o.button.onClick.RemoveAllListeners();
                o.button.onClick.AddListener(() => Pick(id));
            }
            if (skipButton) { skipButton.onClick.RemoveAllListeners(); skipButton.onClick.AddListener(() => Pick(null)); }
            if (panel) panel.SetActive(true);
        }

        void Pick(string id)
        {
            if (panel) panel.SetActive(false);
            var cb = _picked; _picked = null;
            cb?.Invoke(id);
        }
    }
}
