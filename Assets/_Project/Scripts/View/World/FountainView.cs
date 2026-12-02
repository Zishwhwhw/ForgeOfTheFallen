using System.Collections.Generic;
using FotF.View.Heroes;
using FotF.View.UI;
using UnityEngine;

namespace FotF.View.World
{
    /// <summary>
    /// Фонтан (Docs/design/Фонтан.md, GDD §7.9): один раз за этаж — полное лечение или +15 макс. HP.
    /// Выбор на экране карточек; Esc — уйти, фонтан остаётся полным.
    /// </summary>
    public sealed class FountainView : MonoBehaviour, IInteractable
    {
        [SerializeField] SpriteRenderer body;
        [SerializeField] Color usedTint = new Color(0.45f, 0.45f, 0.55f, 1f);

        bool _used;
        public bool Used => _used;
        public bool CanInteract => !_used;
        public string Prompt => "E — фонтан";
        public Vector3 Position => transform.position;

        public void Interact(HeroController hero)
        {
            if (_used) return;
            var floor = FindAnyObjectByType<FloorRunner>();
            var choice = floor ? floor.Choice : null;
            int bonus = floor && floor.Constants ? floor.Constants.healing.Int("fountainMaxHpBonus", 15) : 15;
            bool hurt = hero.State.Hp < hero.State.MaxHp;
            var options = new List<PassiveChoiceView.Option>
            {
                new PassiveChoiceView.Option { Title = "Исцеление", Text = hurt ? "HP до максимума" : "HP уже полное", Disabled = !hurt },
                new PassiveChoiceView.Option { Title = "Крепость", Text = $"+{bonus} к макс. HP на весь забег" },
            };
            if (choice == null) { Apply(hero, hurt ? 0 : 1, bonus); return; }
            choice.ShowOptions("Фонтан: выбери дар (Esc — уйти)", options, true, i => Apply(hero, i, bonus));
        }

        /// <summary>0 — исцеление, 1 — крепость, -1 — отказ.</summary>
        public void Apply(HeroController hero, int index, int bonus)
        {
            if (_used || index < 0) return;
            if (index == 0) hero.HealFull();
            else hero.AddMaxHp(bonus);
            _used = true;
            if (body) body.color = usedTint;
            var hud = FindAnyObjectByType<FotF.View.UI.HeroHudView>();
            if (hud) hud.ShowAnnouncement(index == 0 ? "Фонтан: HP восстановлено" : $"Фонтан: +{bonus} к макс. HP");
        }
    }
}
