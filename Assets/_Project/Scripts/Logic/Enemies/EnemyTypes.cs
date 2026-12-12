using System.Collections.Generic;
using FotF.Data;

namespace FotF.Logic.Enemies
{
    /// <summary>enemies.json (GDD §7.4–7.6). Значения special.values — в Values.</summary>
    public sealed class EnemySpec
    {
        public string Id;
        public EnemyTier Tier = EnemyTier.Normal;
        public int MaxHp = 40, AttackDamage = 12;
        public float WindupSeconds = 0.5f, MoveSpeed = 2.2f, AttackRange = 1.1f, StrikeRadius = 1.3f, StrikeArcDegrees = 110f;
        public float RecoverSeconds = 0.6f, AggroRange = 12f;
        public int GoldMin = 1, GoldMax = 3;
        /// <summary>special.type: KeepDistance, FrontShield, Pack, Dive, Split, HealBeam, Mimic, StatueUntilLast, Captain; пусто — мечник.</summary>
        public string Behavior;
        public Dictionary<string, float> Values = new Dictionary<string, float>();
        /// <summary>Деление слизня: (количество, HP) на стадию.</summary>
        public List<(int count, int maxHp)> SplitStages = new List<(int, int)>();
        /// <summary>Капитан: кого зовёт.</summary>
        public string SummonId;
        /// <summary>Химера: [основной родитель, второй] (GDD §7.5).</summary>
        public string[] Parents;

        public float Get(string key, float fallback) => Values != null && Values.TryGetValue(key, out var v) ? v : fallback;
        public bool IsChimera => Parents != null && Parents.Length == 2;
    }

    /// <summary>Что враг видит в этом кадре (собирает View).</summary>
    public struct EnemySense
    {
        public Vec2 Self, Target;
        /// <summary>Есть прямая видимость до героя (без стен/укрытий).</summary>
        public bool TargetVisible;
        /// <summary>Живых врагов в комнате, кроме этого.</summary>
        public int OthersAlive;
        /// <summary>Союзники рядом (для луча культиста): позиция, доля HP, есть ли уже щит.</summary>
        public IReadOnlyList<AllyInfo> Allies;
        public float Distance => Vec2.Distance(Self, Target);
        public Vec2 ToTarget => Target - Self;
    }

    public struct AllyInfo
    {
        public Vec2 Position;
        public float HpFraction;
        public bool HasShield;
        public AllyInfo(Vec2 p, float hpFraction, bool hasShield) { Position = p; HpFraction = hpFraction; HasShield = hasShield; }
    }

    /// <summary>Разовое действие врага в этом кадре — View проигрывает анимацию и применяет урон.</summary>
    public enum EnemyAction { None, MeleeStrike, Shoot, Dive, Beam, Summon, Reveal, Awaken, Lunge, Land }

    /// <summary>Описание удара/выстрела для View.</summary>
    public struct EnemyAttack
    {
        public AttackShape Shape;
        public int Damage;
        public float AngleDeg, Radius, ArcDeg, Length;
        public int Count;
        public float SpreadDeg, ProjectileSpeed;
        public float PoisonChance;
        /// <summary>Химера лучник+культист: попадание лечит и даёт щит союзным врагам рядом с целью.</summary>
        public bool HealAlliesOnHit;
        public float HealAmount; public int ShieldAmount; public float HealRadius;
    }

    /// <summary>Красная зона на полу (GDD п.86): что и где сейчас готовится.</summary>
    public struct Telegraph
    {
        public bool Active;
        public AttackShape Shape;
        public float AngleDeg, Radius, ArcDeg, Length;
        /// <summary>0..1 — сколько замаха прошло (для заполнения зоны).</summary>
        public float Progress;
    }

    public struct EnemyOutput
    {
        /// <summary>Желаемая скорость (юниты/с), уже с учётом замедления статусами.</summary>
        public Vec2 Velocity;
        public float FacingDeg;
        public EnemyAction Action;
        public EnemyAttack Attack;
        public Telegraph Telegraph;
        /// <summary>Летит: игнорирует укрытия (мышь, пикирование, прыжок химеры).</summary>
        public bool Flying;
        /// <summary>Тело наносит урон при касании в этом кадре (пикирование, выпад) — Attack.Damage.</summary>
        public bool DamagingContact;
        /// <summary>Луч культиста: индекс в Sense.Allies, −1 — нет.</summary>
        public int BeamTarget;
        public float BeamHeal; public int BeamShield;
        /// <summary>Капитан: кого и сколько позвать.</summary>
        public string SummonId; public int SummonCount;
        /// <summary>Урон от статусов за кадр (уже снят с HP).</summary>
        public int StatusDamage;
        public bool DiedFromStatus;

        public static EnemyOutput Idle(float facing) => new EnemyOutput { FacingDeg = facing, BeamTarget = -1 };
    }
}
