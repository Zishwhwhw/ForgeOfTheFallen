using FotF.Utils.Localization;
using TMPro;
using UnityEngine;

namespace FotF.View.UI.Localization
{
    /// <summary>Статичная надпись UI по ключу: обновляется при смене языка. Ключ задаётся в Inspector.</summary>
    [RequireComponent(typeof(TMP_Text))]
    public sealed class LocalizedText : MonoBehaviour
    {
        [SerializeField] string key;
        TMP_Text _text;

        public string Key { get => key; set { key = value; Refresh(); } }

        void Awake() => _text = GetComponent<TMP_Text>();
        void OnEnable() { Loc.Changed += Refresh; Refresh(); }
        void OnDisable() => Loc.Changed -= Refresh;

        void Refresh()
        {
            if (_text == null) _text = GetComponent<TMP_Text>();
            if (_text != null && !string.IsNullOrEmpty(key)) _text.text = Loc.T(key);
        }
    }
}
