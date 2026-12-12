using System;
using System.Collections.Generic;
using FotF.State;

namespace FotF.Logic.Heroes
{
    public enum SkillKind { None, Block, ChainLightning }
    public enum UltimateKind { None, Bastion, StormSphere }

    /// <summary>
    /// Навык, ульта и особый рывок героя (GDD §4.2). В GDD только названия — механика ниже трактовка Claude (◆, ждёт владельца),
    /// все числа — heroes.json (skill / ultimate / dash*, калибровать). Навыки бесплатны (GDD §4.1: мана — только оружие).
    /// </summary>
    public sealed class AbilitySpec
    {
        public SkillKind Skill;
        public float SkillCooldown = 4f;
        // Рыцарь — блок/контрудар: короткое окно блока спереди; заблокированный удар → ответный удар по дуге
        public float BlockSeconds = 0.4f, BlockArcDegrees = 120f;
        public int CounterDamage = 25;
        public float CounterRadius = 1.8f, CounterKnockback = 8f;
        // Маг — цепная молния: первая цель ближе всех к прицелу, дальше перескок к ближайшей
        public int ChainDamage = 12, ChainTargets = 4;
        public float ChainRange = 7f, ChainJump = 3.5f, ChainShockChance = 0.5f;

        public UltimateKind Ultimate;
        // Рыцарь — 10 с бастиона: входящий урон × множитель, броня восстанавливается без задержки
        public float BastionSeconds = 10f, BastionDamageTaken = 0.5f;
        // Маг — грозовая сфера: медленно летит к прицелу и бьёт молниями ближайших
        public float SphereSeconds = 6f, SphereSpeed = 2.5f, SphereRadius = 3f, SphereTickSeconds = 0.5f;
        public int SphereDamage = 8, SphereTargets = 3;
        public float SphereShockChance = 0.3f;

        // рывки: Рыцарь толкает врагов, Маг проходит сквозь врагов и их снаряды
        public float DashPushForce;
        public bool DashPhases;
    }

    public static class HeroAbilities
    {
        public static bool SkillReady(HeroState s) => !s.IsDead && s.SkillCooldownLeft <= 0f;
        public static bool UltimateReady(HeroState s) => !s.IsDead && s.UltimateCooldownLeft <= 0f;

        public static bool TryUseSkill(HeroState s, AbilitySpec a)
        {
            if (a == null || a.Skill == SkillKind.None || !SkillReady(s)) return false;
            s.SkillCooldownLeft = a.SkillCooldown;
            if (a.Skill == SkillKind.Block) s.BlockLeft = a.BlockSeconds;
            return true;
        }

        public static bool TryUseUltimate(HeroState s, AbilitySpec a, float cooldown)
        {
            if (a == null || a.Ultimate == UltimateKind.None || !UltimateReady(s)) return false;
            s.UltimateCooldownLeft = cooldown;
            if (a.Ultimate == UltimateKind.Bastion) s.BastionLeft = a.BastionSeconds;
            return true;
        }

        public static void Tick(HeroState s, float dt)
        {
            if (s.BastionLeft > 0f) s.ArmorRegenDelayLeft = 0f;     // бастион: броня восстанавливается без задержки
            s.SkillCooldownLeft = Math.Max(0f, s.SkillCooldownLeft - dt);
            s.UltimateCooldownLeft = Math.Max(0f, s.UltimateCooldownLeft - dt);
            s.BlockLeft = Math.Max(0f, s.BlockLeft - dt);
            s.BastionLeft = Math.Max(0f, s.BastionLeft - dt);
        }

        /// <summary>Удар из sourceDir (от героя к источнику) приходится в щит: окно блока открыто и источник в дуге перед героем.</summary>
        public static bool Blocks(HeroState s, AbilitySpec a, Vec2 facing, Vec2 toSource)
        {
            if (a == null || s.BlockLeft <= 0f) return false;
            if (toSource.SqrLength < 1e-6f) return true;    // источник внутри героя — щит всё равно перед ним
            float cos = Vec2.Dot(facing.Normalized, toSource.Normalized);
            return cos >= (float)Math.Cos(a.BlockArcDegrees * 0.5f * Math.PI / 180.0);
        }

        /// <summary>Бастион уменьшает входящий урон (до брони и HP).</summary>
        public static int IncomingDamage(HeroState s, AbilitySpec a, int damage)
        {
            if (a == null || s.BastionLeft <= 0f || damage <= 0) return damage;
            return Math.Max(1, (int)Math.Round(damage * a.BastionDamageTaken));
        }

        /// <summary>Во время бастиона броня восстанавливается сразу, без задержки 3 с.</summary>
        public static bool ArmorRegenWithoutDelay(HeroState s) => s.BastionLeft > 0f;

        /// <summary>Цепная молния: индексы целей по порядку. Первая — ближайшая к прицелу в радиусе ChainRange от героя.</summary>
        public static List<int> ChainTargets(Vec2 hero, Vec2 aim, IReadOnlyList<Vec2> enemies, AbilitySpec a)
        {
            var result = new List<int>();
            if (a == null || enemies == null || a.ChainTargets <= 0) return result;
            int first = -1; float best = float.MaxValue;
            for (int i = 0; i < enemies.Count; i++)
            {
                if (Vec2.Distance(hero, enemies[i]) > a.ChainRange) continue;
                float d = Vec2.Distance(aim, enemies[i]);
                if (d < best) { best = d; first = i; }
            }
            return first < 0 ? result : FotF.Logic.Combat.Geometry.Chain(first, enemies, a.ChainTargets, a.ChainJump);   // перескоки — общая цепь (G6)
        }

        /// <summary>Грозовая сфера: до SphereTargets ближайших в радиусе, ближние первыми.</summary>
        public static List<int> SphereTargets(Vec2 center, IReadOnlyList<Vec2> enemies, AbilitySpec a)
        {
            var list = new List<(int i, float d)>();
            if (a == null || enemies == null) return new List<int>();
            for (int i = 0; i < enemies.Count; i++)
            {
                float d = Vec2.Distance(center, enemies[i]);
                if (d <= a.SphereRadius) list.Add((i, d));
            }
            list.Sort((x, y) => x.d.CompareTo(y.d));
            var r = new List<int>();
            for (int k = 0; k < list.Count && k < a.SphereTargets; k++) r.Add(list[k].i);
            return r;
        }
    }
}
