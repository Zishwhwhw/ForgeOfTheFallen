using System;
using System.Collections.Generic;
using FotF.Data;
using FotF.Logic.Passives;
using FotF.State;

namespace FotF.Logic.Combat
{
    /// <summary>Ввод спускового крючка за кадр.</summary>
    public readonly struct TriggerInput
    {
        public readonly bool Held, Pressed, Released;
        /// <summary>Угол прицела, градусы (0 — вправо).</summary>
        public readonly float AimDeg;
        public TriggerInput(bool held, bool pressed, bool released, float aimDeg) { Held = held; Pressed = pressed; Released = released; AimDeg = aimDeg; }
    }

    /// <summary>Что получает цель при попадании.</summary>
    public struct HitPayload
    {
        public int Damage;
        public bool Crit;
        public Element[] Elements;
        public float StatusChance;
        public float StunSeconds;
        /// <summary>Сила отбрасывания (юниты/с импульса), 0 — нет.</summary>
        public float Knockback;
        /// <summary>Отбрасывание только ближе этой дистанции (Обрез); 0 — всегда.</summary>
        public float KnockbackMaxDistance;
        public bool HitStop;
        /// <summary>Взрыв по площади в точке попадания (Посох углей), 0 — нет.</summary>
        public float ExplosionRadius;
        /// <summary>Цепная молния: сколько целей всего (включая первую), 0 — нет.</summary>
        public int ChainTargets;
        public float ChainRange;
    }

    public struct ProjectileShot
    {
        public float AngleDeg, Speed, Lifetime;
        public int Pierce, Bounces;
        /// <summary>Самонаводка: градусов поворота в секунду, 0 — нет.</summary>
        public float HomingTurnRate;
        /// <summary>Задержка вылета от начала атаки (очередь арбалета), с.</summary>
        public float Delay;
        public HitPayload Hit;
    }

    public struct MeleeSwing
    {
        public float AngleDeg, Radius, ArcDeg;
        public bool CutsProjectiles, ReflectsProjectiles;
        /// <summary>Ударная волна (Кулак Голема) — радиус, 0 — нет.</summary>
        public float ShockwaveRadius;
        public HitPayload Hit;
    }

    /// <summary>Атака этого кадра: либо взмах, либо снаряды (у очереди — по одному за кадр).</summary>
    public sealed class AttackPlan
    {
        public bool IsMelee;
        public MeleeSwing Swing;
        public readonly List<ProjectileShot> Shots = new List<ProjectileShot>();
        public bool ManaSpent;
        /// <summary>Натяжение лука 0..1 (для View: звук/вспышка полного натяжения).</summary>
        public float Charge;
    }

    /// <summary>Числа по умолчанию для механик с null в weapons.json (калибровать на плейтесте).</summary>
    public static class SpecialDefaults
    {
        public const float HeatPerShot = 0.05f, CoolPerSecond = 0.6f;
        public const float ChargeSeconds = 1.0f;
        public const float BurstInterval = 0.08f;
        public const float ExplosionRadius = 1.5f;
        public const float HomingTurnRate = 360f;
        public const float ChainRange = 4f;
        public const float Knockback = 6f;
        public const float CloseRange = 2.5f;
        public const float ShockwaveRadius = 3f;
        public const float FanSpread = 30f;
        public const float ProjectileSpeed = 12f, ProjectileLifetime = 1.2f;
    }

