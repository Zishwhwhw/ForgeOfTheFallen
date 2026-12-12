using System;
using FotF.View.Combat;
using FotF.View.Heroes;
using UnityEngine;
using FotF.Utils.Localization;

namespace FotF.View.World
{
    /// <summary>
    /// Сундук после зачистки комнаты (GDD §7.9). В забеге лут решает RunService (Opener ставит RunDirector);
    /// в серой коробке без директора даёт только золото из goldRange.
    /// </summary>
    public sealed class ChestView : MonoBehaviour, IInteractable
    {
        [SerializeField] SpriteRenderer body;
        [SerializeField] Sprite openedSprite;
        [SerializeField] DamageNumberView floatingTextPrefab;
        [Tooltip("Только серая коробка: золото из сундука (GDD §7.9: 10–25). В забеге — из constants.json")]
        [SerializeField] Vector2Int goldRange = new Vector2Int(10, 25);

        /// <summary>Открытие в забеге: RunDirector выдаёт лут у позиции сундука.</summary>
        public Action<ChestView, HeroController> Opener { get; set; }

        bool _opened;
        public bool CanInteract => !_opened;
        public string Prompt => Loc.T("prompt.chest");
        public Vector3 Position => transform.position;

        public void Interact(HeroController hero)
        {
            if (_opened) return;
            _opened = true;
            if (openedSprite && body) body.sprite = openedSprite;
            else if (body) body.color = new Color(0.7f, 0.7f, 0.7f, 1f);
            if (Opener != null) { Opener(this, hero); return; }
            int gold = UnityEngine.Random.Range(goldRange.x, goldRange.y + 1);
            hero.AddGold(gold);
            if (floatingTextPrefab) Instantiate(floatingTextPrefab, transform.position + Vector3.up, Quaternion.identity).Show(gold, true);
        }
    }
}
