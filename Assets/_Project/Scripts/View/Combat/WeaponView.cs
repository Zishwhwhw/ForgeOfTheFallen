using System.Collections.Generic;
using FotF.Data;
using FotF.Logic.Combat;
using FotF.State;
using UnityEngine;

namespace FotF.View.Combat
{
    /// <summary>
    /// Оружие в руках: вращается за прицелом на 360° (GDD §5.5), показывает спрайт (у гибрида — база + деталь + оттенок,
    /// GDD §6.4), исполняет атаку (взмах или снаряд) по статам WeaponInstance, когда Logic разрешил выстрел.
    /// </summary>
    public sealed class WeaponView : MonoBehaviour
    {
        [SerializeField] WeaponCatalog catalog;
        [SerializeField] SpriteRenderer weaponRenderer;
        [Tooltip("Сменная деталь второго родителя у гибрида")]
        [SerializeField] SpriteRenderer detailRenderer;
        [SerializeField] Transform muzzle;
        [SerializeField] ProjectileView projectilePrefab;
        [SerializeField] SpriteRenderer swingEffect;
        [SerializeField] float swingEffectSeconds = 0.08f;
        [SerializeField] LayerMask hittableMask = ~0;
        [Tooltip("Отступ оружия от центра героя, юниты")]
        [SerializeField] float holdDistance = 0.45f;
        [Header("Хват (Art Bible §5.1)")]
        [Tooltip("Перчатка героя 4×4 px: рисуется на рукояти в gripPixel и secondGripPixel")]
        [SerializeField] SpriteRenderer mainHand;
        [SerializeField] SpriteRenderer secondHand;
        [Tooltip("Ведущая рука у тела по направлению, юниты от опоры оружия: лицом к камере — слева от зрителя")]
        [SerializeField] Vector2 handDown = new Vector2(-0.22f, -0.05f);
        [SerializeField] Vector2 handSide = new Vector2(0.1f, -0.02f);
        [SerializeField] Vector2 handUp = new Vector2(0.22f, 0f);
        [Tooltip("Насколько рука вынесена к прицелу, юниты")]
        [SerializeField] float reach = 0.18f;
        [Tooltip("Цвет редкости «Франкен» (Art Bible §3: #f77622)")]
        [SerializeField] Color frankenTint = new Color32(0xff, 0xc8, 0x9a, 0xff);

        readonly List<Collider2D> _overlaps = new List<Collider2D>();
        readonly HashSet<IDamageable> _hitThisSwing = new HashSet<IDamageable>();
        WeaponInstance _weapon;
        float _swingFxLeft;

        public WeaponCatalog Catalog => catalog;

        public void Show(WeaponInstance weapon)
        {
            _weapon = weapon;
            var baseDef = weapon != null && catalog ? catalog.Find(weapon.DefinitionId) : null;
            var detailDef = weapon != null && weapon.IsHybrid && catalog ? catalog.Find(weapon.DetailId) : null;
            if (weaponRenderer)
            {
                weaponRenderer.sprite = baseDef ? baseDef.sprite : null;
                weaponRenderer.color = weapon != null && weapon.IsHybrid ? frankenTint : Color.white;
                weaponRenderer.transform.localRotation = Quaternion.Euler(0, 0, baseDef ? -baseDef.spriteForwardAngle : 0f);
            }
            _def = baseDef;
            PlaceGrip(baseDef);
            if (detailRenderer)
            {
                detailRenderer.sprite = detailDef ? detailDef.sprite : null;
                detailRenderer.enabled = detailDef != null;
                detailRenderer.transform.localRotation = Quaternion.Euler(0, 0, detailDef ? -detailDef.spriteForwardAngle : 0f);
            }
        }

        float _pivotHeight;
        void Awake() { _pivotHeight = transform.localPosition.y; }

        WeaponDefinition _def;
        HoldType Hold => _def ? _def.holdType : HoldType.OneHandMelee;

