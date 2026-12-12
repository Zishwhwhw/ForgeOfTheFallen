using FotF.Data;
using FotF.Logic.Combat;
using UnityEngine;

namespace FotF.View.Combat
{
    public enum Team { Player, Enemy, Neutral }   // Neutral — разрушаемое окружение: бьют все

    /// <summary>Попадание, которое View передаёт цели. Число урона уже посчитано в Logic.</summary>
    public readonly struct HitInfo
    {
        public readonly int Amount;
        public readonly bool IsCrit;
        public readonly Vector2 Direction;
        public readonly float StunSeconds;
        public readonly Team Source;
        /// <summary>Полное описание удара героя (статусы, отбрасывание, взрыв…). У старых вызовов — только урон.</summary>
        public readonly HitPayload Payload;
        public readonly bool IsProjectile, IsArea;
        /// <summary>Откуда пришёл удар (для щита спереди и отбрасывания).</summary>
        public readonly Vector2 SourcePosition;
        /// <summary>Удар врага по герою: стихия и шанс статуса (яд крысы 20%).</summary>
        public readonly Element Element;
        public readonly float StatusChance;

        public HitInfo(int amount, bool isCrit, Vector2 direction, float stunSeconds, Team source)
            : this(new HitPayload { Damage = amount, Crit = isCrit, StunSeconds = stunSeconds }, direction, source, false, false, Vector2.zero) { }

        public HitInfo(in HitPayload payload, Vector2 direction, Team source, bool isProjectile, bool isArea, Vector2 sourcePosition,
                       Element element = Element.Physical, float statusChance = 0f)
        {
            Payload = payload; Amount = payload.Damage; IsCrit = payload.Crit; StunSeconds = payload.StunSeconds;
            Direction = direction; Source = source; IsProjectile = isProjectile; IsArea = isArea; SourcePosition = sourcePosition;
            Element = element; StatusChance = statusChance;
        }

        /// <summary>Удар врага по герою.</summary>
        public static HitInfo FromEnemy(int damage, Vector2 direction, Vector2 sourcePosition, bool projectile, Element element = Element.Physical, float statusChance = 0f) =>
            new HitInfo(new HitPayload { Damage = damage }, direction, Team.Enemy, projectile, false, sourcePosition, element, statusChance);
    }

    public interface IDamageable
    {
        Team Team { get; }
        void TakeHit(in HitInfo hit);
    }
}
