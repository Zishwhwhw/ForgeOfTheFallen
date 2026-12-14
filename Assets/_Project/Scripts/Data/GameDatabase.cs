using System;
using System.Collections.Generic;
using UnityEngine;

namespace FotF.Data
{
    /// <summary>
    /// Все описания игры по id — один ассет, который кладётся в сцены (Run, Refuge, Boss). Заполняется импортёром баланса
    /// («FotF/Данные/Импорт баланса»): каждый SO из Data/ попадает в свой список.
    /// </summary>
    [CreateAssetMenu(menuName = "FotF/Data/Game Database", fileName = "game_database")]
    public sealed class GameDatabase : ScriptableObject
    {
        public WeaponDefinition[] weapons = Array.Empty<WeaponDefinition>();
        public HeroDefinition[] heroes = Array.Empty<HeroDefinition>();
        public EnemyDefinition[] enemies = Array.Empty<EnemyDefinition>();
        public BossDefinition[] bosses = Array.Empty<BossDefinition>();
        public PassiveDefinition[] passives = Array.Empty<PassiveDefinition>();
        public StatusDefinition[] statuses = Array.Empty<StatusDefinition>();
        public CurseDefinition[] curses = Array.Empty<CurseDefinition>();
        public ConsumableDefinition[] items = Array.Empty<ConsumableDefinition>();
        public FloorDefinition[] floors = Array.Empty<FloorDefinition>();
        public BalanceConstants constants;
        public FusionRulesDefinition fusion;
        public GameFeelSettings gameFeel;
        [Tooltip("Боевые эффекты: взрыв, искры, вспышки, снаряды стихий (PixelLab /vfx)")]
        public FxLibrary fx;
        /// <summary>Таблицы текстов RU/EN/PL (Assets/_Project/Localization/*.json), кладёт импортёр.</summary>
        public TextAsset[] localization = Array.Empty<TextAsset>();

        public WeaponDefinition Weapon(string id) => Find(weapons, id, w => w.id);
        public HeroDefinition Hero(string id) => Find(heroes, id, h => h.id);
        public EnemyDefinition Enemy(string id) => Find(enemies, id, e => e.id);
        public BossDefinition Boss(string id) => Find(bosses, id, b => b.id);
        public PassiveDefinition Passive(string id) => Find(passives, id, p => p.id);
        public CurseDefinition Curse(string id) => Find(curses, id, c => c.id);
        public ConsumableDefinition Item(string id) => Find(items, id, i => i.id);

        public bool IsKnownId(string id) =>
            Weapon(id) != null || Hero(id) != null || Enemy(id) != null || Boss(id) != null || Passive(id) != null || Curse(id) != null || Item(id) != null;

        static T Find<T>(T[] list, string id, Func<T, string> getId) where T : UnityEngine.Object
        {
            if (string.IsNullOrEmpty(id) || list == null) return null;
            foreach (var x in list) if (x != null && getId(x) == id) return x;
            return null;
        }
    }
}