        /// <summary>Перчатки на рукоять и вторую точку хвата, дуло — по разметке спрайта (точки в пикселях от левого верхнего угла).</summary>
        void PlaceGrip(WeaponDefinition def)
        {
            bool has = def && def.sprite;
            if (mainHand) mainHand.enabled = has;
            if (secondHand) secondHand.enabled = has && def.secondGripPixel != Vector2.zero;
            if (!has) return;
            float ppu = def.sprite.pixelsPerUnit;
            Vector3 Local(Vector2 px) => new Vector3((px.x - def.gripPixel.x) / ppu, -(px.y - def.gripPixel.y) / ppu);
            var rot = Quaternion.Euler(0, 0, -def.spriteForwardAngle);
            if (mainHand) mainHand.transform.localPosition = Vector3.zero;
            if (secondHand && secondHand.enabled) secondHand.transform.localPosition = rot * Local(def.secondGripPixel);
            if (muzzle) muzzle.localPosition = def.muzzlePixel != Vector2.zero ? rot * Local(def.muzzlePixel) : Vector3.right * 0.45f;
        }

        Vector2 _aim = Vector2.right;
        float _poseTime = 99f;

        public void Aim(Vector2 aimDir)
        {
            _aim = aimDir.sqrMagnitude > 0.0001f ? aimDir.normalized : _aim;
            Pose();
        }

        void LateUpdate()
        {
            _poseTime += Time.deltaTime;
            Pose();
        }

        /// <summary>
        /// Поза слоя: рука у тела по направлению (юг/бок/север, как у тела), оружие к прицелу, плюс движение атаки по типу хвата
        /// (Art Bible §5.1) — одно на тип, подходит всем видам и гибридам.
        /// </summary>
        void Pose()
        {
            bool side = Mathf.Abs(_aim.x) > Mathf.Abs(_aim.y) * 1.1f, up = !side && _aim.y > 0f;
            bool left = _aim.x < 0f;
            float mirror = left ? -1f : 1f;
            Vector2 hand = side ? new Vector2(handSide.x * mirror, handSide.y) : up ? handUp : handDown;

            float angle = Mathf.Atan2(_aim.y, _aim.x) * Mathf.Rad2Deg, offset = 0f, kick = 0f;
            float t = _poseTime;
            switch (Hold)
            {
                case HoldType.OneHandMelee:     // взмах дугой −100° → +60° за 0.12 с, возврат 0.1 с
                    if (t < 0.12f) offset = Mathf.Lerp(-100f, 60f, Ease(t / 0.12f));
                    else if (t < 0.22f) offset = Mathf.Lerp(60f, 0f, (t - 0.12f) / 0.1f);
                    break;
                case HoldType.TwoHandHeavy:     // вне атаки на плече; удар вниз, задержка-«стоп», возврат на плечо
                    const float rest = 75f;
                    if (t < 0.07f) offset = Mathf.Lerp(rest, -35f, Ease(t / 0.07f));
                    else if (t < 0.15f) offset = -35f;
                    else if (t < 0.4f) offset = Mathf.Lerp(-35f, rest, Ease((t - 0.15f) / 0.25f));
                    else offset = rest;
                    break;
                case HoldType.Pistol:
                case HoldType.TwoHandGun:       // откат 2/3 px и подброс 4°, возврат 0.08 с
                    if (t < 0.08f) { float k = 1f - t / 0.08f; kick = (Hold == HoldType.Pistol ? 2f : 3f) / 32f * k; offset = 4f * k; }
                    break;
                case HoldType.Staff:            // навершие вверх-вперёд, при касте приподнимается на 6°
                    offset = 20f + (t < 0.15f ? 6f * (1f - t / 0.15f) : 0f);
                    break;
                case HoldType.Bow:
                    if (t < 0.1f) kick = 2f / 32f * (1f - t / 0.1f);
                    break;
            }
            if (_def == null) offset = kick = 0f;
            float final = angle + offset * mirror;
            transform.localRotation = Quaternion.Euler(0, 0, final);
            transform.localScale = new Vector3(1f, left ? -1f : 1f, 1f);                  // слева оружие не вверх ногами
            transform.localPosition = (Vector3)(hand + _aim * (reach - kick)) + Vector3.up * _pivotHeight;

            // при прицеле вверх оружие за телом, иначе перед ним; перчатки поверх рукояти
            int order = up ? -2 : 2;
            if (weaponRenderer) weaponRenderer.sortingOrder = order;
            if (detailRenderer) detailRenderer.sortingOrder = order + 1;
            foreach (var h in new[] { mainHand, secondHand })
                if (h) { h.sortingOrder = order + 2; h.transform.rotation = Quaternion.identity; h.transform.localScale = new Vector3(1f, left ? -1f : 1f, 1f); }
        }

        static float Ease(float x) => 1f - (1f - x) * (1f - x);

