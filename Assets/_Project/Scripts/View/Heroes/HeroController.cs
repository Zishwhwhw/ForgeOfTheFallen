using System.Collections.Generic;
using System;
using FotF.Data;
using FotF.Logic.Combat;
using FotF.Logic.Enemies;
using FotF.Logic.Heroes;
using FotF.Logic.Passives;
using FotF.Logic.Status;
using FotF.Logic;
using FotF.State;
using FotF.View.Animation;
using FotF.View.Bridge;
using FotF.View.Combat;
using FotF.View.Enemies;
using UnityEngine.InputSystem;
using UnityEngine;

namespace FotF.View.Heroes
{
    /// <summary>
    /// Герой на сцене. Input → команды в Logic (A5); View только исполняет движение и показывает состояние (A4).
    /// Числа — из HeroDefinition / WeaponDefinition (A2); пассивки и проклятия — HeroModifiers из CombatContext.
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
        [Tooltip("Префаб бомбы (GDD §7.6: 40 урона по площади, ломает секретные стены)")]
        [SerializeField] BombView bombPrefab;
        [Tooltip("Радиус взаимодействия клавишей E, юниты")]
        [SerializeField] float interactRadius = 1.4f;
        [SerializeField] int seed = 12345;

        public HeroState State { get; private set; } = new HeroState();
        public HeroDefinition Definition => hero;
        public event Action<HitInfo, DamageResult> Damaged;
        public event Action Died;
        /// <summary>Сработало «Запасное сердце» (GDD §3.1).</summary>
        public event Action Revived;
        /// <summary>Оружие попало в руки (подбор, сундук, кузница, полигон) — для мета-учёта «увиденного» оружия.</summary>
        public event Action<WeaponInstance> WeaponTaken;
        public Team Team => Team.Player;

        Rigidbody2D _rb;
        InputAction _move, _aim, _fire, _dash, _swap, _interact, _bomb, _skill, _ult, _potion;
        readonly System.Collections.Generic.List<Collider2D> _near = new System.Collections.Generic.List<Collider2D>();

        /// <summary>Ближайший объект для E (для подсказки в HUD).</summary>
        public World.IInteractable Focus { get; private set; }
        HeroSpec _spec;
        HeroStats _stats;
        IRandom _rng;
        readonly HeroModifiers _noMods = new HeroModifiers();
        Vector2 _moveInput, _aimDir = Vector2.down, _dashDir;
        bool _frozen;

        public Vector2 AimDirection => _aimDir;
        public Vector2 AimWorldPoint { get; private set; }
        public HeroModifiers Mods => CombatContext.ModsOrDefault ?? _noMods;
        public HeroStats Stats => _stats;
        /// <summary>Запрет управления (меню выбора пассивки, переход между этажами).</summary>
        public bool InputLocked { get; set; }
        /// <summary>Серая коробка: E после смерти перезапускает сцену. RunDirector выключает.</summary>
        public bool RestartSceneOnDeath { get; set; } = true;
        /// <summary>Пролог (решение владельца 13.12): HP не опускается ниже 1.</summary>
        public bool Immortal { get; set; }

        void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _rng = new SeededRandom(seed);
            _spec = DataBridge.Hero(hero);
            _stats = HeroStats.Compute(_spec, Mods, State.MaxHpBonus);
            HeroSetup.InitNew(State, _spec, _stats);
            SetSlot(0, WeaponFactory.Create(hero.startWeapon));
            SetSlot(1, WeaponFactory.Create(secondWeapon));
            if (worldCamera == null) worldCamera = Camera.main;

