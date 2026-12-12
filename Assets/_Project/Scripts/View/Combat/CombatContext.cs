using FotF.Data;
using FotF.Logic;
using FotF.Logic.Passives;
using FotF.Logic.Status;
using UnityEngine;

namespace FotF.View.Combat
{
    /// <summary>
    /// Общие для боя вещи сцены: правила статусов, модификаторы героя, случайность, game feel и префабы отклика
    /// (цифры урона, взрыв, цепная молния, золото, сферы маны). Один объект на сцену, кладётся в редакторе.
    /// Без него бой работает на значениях по умолчанию (серая коробка).
    /// </summary>
    public sealed class CombatContext : MonoBehaviour
    {
        [SerializeField] GameDatabase database;
        [SerializeField] DamageNumberView damageNumberPrefab;
        [SerializeField] ExplosionFxView explosionPrefab;
        [SerializeField] ChainFxView chainPrefab;
        [Tooltip("Грозовая сфера — ульта Мага (GDD §4.2)")]
        [SerializeField] StormSphereView stormSpherePrefab;
        [SerializeField] Pickups.GoldPickupView goldPrefab;
        [SerializeField] Pickups.ManaOrbView manaOrbPrefab;
        [Tooltip("Префабы врагов по EnemyDefinition: призыв капитана, дети слизня, волны сгенерированных комнат")]
        [SerializeField] Enemies.EnemyController[] enemyPrefabs = System.Array.Empty<Enemies.EnemyController>();
        [SerializeField] int seed = 4242;
        [Tooltip("Слои, которые бьёт герой (враги, босс, щиты-миньоны)")]
        [SerializeField] LayerMask enemyMask;
        [Tooltip("Стены и укрытия: гасят снаряды, закрывают видимость")]
        [SerializeField] LayerMask wallMask;

        public static CombatContext Current { get; private set; }

        public StatusRules Statuses { get; private set; } = StatusRules.Default;
        public HeroModifiers HeroMods { get; set; } = new HeroModifiers();
        public IRandom Rng { get; private set; }
        public GameDatabase Database => database;
        public Bridge.DataBridge Bridge { get; private set; }
        /// <summary>Экономика/правила из constants.json (кэш на сцену; null без базы).</summary>
        public FotF.Logic.Loot.EconomySpec Economy { get; private set; }
        public GameFeelSettings Feel => database ? database.gameFeel : null;
        public LayerMask EnemyMask => enemyMask;
        public LayerMask WallMask => wallMask;

        void Awake()
        {
            Current = this;
            Rng = new SeededRandom(seed);
            if (database)
            {
                Bridge = new Bridge.DataBridge(database);
                Statuses = Bridge.Statuses();
                Economy = Bridge.Economy();
            }
        }

        void OnDestroy() { if (Current == this) Current = null; }

        public Enemies.EnemyController EnemyPrefab(string enemyId)
        {
            foreach (var p in enemyPrefabs) if (p && p.Definition && p.Definition.id == enemyId) return p;
            return null;
        }

        public static StatusRules StatusRulesOrDefault => Current ? Current.Statuses : StatusRules.Default;
        public static HeroModifiers ModsOrDefault => Current ? Current.HeroMods : null;
        public static IRandom RngOrNew => Current ? Current.Rng : new SeededRandom(1);

        public void ShowDamage(Vector3 at, int amount, bool crit)
        {
            if (damageNumberPrefab && amount > 0)
                Instantiate(damageNumberPrefab, at + (Vector3)(Random.insideUnitCircle * 0.2f), Quaternion.identity).Show(amount, crit);
        }

        public StormSphereView StormSpherePrefab => stormSpherePrefab;

        public void Explosion(Vector2 at, float radius) { if (explosionPrefab) Instantiate(explosionPrefab, at, Quaternion.identity).Play(radius); GameFeel.Shake(1.5f); }
        public void Chain(Vector2[] points) { if (chainPrefab && points.Length > 1) Instantiate(chainPrefab, points[0], Quaternion.identity).Play(points); }

        public void DropGold(Vector2 at, int amount)
        {
            if (!goldPrefab || amount <= 0) return;
            Instantiate(goldPrefab, at + Random.insideUnitCircle * 0.3f, Quaternion.identity).Init(amount);
        }

        public void DropManaOrbs(Vector2 at, int count)
        {
            if (!manaOrbPrefab) return;
            for (int i = 0; i < count; i++) Instantiate(manaOrbPrefab, at + Random.insideUnitCircle * 0.5f, Quaternion.identity);
        }
    }
}