        /// <summary>Исполнить план атаки из WeaponDriver: взмах или снаряды (очередь арбалета — с задержкой).</summary>
        public void Execute(AttackPlan plan, Team team)
        {
            if (plan == null) return;
            _poseTime = 0f;                                                           // движение атаки по типу хвата
            if (plan.IsMelee) Swing(plan.Swing, team);
            foreach (var shot in plan.Shots)
            {
                if (shot.Delay > 0f) StartCoroutine(Delayed(shot, team));
                else Spawn(shot, team);
            }
        }

        System.Collections.IEnumerator Delayed(ProjectileShot shot, Team team)
        {
            yield return new WaitForSeconds(shot.Delay);
            Spawn(shot, team);
        }

        void Spawn(in ProjectileShot shot, Team team)
        {
            if (projectilePrefab == null) return;
            Vector3 origin = muzzle ? muzzle.position : transform.position;
            var p = Instantiate(projectilePrefab, origin, Quaternion.identity);
            var lib = CombatContext.Current ? CombatContext.Current.FxLib : null;
            var look = _def && _def.projectileLook ? _def.projectileLook : lib ? lib.ProjectileFor(shot.Hit.Elements) : null;
            if (look) p.SetLook(look);
            p.Launch(shot, team);
            bool gun = (Hold == HoldType.Pistol || Hold == HoldType.TwoHandGun) && !(_def && _def.family == WeaponFamily.Crossbow);
            if (lib && gun) CombatContext.Fx(lib.muzzleFlash, origin, shot.AngleDeg, 1f, 40);     // вспышка из дула; арбалет — без неё
            if (shot.Delay > 0f) _poseTime = 0f;                                      // очередь: откат на каждый выстрел
        }

        void Swing(in MeleeSwing swing, Team team)
        {
            _hitThisSwing.Clear();
            var filter = new ContactFilter2D { useTriggers = true, useLayerMask = true, layerMask = hittableMask };
            Vector2 center = transform.parent.position + Vector3.up * _pivotHeight;
            Vector2 aimDir = VecExt.Dir(swing.AngleDeg);
            Physics2D.OverlapCircle(center, swing.Radius, filter, _overlaps);
            float half = swing.ArcDeg * 0.5f;
            foreach (var col in _overlaps)
            {
                Vector2 to = (Vector2)col.bounds.center - center;
                if (Vector2.Angle(aimDir, to) > half) continue;
                if (col.TryGetComponent(out ProjectileView projectile))
                {
                    if (projectile.Team == team) continue;
                    if (swing.ReflectsProjectiles) projectile.Reflect(team, Mathf.Max(projectile.Damage, swing.Hit.Damage));   // «Отражение клинка»
                    else if (swing.CutsProjectiles) Destroy(projectile.gameObject);
                    continue;
                }
                var target = col.GetComponentInParent<IDamageable>();
                if (target == null || target.Team == team || !_hitThisSwing.Add(target)) continue;
                HitResolver.Deliver(target, col.bounds.center, swing.Hit, to.normalized, team, false, center);
            }
            if (swing.ShockwaveRadius > 0f)                                         // Кулак Голема: волна по площади
            {
                var wave = swing.Hit; wave.ExplosionRadius = 0f; wave.ChainTargets = 0;
                HitResolver.Area(center, swing.ShockwaveRadius, wave, team, center, _hitThisSwing);
                if (CombatContext.Current) CombatContext.Current.Explosion(center, swing.ShockwaveRadius);
            }
            if (swingEffect) { swingEffect.enabled = true; _swingFxLeft = swingEffectSeconds; }
        }

        void Update()
        {
            if (_swingFxLeft > 0f && (_swingFxLeft -= Time.deltaTime) <= 0f && swingEffect) swingEffect.enabled = false;
            if (_weapon != null && _weapon.IsJackpot && weaponRenderer)
                weaponRenderer.color = Color.Lerp(new Color32(0xf7, 0x76, 0x22, 0xff), new Color32(0x2c, 0xe8, 0xf5, 0xff), Mathf.PingPong(Time.time, 1f)); // переливание идеального сплава
        }

        void OnDrawGizmosSelected()
        {
            if (_weapon == null || _weapon.AttackType != AttackType.Melee || transform.parent == null) return;
            Gizmos.color = new Color(1f, 0.6f, 0.2f, 0.4f);
            Gizmos.DrawWireSphere(transform.parent.position + Vector3.up * _pivotHeight, _weapon.MeleeRadius);
        }
    }
}