    /// <summary>
    /// Спусковой крючок оружия героя (GDD §5, §7.1): перезарядка, мана (§5.3), перегрев, натяжение, очередь,
    /// веер дробин, крит, пассивки (§7.2) и проклятия (§7.8). Возвращает план атаки — View создаёт снаряды/взмах.
    /// </summary>
    public static class WeaponDriver
    {
        public static AttackPlan Tick(HeroState hero, WeaponSlotState slot, HeroModifiers mods, in TriggerInput input, float dt, IRandom rng)
        {
            if (slot == null || slot.IsEmpty || slot.Instance == null) return null;
            var w = slot.Instance;
            WeaponAttack.Tick(slot, dt);

            var overheat = w.FindSpecial(SpecialType.Overheat);
            if (overheat != null) Cool(slot, overheat, dt, input.Held);

            // продолжение очереди: выстрелы без новой маны
            var burst = w.FindSpecial(SpecialType.Burst);
            if (slot.BurstLeft > 0)
            {
                slot.BurstTimer -= dt;
                if (slot.BurstTimer > 0f) return null;
                slot.BurstLeft--;
                slot.BurstTimer += burst?.Get("interval", SpecialDefaults.BurstInterval) ?? SpecialDefaults.BurstInterval;
                var cont = new AttackPlan();
                AddProjectiles(cont, hero, w, mods, input.AimDeg, rng, 1f);
                return cont;
            }

            if (hero.IsDead) { slot.Charging = false; slot.ChargeTime = 0f; return null; }

            var charge = w.FindSpecial(SpecialType.Charge);
            if (charge != null) return TickCharge(hero, slot, w, charge, mods, input, dt, rng);

            if (!input.Held && !input.Pressed) return null;
            if (slot.CooldownLeft > 0f) return null;
            if (overheat != null && slot.Overheated) return null;
            bool manaSpent = false;
            if (overheat == null && !PayMana(hero, w.ManaCost, mods, rng, ref manaSpent)) return null;

            var plan = new AttackPlan { ManaSpent = manaSpent };
            StartCooldown(slot, w, mods);
            if (overheat != null) Heat(slot, overheat);

            if (w.AttackType == AttackType.Melee) plan.IsMelee = true;
            if (plan.IsMelee) plan.Swing = BuildSwing(hero, w, mods, input.AimDeg, rng);
            else
            {
                AddProjectiles(plan, hero, w, mods, input.AimDeg, rng, 1f);
                if (burst != null)
                {
                    int shots = Math.Max(1, (int)burst.Get("shots", 3));
                    slot.BurstLeft = shots - 1;
                    slot.BurstTimer = burst.Get("interval", SpecialDefaults.BurstInterval);
                }
            }
            ConsumePrimes(hero);
            return plan;
        }

        // ── натяжение (Охотничий лук): держим → копим, отпустили → выстрел; на полном — пробитие ──
        static AttackPlan TickCharge(HeroState hero, WeaponSlotState slot, WeaponInstance w, WeaponSpecial charge, HeroModifiers mods, in TriggerInput input, float dt, IRandom rng)
        {
            float full = Math.Max(0.05f, charge.Get("chargeSeconds", SpecialDefaults.ChargeSeconds));
            if (input.Held && !slot.Charging && slot.CooldownLeft <= 0f) { slot.Charging = true; slot.ChargeTime = 0f; }
            if (slot.Charging && input.Held) { slot.ChargeTime = Math.Min(full, slot.ChargeTime + dt); return null; }
            if (!slot.Charging) return null;

            // отпустили (Held уже false)
            slot.Charging = false;
            float t = Math.Min(1f, slot.ChargeTime / full);
            slot.ChargeTime = 0f;
            bool manaSpent = false;
            if (!PayMana(hero, w.ManaCost, mods, rng, ref manaSpent)) return null;
            StartCooldown(slot, w, mods);

            float min = charge.Get("minDamage", w.Damage), max = charge.Get("maxDamage", w.Damage);
            var plan = new AttackPlan { ManaSpent = manaSpent, Charge = t };
            float scale = w.Damage > 0 ? (min + (max - min) * t) / w.Damage : 1f;
            AddProjectiles(plan, hero, w, mods, input.AimDeg, rng, scale);
            if (t >= 0.999f && charge.Flag("pierceAtFull"))
                for (int i = 0; i < plan.Shots.Count; i++) { var s = plan.Shots[i]; s.Pierce = Math.Max(s.Pierce, 99); plan.Shots[i] = s; }
            ConsumePrimes(hero);
            return plan;
        }

