using System;
using FotF.Logic.Loot;
using FotF.View.Combat;
using FotF.View.Heroes;
using TMPro;
using UnityEngine;

namespace FotF.View.World
{
    /// <summary>
    /// Действие в комнате-сервисе (фонтан, святилище, прилавок торговца): подсказка и обработчик ставит RunDirector.
    /// Один компонент на каждую «кнопку в мире» (чаша фонтана, алтарь, товар на прилавке).
    /// </summary>
    public sealed class ServicePointView : MonoBehaviour, IInteractable
    {
        [Tooltip("Подпись над точкой (цена товара, «Полное лечение»…)")]
        [SerializeField] TextMeshPro label;
        [SerializeField] SpriteRenderer icon;

        public Func<string> PromptText { get; set; }
        public Action<HeroController> OnUse { get; set; }
        public bool Enabled { get; set; } = true;

        public bool CanInteract => Enabled && OnUse != null;
        public string Prompt => PromptText != null ? PromptText() : "";
        public Vector3 Position => transform.position;
        public void Interact(HeroController hero) { if (CanInteract) OnUse(hero); }

        public void SetLabel(string text) { if (label) label.text = text; }
        public void SetIcon(Sprite s) { if (icon) { icon.sprite = s; icon.enabled = s != null; } }
    }
}
