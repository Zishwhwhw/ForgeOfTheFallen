using System.Collections.Generic;

namespace FotF.State
{
    /// <summary>Запись дневника сплавов (GDD §6.3): пара родителей и что из неё уже выходило.</summary>
    public sealed class FusionJournalEntry
    {
        public string ParentA, ParentB;          // id в порядке сортировки — пара без учёта порядка
        public List<string> SeenDominances = new List<string>();
        public bool JackpotSeen;
        public int Times;
        public string LastName;
    }

    /// <summary>Мета-прогресс (profile.json, Architecture §8.4): только состояние и id, без чисел баланса.</summary>
    public sealed class ProfileState
    {
        public int Crystals;
        public List<string> UnlockedHeroes = new List<string> { "hero.knight" };
        public string LastHeroId = "hero.knight";
        public List<FusionJournalEntry> FusionJournal = new List<FusionJournalEntry>();
        public int RunsStarted, Victories, TotalKills, BestFloor, FusionsMade;
        /// <summary>Базовое оружие, которое игрок держал в руках в забегах — стенд полигона сплавов (GDD §9.1, п.168).</summary>
        public List<string> SeenWeapons = new List<string>();
        /// <summary>Пролог пройден (GDD §2.5): «Играть» ведёт в пролог, пока он не пройден.</summary>
        public bool PrologueDone;
    }

    /// <summary>Настройки (settings.json).</summary>
    public sealed class SettingsState
    {
        public float MusicVolume = 0.8f, SfxVolume = 0.8f;
        public string Language = "ru";                 // ru / en / pl
        /// <summary>Слайдер силы ощущений 0/1/2 (GDD §10.2).</summary>
        public int GameFeel = 2;
        public bool ScreenShake = true;
        public bool DamageNumbers = true;
        /// <summary>Assist aim — опция доступности (GDD §5.5).</summary>
        public bool AssistAim;
    }
}