        // ── перегрев (Тарахтелка): вместо маны ──
        static void Heat(WeaponSlotState slot, WeaponSpecial sp)
        {
            slot.Heat += sp.Get("heatPerShot", SpecialDefaults.HeatPerShot);
            if (slot.Heat >= 1f) { slot.Heat = 1f; slot.Overheated = true; }
        }

        static void Cool(WeaponSlotState slot, WeaponSpecial sp, float dt, bool firing)
        {
            if (firing && !slot.Overheated) return;           // пока стреляем — не остываем
            slot.Heat = Math.Max(0f, slot.Heat - sp.Get("coolPerSecond", SpecialDefaults.CoolPerSecond) * dt);
            if (slot.Heat <= 0f) slot.Overheated = false;    // перегретое ждёт полного остывания
        }

        static bool PayMana(HeroState hero, int cost, HeroModifiers mods, IRandom rng, ref bool spent)
        {
            if (cost <= 0) return true;
            if (hero.Mana < cost) return false;
            if (mods != null && rng.Chance(mods.FreeManaChance)) return true;   // «Бережливость»
            hero.Mana -= cost; spent = true;
            return true;
        }

        static void StartCooldown(WeaponSlotState slot, WeaponInstance w, HeroModifiers mods)
        {
            float aps = w.AttacksPerSecond * (mods?.FireRateMultiplier ?? 1f);
            slot.CooldownLeft = aps > 0f ? 1f / aps : 0f;
        }

        static void ConsumePrimes(HeroState hero) { hero.CritPrimed = false; hero.SwapPrimed = false; }

        static HitPayload BaseHit(HeroState hero, WeaponInstance w, HeroModifiers mods, IRandom rng, float damageScale)
        {
            float mult = damageScale * (mods != null ? HeroSetup.OutgoingDamageMultiplier(hero, mods) : 1f);
            if (hero.SwapPrimed && mods != null) mult *= mods.FirstShotAfterSwapMultiplier;
            float crit = Math.Min(1f, w.CritChance + (mods?.CritBonus ?? 0f));
            bool isCrit = (hero.CritPrimed && mods != null && mods.CritAfterDash) || rng.Chance(crit);
            float dmg = w.Damage * mult * (isCrit ? WeaponAttack.CritMultiplier : 1f);

            var hit = new HitPayload
            {
                Damage = Math.Max(1, (int)Math.Round(dmg)),
                Crit = isCrit,
                Elements = w.Elements.ToArray(),
                StatusChance = w.StatusChance,
                StunSeconds = w.StunSeconds,
            };
            var kb = w.FindSpecial(SpecialType.Knockback);
            if (kb != null)
            {
                hit.Knockback = kb.Get("force", SpecialDefaults.Knockback);
                if (kb.Flag("closeRangeOnly")) hit.KnockbackMaxDistance = kb.Get("range", SpecialDefaults.CloseRange);
                hit.HitStop = kb.Flag("hitStop");
            }
            if (isCrit && w.AttackType == AttackType.Melee) hit.HitStop = true;   // GDD §10.2: hit-stop на критах в ближнем
            var ex = w.FindSpecial(SpecialType.Explosion);
            if (ex != null) hit.ExplosionRadius = ex.Get("radius", SpecialDefaults.ExplosionRadius);
            var ch = w.FindSpecial(SpecialType.ChainLightning);
            if (ch != null) { hit.ChainTargets = Math.Max(1, (int)ch.Get("targets", 3)); hit.ChainRange = ch.Get("range", SpecialDefaults.ChainRange); }
            return hit;
        }

