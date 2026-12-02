using FotF.View.Combat;
using FotF.View.Heroes;
using UnityEngine;

namespace FotF.View.World
{
    /// <summary>
    /// Клетка помощника (Docs/design/Клетка помощника.md): толстая клетка, ломается ударами (HP из helpers.json).
    /// Сломал — помощник выходит и идёт за героем. Если помощник уже есть, спасённый уходит в убежище (одновременно — один).
    /// </summary>
    public sealed class CageView : MonoBehaviour, IDamageable
    {
        [SerializeField] HelperController helperPrefab;
        [SerializeField] SpriteRenderer body;
        [SerializeField] SpriteFlash flash;
        [SerializeField] Collider2D blocker;
        [SerializeField] DamageNumberView damageNumberPrefab;
        [SerializeField] Color brokenTint = new Color(0.4f, 0.4f, 0.45f, 0.6f);
        [SerializeField] string thanksLine = "Спасибо! Я с тобой.";

        int _hp;
        public bool Broken { get; private set; }
        public Team Team => Team.Enemy;

        void Awake() => _hp = helperPrefab && helperPrefab.Definition ? helperPrefab.Definition.cageHp : 30;

        public void TakeHit(in HitInfo hit)
        {
            if (Broken || hit.Source == Team) return;
            _hp -= hit.Amount;
            if (flash) flash.Flash();
            if (damageNumberPrefab) Instantiate(damageNumberPrefab, transform.position + Vector3.up, Quaternion.identity).Show(hit.Amount, hit.IsCrit);
            if (_hp <= 0) Break();
        }

        public void Break()
        {
            if (Broken) return;
            Broken = true;
            if (blocker) blocker.enabled = false;
            if (body) body.color = brokenTint;
            var hero = FindAnyObjectByType<HeroController>();
            var hud = FindAnyObjectByType<FotF.View.UI.HeroHudView>();
            if (HelperController.All.Count > 0 || helperPrefab == null || hero == null)
            {
                if (hud) hud.ShowAnnouncement("Спасённый ушёл в убежище");
                return;
            }
            // Без родителя: помощник переживает пересборку этажа
            var helper = Instantiate(helperPrefab, transform.position + Vector3.down * 0.8f, Quaternion.identity);
            helper.Init(hero, thanksLine);
            if (hud) hud.ShowAnnouncement((helperPrefab.Definition ? helperPrefab.Definition.displayName : "Помощник") + " идёт с тобой");
        }
    }
}
