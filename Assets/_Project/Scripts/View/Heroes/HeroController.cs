using System;
using FotF.Data;
using FotF.Logic;
using FotF.Logic.Combat;
using FotF.Logic.Curses;
using FotF.State;
using FotF.View.Animation;
using FotF.View.Combat;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FotF.View.Heroes
{
    /// <summary>
    /// Герой на сцене. Input → команды в Logic (A5); View только исполняет движение и показывает состояние (A4).
    /// Все числа берутся из HeroDefinition / WeaponDefinition (A2).
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class HeroController : MonoBehaviour, IDamageable
    {
        [Header("Данные")]
        [SerializeField] HeroDefinition hero;
        [Tooltip("Второе оружие для серой коробки (в забеге приходит из сундука)")]
        [SerializeField] WeaponDefinition secondWeapon;

        [Header("Ввод")]
        [SerializeField] InputActionAsset controls;

        [Header("Вид")]
        [SerializeField] DirectionalSpriteAnimator body;
        [SerializeField] WeaponView weapon;
        [SerializeField] Camera worldCamera;
        [SerializeField] SpriteFlash flash;
        [Tooltip("Статусы, которые герой может получить от врагов (GDD §7.3)")]
        [SerializeField] FotF.Data.StatusCatalog statuses;
        [Tooltip("Радиус взаимодействия клавишей E, юниты")]
        [SerializeField] float interactRadius = 1.4f;
        [SerializeField] int seed = 12345;

        public HeroState State { get; } = new HeroState();
        public event Action<HitInfo, DamageResult> Damaged;
        public event Action Died;
        public Team Team => Team.Player;

        Rigidbody2D _rb;
        InputAction _move, _aim, _fire, _dash, _swap, _interact, _bomb;
        readonly System.Collections.Generic.List<Collider2D> _near = new System.Collections.Generic.List<Collider2D>();

        /// <summary>Ближайший объект для E (для подсказки в HUD).</summary>
        public World.IInteractable Focus { get; private set; }
        VitalsConfig _vitals;
        DashConfig _dashCfg;
        IRandom _rng;
        Vector2 _moveInput, _aimDir = Vector2.down, _dashDir;

        public Vector2 AimDirection => _aimDir;
        public Vector2 AimWorldPoint { get; private set; }

        void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _rng = new SeededRandom(seed);
            _vitals = new VitalsConfig(hero.maxHp, hero.maxArmor, hero.maxMana, hero.armorRegenDelay, hero.armorRegenPerSecond);
            _dashCfg = new DashConfig(hero.dashCharges, hero.dashCooldown, hero.dashDuration, hero.dashInvulnerability);
            Vitals.Init(State, _vitals);
            Dash.Init(State, _dashCfg);
            SetSlot(0, WeaponFactory.Create(hero.startWeapon));
            SetSlot(1, WeaponFactory.Create(secondWeapon));
            if (worldCamera == null) worldCamera = Camera.main;

            var map = controls.FindActionMap("Player", true);
            _move = map.FindAction("Move", true); _aim = map.FindAction("Aim", true);
            _fire = map.FindAction("Fire", true); _dash = map.FindAction("Dash", true); _swap = map.FindAction("Swap", true);
            _interact = map.FindAction("Interact", true);
            _bomb = map.FindAction("Bomb", false);
        }

        void OnEnable() { controls.FindActionMap("Player").Enable(); FotF.View.Enemies.EnemyController.AnyDied += OnEnemyDied; }
        void OnDisable() { controls.FindActionMap("Player").Disable(); FotF.View.Enemies.EnemyController.AnyDied -= OnEnemyDied; }

        /// <summary>Убийство: счёт для итогов; Сделка крови — мана.</summary>
        void OnEnemyDied(FotF.View.Enemies.EnemyController e)
        {
            if (State.IsDead) return;
            State.Kills++;
            int mana = CurseRules.ManaPerKill(State);
            if (mana > 0) Vitals.AddMana(State, mana);
        }

        /// <summary>Положить экземпляр в слот (null — очистить).</summary>
        public void SetSlot(int slot, WeaponInstance w)
        {
            State.Weapons[slot].Instance = w;
            State.Weapons[slot].WeaponId = w?.DefinitionId;
            State.Weapons[slot].CooldownLeft = 0f;
            if (slot == State.ActiveSlot) weapon.Show(w);
        }

        /// <summary>Подобрать с пола (GDD §5.1): в пустой слот, иначе текущее оружие возвращается вызывающему (упадёт на пол).</summary>
        public WeaponInstance PickUp(WeaponInstance w)
        {
            int empty = State.Weapons[0].IsEmpty ? 0 : State.Weapons[1].IsEmpty ? 1 : -1;
            if (empty >= 0) { SetSlot(empty, w); State.ActiveSlot = empty; weapon.Show(w); return null; }
            var dropped = State.ActiveWeapon.Instance;
            SetSlot(State.ActiveSlot, w);
            return dropped;
        }

        /// <summary>Отдать оружие из рук (на плиту кузницы). Слот пустеет; активным становится другой, если он не пуст.</summary>
        public WeaponInstance TakeActiveWeapon()
        {
            var w = State.ActiveWeapon.Instance;
            if (w == null) return null;
            SetSlot(State.ActiveSlot, null);
            if (!State.Weapons[1 - State.ActiveSlot].IsEmpty) { State.ActiveSlot = 1 - State.ActiveSlot; weapon.Show(State.ActiveWeapon.Instance); }
            return w;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            Vitals.Tick(State, _vitals, dt);
            Dash.Tick(State, _dashCfg, dt);
            foreach (var s in State.Weapons) WeaponAttack.Tick(s, dt);
            if (!State.IsDead) TickStatuses(dt);
            if (State.IsDead)
            {
                // GDD §3.1: быстрый перезапуск; в срезе — панель итогов и «В убежище», здесь — рестарт сцены
                if (_interact.WasPressedThisFrame())
                    UnityEngine.SceneManagement.SceneManager.LoadScene(gameObject.scene.buildIndex >= 0 ? gameObject.scene.buildIndex : 0);
                return;
            }

            if (_bomb != null && _bomb.WasPressedThisFrame()) DropBomb();
            Focus = FindInteractable();
            if (Focus != null && _interact.WasPressedThisFrame()) Focus.Interact(this);

            _moveInput = Vector2.ClampMagnitude(_move.ReadValue<Vector2>(), 1f);
            Vector2 screen = _aim.ReadValue<Vector2>();
            AimWorldPoint = worldCamera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -worldCamera.transform.position.z));
            Vector2 toAim = AimWorldPoint - (Vector2)transform.position;
            if (toAim.sqrMagnitude > 0.01f) _aimDir = toAim.normalized;
            body.SetFacing(_aimDir);
            weapon.SetHand(HandLocal(), body.CurrentFacing == DirectionalSpriteAnimator.Facing.Up);
            weapon.SetBob(body.CurrentBobPixels);
            weapon.Aim(_aimDir);

            if (_swap.WasPressedThisFrame())
            {
                WeaponAttack.Swap(State);
                ChargeSeconds = 0f;
                if (FotF.Logic.Passives.PassiveRules.Has(State, FotF.Logic.Passives.PassiveRules.DoubleHolster)) State.SwapShotReady = true;   // Двойная кобура
                weapon.Show(State.ActiveWeapon.Instance);
            }
            if (_dash.WasPressedThisFrame() && Dash.TryStart(State, _dashCfg))
            {
                _dashDir = _moveInput.sqrMagnitude > 0.01f ? _moveInput.normalized : _aimDir;
                if (FotF.Logic.Passives.PassiveRules.Has(State, FotF.Logic.Passives.PassiveRules.CritAfterDash)) State.CritReady = true;          // Тень рывка
            }

            foreach (var slot in State.Weapons) WeaponSpecials.Tick(slot.Instance, dt);
            var w = State.ActiveWeapon.Instance;
            var charge = w?.Special(WeaponSpecials.Charge);
            if (charge != null)
            {
                // Натяжение (лук, GDD §7.1): держим — копится, отпустили — выстрел силой натяжения
                if (_fire.IsPressed() && !State.IsDashing) ChargeSeconds += dt;
                else if (ChargeSeconds > 0f)
                {
                    if (WeaponAttack.TryAttack(State, State.ActiveWeapon, Stats(w)) == WeaponAttack.Result.Fired)
                        weapon.Attack(_aimDir, Team, _rng, ChargeSeconds, ConsumeBuff(w));
                    ChargeSeconds = 0f;
                }
            }
            else if (w != null && _fire.IsPressed() && !State.IsDashing && WeaponSpecials.CanFire(w))
            {
                if (WeaponAttack.TryAttack(State, State.ActiveWeapon, Stats(w)) == WeaponAttack.Result.Fired)
                {
                    weapon.Attack(_aimDir, Team, _rng, -1f, ConsumeBuff(w));
                    WeaponSpecials.OnFired(w);
                }
            }

            body.Play(State.IsDashing ? "dash" : _moveInput.sqrMagnitude > 0.01f ? "run" : "idle");
        }

        void FixedUpdate()
        {
            if (State.IsDead) { _rb.linearVelocity = Vector2.zero; return; }
            _rb.linearVelocity = State.IsDashing
                ? _dashDir * (hero.dashDistance / Mathf.Max(0.01f, hero.dashDuration))
                : _moveInput * hero.moveSpeed * CurseRules.SpeedMultiplier(State) * (1f - _statusSlow);
        }

        /// <summary>Статы атаки; Бережливость — шанс выстрела без маны.</summary>
        WeaponStats Stats(WeaponInstance w) =>
            new WeaponStats(w.Damage, w.AttacksPerSecond * CurseRules.SpeedMultiplier(State),
                w.ManaCost > 0 && FotF.Logic.Passives.PassiveRules.FreeShot(State, _rng) ? 0 : w.ManaCost,
                Mathf.Clamp01(w.CritChance + CurseRules.CritBonus(State)));

        /// <summary>Баффы пассивок на эту атаку; одноразовые (крит после рывка, двойной выстрел после смены) расходуются.</summary>
        AttackBuff ConsumeBuff(WeaponInstance w)
        {
            var b = new AttackBuff
            {
                DamageMultiplier = FotF.Logic.Passives.PassiveRules.DamageMultiplier(State) * (State.SwapShotReady ? FotF.Logic.Passives.PassiveRules.FirstShotAfterSwap(State) : 1f),
                ForceCrit = State.CritReady,
                ExtraPierce = FotF.Logic.Passives.PassiveRules.ExtraPierce(State, w.Family),
                Bounces = FotF.Logic.Passives.PassiveRules.Bounces(State, w.Family),
                ReflectProjectiles = FotF.Logic.Passives.PassiveRules.Has(State, FotF.Logic.Passives.PassiveRules.MeleeReflects),
            };
            State.CritReady = false; State.SwapShotReady = false;
            return b;
        }

        /// <summary>Взять пассивку (выбор после этажа): пересчитать HP/броню и заряды рывка.</summary>
        public void AddPassive(PassiveInstance p)
        {
            if (p == null || FotF.Logic.Passives.PassiveRules.Has(State, p.Effect)) return;
            State.Passives.Add(p);
            float hpFrac = State.MaxHp > 0 ? (float)State.Hp / State.MaxHp : 1f;
            RecomputeVitals();
            State.Hp = Mathf.Clamp(Mathf.RoundToInt(State.MaxHp * hpFrac), 1, State.MaxHp);
            _dashCfg = new DashConfig(hero.dashCharges + FotF.Logic.Passives.PassiveRules.ExtraDashCharges(State), hero.dashCooldown, hero.dashDuration, hero.dashInvulnerability);
            State.MaxDashCharges = _dashCfg.Charges;
            State.DashCharges = Mathf.Min(State.DashCharges + FotF.Logic.Passives.PassiveRules.ExtraDashCharges(State), State.MaxDashCharges);
        }

        /// <summary>
        /// Макс. HP и броня из пассивок, фонтана и проклятий. HP не лечит: только срезает до нового максимума.
        /// </summary>
        void RecomputeVitals()
        {
            var (maxHp, maxArmor, delay) = FotF.Logic.Passives.PassiveRules.Vitals(State, hero.maxHp, hero.maxArmor, hero.armorRegenDelay);
            if (!FotF.Logic.Passives.PassiveRules.Has(State, FotF.Logic.Passives.PassiveRules.IronVow))   // Железный обет держит HP = 1
                maxHp = Mathf.Max(1, maxHp + State.BonusMaxHp + CurseRules.MaxHpFlat(State));
            _vitals = new VitalsConfig(maxHp, maxArmor, hero.maxMana, delay, hero.armorRegenPerSecond);
            State.MaxHp = maxHp; State.MaxArmor = maxArmor;
            State.Hp = Mathf.Clamp(State.Hp, 1, maxHp);
            State.Armor = Mathf.Min(State.Armor, maxArmor);
        }

        /// <summary>Фонтан «Исцеление»: HP до максимума.</summary>
        public void HealFull() { if (!State.IsDead) State.Hp = State.MaxHp; }

        /// <summary>Фонтан «Крепость»: +amount к макс. HP, новые HP приходят полными.</summary>
        public void AddMaxHp(int amount)
        {
            State.BonusMaxHp += amount;
            int before = State.MaxHp;
            RecomputeVitals();
            State.Hp = Mathf.Min(State.MaxHp, State.Hp + Mathf.Max(0, State.MaxHp - before));
        }

        /// <summary>Взять сделку святилища (Docs/design/Проклятия и святилище.md).</summary>
        public void AddCurse(CurseInstance c)
        {
            if (!CurseRules.Take(State, c)) return;
            RecomputeVitals();
        }

        /// <summary>Очищение: снять сделку вместе с плюсом. Максимум HP возвращается, но не лечит.</summary>
        public void RemoveCurse(string id)
        {
            if (!CurseRules.Cleanse(State, id)) return;
            RecomputeVitals();
        }

        [Header("Бомба (Docs/design/Бомбы и секреты.md)")]
        [SerializeField] World.BombView bombPrefab;
        [SerializeField] ConsumableDefinition bombItem;

        /// <summary>key.bomb: положить бомбу под ноги, если есть в запасе.</summary>
        public void DropBomb()
        {
            if (State.Bombs <= 0 || bombPrefab == null || bombItem == null) return;
            State.Bombs--;
            var b = Instantiate(bombPrefab, transform.position, Quaternion.identity);
            b.Arm(bombItem.areaDamage, bombItem.radius > 0f ? bombItem.radius : 2f, bombItem.fuseSeconds > 0f ? bombItem.fuseSeconds : 1.2f);
        }

        /// <summary>Лечение зельем с учётом Берсерка (зелья вдвое слабее).</summary>
        public void HealFromPotion(int amount) => Vitals.Heal(State, Mathf.RoundToInt(amount * FotF.Logic.Passives.PassiveRules.PotionHealMultiplier(State) * CurseRules.PotionHealMultiplier(State)));

        /// <summary>Бессмертие дебаг режима: урон не проходит.</summary>
        public bool GodMode { get; set; }
        public WeaponCatalog Catalog => weapon ? weapon.Catalog : null;

        /// <summary>Дебаг: полные HP, броня, мана.</summary>
        public void RefillVitals() { Vitals.Init(State, _vitals); }

        public void TakeHit(in HitInfo hit)
        {
            if (State.IsDead) return;
            if (GodMode) return;
            var result = Vitals.ApplyDamage(State, hit.Amount, _vitals);
            if (!result.Blocked && flash) flash.Flash();
            if (!result.Blocked && !result.Killed) ApplyStatuses(hit);
            Damaged?.Invoke(hit, result);
            if (result.Killed) { body.Play("idle", true); Died?.Invoke(); }
        }

        /// <summary>Точка руки с оружием по направлению взгляда (HeroDefinition, пиксели → юниты; влево — зеркало бока).</summary>
        Vector2 HandLocal()
        {
            const float ppu = 32f;
            switch (body.CurrentFacing)
            {
                case DirectionalSpriteAnimator.Facing.Up: return hero.handNorthPixels / ppu;
                case DirectionalSpriteAnimator.Facing.Side:
                    var p = hero.handSidePixels / ppu;
                    return body.IsFlipped ? new Vector2(-p.x, p.y) : p;
                default: return hero.handSouthPixels / ppu;
            }
        }

        /// <summary>Сколько секунд натянут лук (0 — не натянут).</summary>
        public float ChargeSeconds { get; private set; }

        /// <summary>Статусы на герое (яд крыс и т.п.).</summary>
        public readonly System.Collections.Generic.List<FotF.State.StatusInstance> Statuses = new System.Collections.Generic.List<FotF.State.StatusInstance>();
        FotF.Logic.Status.StatusConfig[] _statusConfigs;
        float _statusSlow;

        void TickStatuses(float dt)
        {
            if (Statuses.Count == 0) { _statusSlow = 0f; return; }
            if (_statusConfigs == null) _statusConfigs = Combat.StatusConfigs.From(statuses);
            var t = FotF.Logic.Status.StatusEffects.Tick(Statuses, _statusConfigs, dt);
            _statusSlow = t.SlowFraction;
            if (t.Damage > 0) TakeHit(new Combat.HitInfo(t.Damage, false, Vector2.zero, 0f, Combat.Team.Enemy));
        }

        void ApplyStatuses(in Combat.HitInfo hit)
        {
            if (hit.Elements == null || hit.StatusChance <= 0f || statuses == null) return;
            if (_statusConfigs == null) _statusConfigs = Combat.StatusConfigs.From(statuses);
            foreach (var e in hit.Elements)
                if (FotF.Logic.Status.StatusEffects.Exists(_statusConfigs, e) && !FotF.Logic.Passives.PassiveRules.ImmuneTo(State, e) && _rng.NextFloat() < hit.StatusChance)
                    FotF.Logic.Status.StatusEffects.Apply(Statuses, FotF.Logic.Status.StatusEffects.ConfigFor(_statusConfigs, e));
        }

        /// <summary>Золото; Жадность — +50%.</summary>
        public void AddGold(int amount) => State.Gold += Mathf.Max(0, Mathf.RoundToInt(amount * FotF.Logic.Passives.PassiveRules.GoldMultiplier(State) * CurseRules.GoldMultiplier(State)));

        World.IInteractable FindInteractable()
        {
            var filter = new ContactFilter2D { useTriggers = true };
            Physics2D.OverlapCircle(transform.position, interactRadius, filter, _near);
            World.IInteractable best = null; float bestD = float.MaxValue;
            foreach (var c in _near)
            {
                var it = c.GetComponentInParent<World.IInteractable>();
                if (it == null || !it.CanInteract) continue;
                float d = (it.Position - transform.position).sqrMagnitude;
                if (d < bestD) { bestD = d; best = it; }
            }
            return best;
        }
    }
}
