using System.Collections.Generic;
using FotF.Logic.Curses;
using FotF.State;
using FotF.View.Heroes;
using FotF.View.UI;
using UnityEngine;

namespace FotF.View.World
{
    /// <summary>
    /// Алтарь святилища (Docs/design/Проклятия и святилище.md, GDD §7.8): 2 сделки на выбор или очищение
    /// (снять одно проклятие вместе с плюсом). Одно действие на святилище; Esc — уйти без выбора.
    /// </summary>
    public sealed class ShrineView : MonoBehaviour, IInteractable
    {
        [SerializeField] SpriteRenderer body;
        [SerializeField] Color usedTint = new Color(0.45f, 0.45f, 0.55f, 1f);
        [SerializeField] int dealsOffered = 2;

        bool _used;
        List<CurseInstance> _offer;
        public bool Used => _used;
        public bool CanInteract => !_used;
        public string Prompt => "E — святилище";
        public Vector3 Position => transform.position;

        public void Interact(HeroController hero)
        {
            if (_used) return;
            var floor = FindAnyObjectByType<FloorRunner>();
            if (floor == null || floor.Choice == null) return;
            // Сделки на алтаре выпадают один раз — повторный подход показывает те же
            if (_offer == null) _offer = CurseRules.Offer(floor.CursePool(), hero.State, dealsOffered, floor.LootRng);
            var options = new List<PassiveChoiceView.Option>();
            foreach (var c in _offer)
                options.Add(new PassiveChoiceView.Option { Title = c.DisplayName, Text = CurseText.Describe(c), Icon = Icon(floor, c.Id) });
            bool canCleanse = hero.State.Curses.Count > 0;
            if (canCleanse) options.Add(new PassiveChoiceView.Option { Title = "Очищение", Text = "Снять одно проклятие.\nВместе с ним уйдёт и его плюс." });
            if (options.Count == 0) return;
            floor.Choice.ShowOptions("Святилище: сделка или очищение (Esc — уйти)", options, true, i =>
            {
                if (i < 0) return;
                if (i < _offer.Count) TakeDeal(hero, _offer[i]);
                else ChooseCleanse(hero, floor);
            });
        }

        public void TakeDeal(HeroController hero, CurseInstance c)
        {
            if (_used || c == null) return;
            hero.AddCurse(c);
            Finish("Сделка: " + c.DisplayName);
        }

        void ChooseCleanse(HeroController hero, FloorRunner floor)
        {
            var curses = new List<CurseInstance>(hero.State.Curses);
            var options = new List<PassiveChoiceView.Option>();
            foreach (var c in curses) options.Add(new PassiveChoiceView.Option { Title = c.DisplayName, Text = CurseText.Describe(c), Icon = Icon(floor, c.Id) });
            floor.Choice.ShowOptions("Очищение: какое проклятие снять? (Esc — назад)", options, true, i =>
            {
                if (i < 0) return;
                Cleanse(hero, curses[i].Id);
            });
        }

        public void Cleanse(HeroController hero, string id)
        {
            if (_used) return;
            var name = id;
            foreach (var c in hero.State.Curses) if (c.Id == id) name = c.DisplayName;
            hero.RemoveCurse(id);
            Finish("Снято: " + name);
        }

        void Finish(string message)
        {
            _used = true;
            if (body) body.color = usedTint;
            var hud = FindAnyObjectByType<HeroHudView>();
            if (hud) hud.ShowAnnouncement(message);
        }

        static Sprite Icon(FloorRunner floor, string id)
        {
            var d = floor.CurseDef(id);
            return d ? d.icon : null;
        }
    }

    /// <summary>Текст плюса и минуса сделки по эффекту и числам (без отдельного поля описания в конфиге).</summary>
    public static class CurseText
    {
        public static string Describe(CurseInstance c) =>
            $"<color=#63c74d>+ {Line(c.BonusEffect, c.BonusValues)}</color>\n<color=#e43b44>− {Line(c.PenaltyEffect, c.PenaltyValues)}</color>";

        static float V(Dictionary<string, float> v, string key, float fallback) => v != null && v.TryGetValue(key, out var x) ? x : fallback;

        public static string Line(string effect, Dictionary<string, float> v)
        {
            switch (effect)
            {
                case CurseRules.ManaPerKillEffect: return $"каждое убийство +{V(v, "mana", 1f):0} маны";
                case CurseRules.PotionHeal: return $"зелья лечат на {Mathf.RoundToInt(V(v, "multiplier", 0.5f) * 100)}%";
                case CurseRules.Gold: return $"золото ×{V(v, "multiplier", 2f):0.#}";
                case CurseRules.MimicChest: return $"{Mathf.RoundToInt(V(v, "chance", 0.2f) * 100)}% сундуков — мимики";
                case CurseRules.Crit: return $"+{Mathf.RoundToInt(V(v, "bonus", 0.25f) * 100)}% шанс крита";
                case CurseRules.LightRadius: return "свет вокруг героя меньше";
                case CurseRules.SpeedAndFireRate: return $"+{Mathf.RoundToInt(V(v, "bonus", 0.25f) * 100)}% скорость и скорострельность";
                case CurseRules.MaxHp: return $"{V(v, "amount", -25f):0} к макс. HP";
                default: return effect ?? "";
            }
        }
    }
}