            var map = controls.FindActionMap("Player", true);
            _move = map.FindAction("Move", true); _aim = map.FindAction("Aim", true);
            _fire = map.FindAction("Fire", true); _dash = map.FindAction("Dash", true); _swap = map.FindAction("Swap", true);
            _interact = map.FindAction("Interact", true);
            _bomb = map.FindAction("Bomb", false);        // необязательно: в старых ассетах ввода действия нет
            _skill = map.FindAction("Skill", false);
            _ult = map.FindAction("Ultimate", false);
            _potion = map.FindAction("Potion", false);    // H — выпить зелье из запаса (решение владельца 13.12)
        }

        void OnEnable() { controls.FindActionMap("Player").Enable(); }
        void OnDisable() { controls.FindActionMap("Player").Disable(); }

        /// <summary>Подменить состояние (продолжение забега из сейва/RunDirector) и пересчитать статы.</summary>
        public void Adopt(HeroState state)
        {
            State = state ?? new HeroState();
            RecomputeStats();
            weapon.Show(State.ActiveWeapon.Instance);
        }

        /// <summary>После пассивки/проклятия/фонтана: новые максимумы. maxHpGain — лечение вместе с ростом максимума.</summary>
        public void RecomputeStats(int maxHpGain = 0)
        {
            _stats = HeroStats.Compute(_spec, Mods, State.MaxHpBonus);
            HeroSetup.ApplyStats(State, _stats, maxHpGain);
        }

        /// <summary>Живая примерка в убежище (GDD §4.3): прицел в точку, спуск и навык — от HubDirector, а не от игрока.</summary>
        public Vector2? DemoAimPoint { get; set; }
        public bool DemoFire { get; set; }
        bool _demoSkill, _demoFirePrev;
        public void DemoSkill() => _demoSkill = true;

        /// <summary>Убежище: герой стоит с пустыми руками, пока игрок не выбрал его у постамента.</summary>
        public void Disarm()
        {
            SetSlot(0, null); SetSlot(1, null); State.ActiveSlot = 0;
            weapon.Show(null);
        }

        /// <summary>Выбор у постамента: в руки — стартовое оружие героя (и второе, если задано).</summary>
        public void Arm()
        {
            SetSlot(0, WeaponFactory.Create(hero.startWeapon));
            SetSlot(1, WeaponFactory.Create(secondWeapon));
            State.ActiveSlot = 0;
            weapon.Show(State.ActiveWeapon.Instance);
        }

        /// <summary>Положить экземпляр в слот (null — очистить).</summary>
        public void SetSlot(int slot, WeaponInstance w)
        {
            var s = State.Weapons[slot];
            s.Instance = w;
            s.WeaponId = w?.DefinitionId;
            s.CooldownLeft = 0f;
            s.ResetTransient();
            if (slot == State.ActiveSlot) weapon.Show(w);
            if (w != null) WeaponTaken?.Invoke(w);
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
            var mods = Mods;
            var rules = CombatContext.StatusRulesOrDefault;
            HeroAbilities.Tick(State, dt);                // до Vitals: бастион снимает задержку брони
            Vitals.Tick(State, _stats.Vitals, dt);
            Dash.Tick(State, _stats.Dash, dt);
            if (!State.IsDead)
            {
                var st = HeroDefense.TickStatuses(State, _stats.Vitals, rules, dt, mods.BurnImmune);
                _frozen = st.Incapacitated;
                if (st.Damage > 0 && flash) flash.Flash();
                if (State.IsDead) { if (Immortal) State.Hp = 1; else { OnDeath(); return; } }
            }
            if (State.IsDead)
            {
                _moveInput = Vector2.zero;
                // серая коробка: E — перезапуск сцены; в забеге панель итогов показывает RunDirector
                if (RestartSceneOnDeath && _interact.WasPressedThisFrame())
                    UnityEngine.SceneManagement.SceneManager.LoadScene(gameObject.scene.buildIndex >= 0 ? gameObject.scene.buildIndex : 0);
                return;
            }

            Focus = InputLocked ? null : FindInteractable();
            if (Focus != null && _interact.WasPressedThisFrame()) Focus.Interact(this);

            bool control = !InputLocked && !_frozen;
            _moveInput = control ? Vector2.ClampMagnitude(_move.ReadValue<Vector2>(), 1f) : Vector2.zero;
            Vector2 screen = _aim.ReadValue<Vector2>();
            AimWorldPoint = DemoAimPoint ?? (Vector2)worldCamera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -worldCamera.transform.position.z));
            Vector2 toAim = AimWorldPoint - (Vector2)transform.position;
            if (toAim.sqrMagnitude > 0.01f) _aimDir = toAim.normalized;
            if (FotF.View.Run.GameSession.Settings.AssistAim) _aimDir = AssistAim(_aimDir);
            weapon.Aim(_aimDir);

            if (control && _swap.WasPressedThisFrame() && WeaponDriver.Swap(State, mods))
            {
                weapon.Show(State.ActiveWeapon.Instance);
                Swapped?.Invoke();
                FotF.View.Audio.AudioDirector.Sfx("swap");
            }
            if (control && _dash.WasPressedThisFrame() && Dash.TryStart(State, _stats.Dash))
            {
                _dashDir = _moveInput.sqrMagnitude > 0.01f ? _moveInput.normalized : _aimDir;
                WeaponDriver.OnDash(State, mods);
                Dashed?.Invoke();
                var lib = CombatContext.Current ? CombatContext.Current.FxLib : null;
                if (lib) CombatContext.Fx(lib.dashDust, (Vector2)transform.position + _dashDir * -0.3f, 0f, 1f, 3);
                FotF.View.Audio.AudioDirector.Sfx("dash");
            }
            if (control && _bomb != null && _bomb.WasPressedThisFrame()) ThrowBomb();
            if (control && _potion != null && _potion.WasPressedThisFrame()) DrinkPotion();
            bool skillPressed = (control && _skill != null && _skill.WasPressedThisFrame()) || _demoSkill;
            _demoSkill = false;
            if (skillPressed && HeroAbilities.TryUseSkill(State, Abilities)) UseSkill();
            if (control && _ult != null && _ult.WasPressedThisFrame() && HeroAbilities.TryUseUltimate(State, Abilities, _spec.UltimateCooldown)) UseUltimate();
            DashSpecial();

            // оружие: активный слот получает спуск, второй — только перезарядку/остывание
            bool fireOk = (control || DemoAimPoint.HasValue) && !State.IsDashing;
            bool held = DemoAimPoint.HasValue ? DemoFire : _fire.IsPressed();
            bool down = DemoAimPoint.HasValue ? DemoFire && !_demoFirePrev : _fire.WasPressedThisFrame();
            bool up = DemoAimPoint.HasValue ? !DemoFire && _demoFirePrev : _fire.WasReleasedThisFrame();
            _demoFirePrev = DemoFire;
            var input = new TriggerInput(fireOk && held, fireOk && down, up, _aimDir.Deg());
            var plan = WeaponDriver.Tick(State, State.ActiveWeapon, mods, input, dt, _rng);
            WeaponDriver.Tick(State, State.Weapons[1 - State.ActiveSlot], mods, new TriggerInput(false, false, false, 0f), dt, _rng);
            if (plan != null) weapon.Execute(plan, Team);

            body.SetFacing(_aimDir);
            body.Play(State.IsDashing ? "dash" : _moveInput.sqrMagnitude > 0.01f ? "run" : "idle");
        }

        void FixedUpdate()
        {
            if (State.IsDead) { _rb.linearVelocity = Vector2.zero; return; }
            float slow = StatusService.Speed(State.Statuses, CombatContext.StatusRulesOrDefault);
            _rb.linearVelocity = State.IsDashing
                ? _dashDir * (_spec.DashDistance / Mathf.Max(0.01f, _spec.DashDuration))
                : _moveInput * _stats.MoveSpeed * slow;
        }

        public void TakeHit(in HitInfo hit)
        {
            if (State.IsDead || hit.Source == Team.Player) return;
            if (HeroAbilities.Blocks(State, Abilities, _aimDir.ToVec(), (hit.SourcePosition - (Vector2)transform.position).ToVec())) { Counter(); return; }
            int amount = HeroAbilities.IncomingDamage(State, Abilities, hit.Amount);
            var r = HeroDefense.TakeHit(State, _stats.Vitals, amount, hit.Element, hit.StatusChance,
                                        CombatContext.StatusRulesOrDefault, _rng, Mods.BurnImmune);
            if (!r.Damage.Blocked && flash) flash.Flash();
            if (!r.Damage.Blocked) FotF.View.Audio.AudioDirector.Sfx("hero_hurt");
            Damaged?.Invoke(hit, r.Damage);
            if (r.Damage.Killed && Immortal) { State.Hp = 1; return; }
            if (r.Damage.Killed)
            {
                var heart = CombatContext.Current && CombatContext.Current.Bridge != null ? CombatContext.Current.Bridge.Item(FotF.Logic.Loot.ItemService.SpareHeartId) : null;
                if (FotF.Logic.Loot.ItemService.TryRevive(State, heart != null ? heart.ReviveHpFraction : 0.5f)) { Revived?.Invoke(); return; }
                OnDeath();
            }
        }

        // ── навык, ульта, особые рывки (GDD §4.2, трактовка ◆; числа — heroes.json) ──
        public AbilitySpec Abilities => _spec != null ? _spec.Abilities : null;
        public event Action<SkillKind> SkillUsed;
        /// <summary>Рывок начат / оружие сменено (пролог, звук).</summary>
        public event Action Dashed, Swapped;
        public event Action<UltimateKind> UltimateUsed;
        static readonly List<Vec2> AbilityPositions = new List<Vec2>();
        static readonly List<EnemyController> AbilityTargets = new List<EnemyController>();
        static readonly List<Collider2D> PushBuffer = new List<Collider2D>();
        readonly HashSet<EnemyController> _pushedThisDash = new HashSet<EnemyController>();
        bool _phasing;

        void UseSkill()
        {
            var a = Abilities;
            if (a.Skill == SkillKind.ChainLightning) ChainLightning(a);
            SkillUsed?.Invoke(a.Skill);
        }

        void UseUltimate()
        {
            var a = Abilities;
            if (a.Ultimate == UltimateKind.StormSphere && CombatContext.Current && CombatContext.Current.StormSpherePrefab)
            {
                var sphere = Instantiate(CombatContext.Current.StormSpherePrefab, transform.position, Quaternion.identity);
                sphere.Launch(a, _aimDir, Vector2.Distance(transform.position, AimWorldPoint));
            }
            GameFeel.Shake();
            UltimateUsed?.Invoke(a.Ultimate);
        }

        /// <summary>Блок Рыцаря поймал удар: контрудар по дуге перед героем, отбрасывание.</summary>
        void Counter()
        {
            var a = Abilities;
            State.BlockLeft = 0f;                         // один блок — один контрудар
            Vector2 at = (Vector2)transform.position + _aimDir * (a.CounterRadius * 0.5f);
            HitResolver.Area(at, a.CounterRadius, new HitPayload { Damage = a.CounterDamage, Knockback = a.CounterKnockback, HitStop = true }, Team, transform.position, null);
            if (flash) flash.Flash();
            GameFeel.HeavyHit();
        }

        void ChainLightning(AbilitySpec a)
        {
            AbilityPositions.Clear(); AbilityTargets.Clear();
            foreach (var e in EnemyController.Active) if (e && !e.State.IsDead) { AbilityTargets.Add(e); AbilityPositions.Add(e.transform.position.ToVec()); }
            var order = HeroAbilities.ChainTargets(transform.position.ToVec(), AimWorldPoint.ToVec(), AbilityPositions, a);
            if (order.Count == 0) return;
            var payload = new HitPayload { Damage = a.ChainDamage, Elements = new[] { Element.Lightning }, StatusChance = a.ChainShockChance };
            var points = new Vector2[order.Count + 1];
            points[0] = transform.position;
            Vector2 from = transform.position;
            for (int k = 0; k < order.Count; k++)
            {
                var e = AbilityTargets[order[k]];
                Vector2 at = e.transform.position;
                e.TakeHit(new HitInfo(payload, (at - from).normalized, Team, false, false, from));
                points[k + 1] = at; from = at;
            }
            if (CombatContext.Current) CombatContext.Current.Chain(points);
        }

        /// <summary>Рывок Рыцаря толкает врагов на пути; парение Мага проходит сквозь врагов (их тела не мешают).</summary>
        void DashSpecial()
        {
            var a = Abilities;
            if (a == null) return;
            bool phase = State.IsDashing && a.DashPhases;
            if (phase != _phasing)
            {
                _phasing = phase;
                _rb.excludeLayers = phase && CombatContext.Current ? CombatContext.Current.EnemyMask : (LayerMask)0;
            }
            if (!State.IsDashing) { _pushedThisDash.Clear(); return; }
            if (a.DashPushForce <= 0f) return;
            var filter = new ContactFilter2D { useTriggers = false };
            if (CombatContext.Current) { filter.useLayerMask = true; filter.layerMask = CombatContext.Current.EnemyMask; }
            Physics2D.OverlapCircle(transform.position, 0.6f, filter, PushBuffer);
            foreach (var c in PushBuffer)
            {
                var e = c.GetComponentInParent<EnemyController>();
                if (e == null || !_pushedThisDash.Add(e)) continue;
                e.TakeHit(new HitInfo(new HitPayload { Damage = 0, Knockback = a.DashPushForce }, _dashDir, Team, false, false, transform.position));
            }
        }

        /// <summary>Assist aim (GDD §5.5): доворот на врага в узком конусе; числа — gamefeel.json.</summary>
        Vector2 AssistAim(Vector2 dir)
        {
            var gf = CombatContext.Current && CombatContext.Current.Database ? CombatContext.Current.Database.gameFeel : null;
            AbilityPositions.Clear();
            foreach (var e in EnemyController.Active) if (e && !e.State.IsDead) AbilityPositions.Add(e.transform.position.ToVec());
            return AimAssist.Adjust(transform.position.ToVec(), dir.ToVec(), AbilityPositions, gf ? gf.assistAimDegrees : 16f, gf ? gf.assistAimRange : 9f).ToVector();
        }

        void DrinkPotion()
        {
            var bridge = CombatContext.Current ? CombatContext.Current.Bridge : null;
            var id = FotF.Logic.Loot.ItemService.Drink(State, i => bridge != null ? bridge.Item(i) : null, Mods);
            if (id != null) FotF.View.Audio.AudioDirector.Sfx("potion");
        }

        void OnDeath()
        {
            body.Play("idle", true);
            Died?.Invoke();
        }

        /// <summary>Золото уже посчитано в Logic (вкл. «Сделку жадности»).</summary>
        public void AddGold(int amount) => State.Gold += Mathf.Max(0, amount);

        public void Heal(int amount)
        {
            if (State.IsDead || amount <= 0) return;
            State.Hp = Mathf.Min(State.MaxHp, State.Hp + Mathf.RoundToInt(amount * Mods.PotionHealMultiplier));
            var lib = CombatContext.Current ? CombatContext.Current.FxLib : null;
            if (lib && lib.heal)
            {   // зелёные искры лечения идут за героем
                var fx = CombatContext.Fx(lib.heal, transform.position + Vector3.up * 0.5f, 0f, 1f, 31);
                if (fx) fx.transform.SetParent(transform, true);
            }
        }

        public void AddMana(int amount) => Vitals.AddMana(State, amount);
        public void AddBombs(int count) => State.Bombs += Mathf.Max(0, count);

        void ThrowBomb()
        {
            if (State.Bombs <= 0 || bombPrefab == null) return;
            State.Bombs--;
            Instantiate(bombPrefab, transform.position, Quaternion.identity).Throw(AimWorldPoint, Team);
        }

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
