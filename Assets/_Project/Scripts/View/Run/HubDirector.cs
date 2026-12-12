using System;
using FotF.Data;
using FotF.Logic.Save;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FotF.View.Run
{
    /// <summary>
    /// Убежище (GDD §9, срез): выбор героя, открытие Мага за кристаллы, портал в забег. Серая коробка — UI-панель;
    /// пещера-оазис и реплики — позже по art bible.
    /// </summary>
    public sealed class HubDirector : MonoBehaviour
    {
        [Serializable]
        public sealed class HeroCard
        {
            public HeroDefinition hero;
            public Button select;
            public TextMeshProUGUI label;
            public Image portrait;
        }

        [SerializeField] HeroCard[] cards = Array.Empty<HeroCard>();
        [SerializeField] Button portalButton;
        [SerializeField] TextMeshProUGUI crystalsText, statsText, messageText;

        string _selected;

        void Start()
        {
            var p = GameSession.Profile;
            foreach (var c in cards)
                if (c.hero && c.hero.unlockedFromStart && !p.UnlockedHeroes.Contains(c.hero.id)) p.UnlockedHeroes.Add(c.hero.id);
            _selected = MetaService.IsUnlocked(p, p.LastHeroId) ? p.LastHeroId : "hero.knight";
            foreach (var c in cards)
            {
                var card = c;
                if (card.select) card.select.onClick.AddListener(() => OnCard(card));
            }
            if (portalButton) portalButton.onClick.AddListener(EnterPortal);
            Refresh();
        }

        void OnCard(HeroCard c)
        {
            if (!c.hero) return;
            var p = GameSession.Profile;
            if (!MetaService.IsUnlocked(p, c.hero.id))
            {
                if (!MetaService.TryUnlock(p, c.hero.id, c.hero.unlockPrice)) { Message($"Нужно {c.hero.unlockPrice} кристаллов"); return; }
                GameSession.SaveProfile();
                Message($"Открыт: {HeroName(c.hero)}");
            }
            _selected = c.hero.id;
            Refresh();
        }

        void EnterPortal()
        {
            GameSession.SelectedHeroId = _selected;
            SceneManager.LoadScene(GameSession.RunScene);
        }

        void Refresh()
        {
            var p = GameSession.Profile;
            if (crystalsText) crystalsText.text = $"Кристаллы: {p.Crystals}";
            if (statsText) statsText.text = $"Забегов: {p.RunsStarted} · Побед: {p.Victories} · Лучший этаж: {p.BestFloor} · Сплавов: {p.FusionsMade} · Пар в дневнике: {p.FusionJournal.Count}";
            foreach (var c in cards)
            {
                if (!c.hero) continue;
                bool unlocked = MetaService.IsUnlocked(p, c.hero.id);
                if (c.label) c.label.text = HeroName(c.hero) + (c.hero.id == _selected ? "  ✓" : unlocked ? "" : $"  — {c.hero.unlockPrice} кристаллов");
                if (c.portrait) c.portrait.color = unlocked ? Color.white : new Color(0.3f, 0.3f, 0.3f, 1f);
            }
        }

        static string HeroName(HeroDefinition h) => h.id.Replace("hero.", "");

        void Message(string t) { if (messageText) messageText.text = t; }
    }
}