        static MeleeSwing BuildSwing(HeroState hero, WeaponInstance w, HeroModifiers mods, float aimDeg, IRandom rng)
        {
            var swing = new MeleeSwing
            {
                AngleDeg = aimDeg,
                Radius = w.MeleeRadius > 0f ? w.MeleeRadius : 1.3f,
                ArcDeg = w.MeleeArcDegrees > 0f ? w.MeleeArcDegrees : 120f,
                CutsProjectiles = w.CutsProjectiles,
                ReflectsProjectiles = mods != null && mods.MeleeReflectsProjectiles,
                Hit = BaseHit(hero, w, mods, rng, 1f),
            };
            var sw = w.FindSpecial(SpecialType.Shockwave);
            if (sw != null)
            {
                int cost = (int)sw.Get("manaCost", 3);
                if (hero.Mana >= cost) { hero.Mana -= cost; swing.ShockwaveRadius = sw.Get("radius", SpecialDefaults.ShockwaveRadius); }
            }
            return swing;
        }

        static void AddProjectiles(AttackPlan plan, HeroState hero, WeaponInstance w, HeroModifiers mods, float aimDeg, IRandom rng, float damageScale)
        {
            int count = Math.Max(1, w.ProjectilesPerShot);
            float spread = w.SpreadDegrees > 0f ? w.SpreadDegrees : (count > 1 ? SpecialDefaults.FanSpread : 0f);
            var homing = w.FindSpecial(SpecialType.Homing);
            for (int i = 0; i < count; i++)
            {
                float angle;
                if (count > 1) angle = aimDeg - spread * 0.5f + spread * i / (count - 1);   // веер — ровно
                else angle = aimDeg + (spread > 0f ? rng.Range(-spread * 0.5f, spread * 0.5f) : 0f);
                plan.Shots.Add(new ProjectileShot
                {
                    AngleDeg = angle,
                    Speed = w.ProjectileSpeed > 0f ? w.ProjectileSpeed : SpecialDefaults.ProjectileSpeed,
                    Lifetime = w.ProjectileLifetime > 0f ? w.ProjectileLifetime : SpecialDefaults.ProjectileLifetime,
                    Pierce = ProjectileMods.Pierce(w, mods),
                    Bounces = ProjectileMods.Bounces(w, mods),
                    HomingTurnRate = homing != null ? homing.Get("turnRate", SpecialDefaults.HomingTurnRate) : 0f,
                    Hit = BaseHit(hero, w, mods, rng, damageScale),
                });
            }
        }

        /// <summary>Сменить оружие; «Двойная кобура» заряжает двойной первый выстрел.</summary>
        public static bool Swap(HeroState hero, HeroModifiers mods)
        {
            int before = hero.ActiveSlot;
            WeaponAttack.Swap(hero);
            if (hero.ActiveSlot == before) return false;
            hero.Weapons[before].Charging = false; hero.Weapons[before].ChargeTime = 0f; hero.Weapons[before].BurstLeft = 0;
            if (mods != null && mods.FirstShotAfterSwapMultiplier > 1f) hero.SwapPrimed = true;
            return true;
        }

        /// <summary>Сообщить о рывке: «Тень рывка» заряжает гарантированный крит.</summary>
        public static void OnDash(HeroState hero, HeroModifiers mods)
        {
            if (mods != null && mods.CritAfterDash) hero.CritPrimed = true;
        }
    }

    /// <summary>Моды снарядов от пассивок (GDD §5.4, §7.2).</summary>
    public static class ProjectileMods
    {
        public static int Bounces(WeaponInstance w, HeroModifiers m)
        {
            if (m == null) return 0;
            switch (w.Family)
            {
                case WeaponFamily.Pistol:
                case WeaponFamily.Rifle:
                case WeaponFamily.Shotgun: return m.BulletBounces;   // «Шальная пуля»: пули и гвозди
                case WeaponFamily.Staff: return m.StaffBounces;      // «Отскок»
                default: return 0;
            }
        }

        public static int Pierce(WeaponInstance w, HeroModifiers m)
        {
            int p = 0;
            var burst = w.FindSpecial(SpecialType.Burst);
            if (burst != null && burst.Values.ContainsKey("pierce") && burst.Flag("pierce")) p = 1;
            if (m != null && (w.Family == WeaponFamily.Bow || w.Family == WeaponFamily.Crossbow)) p += m.ArrowPierce;   // «Сквозной наконечник»
            return p;
        }
    }
}
