using FotF.Logic.Combat;
using FotF.View.World;
using UnityEngine;

namespace FotF.View.Combat
{
    /// <summary>
    /// Бомба (GDD §7.6): летит к точке прицела, через fuse взрывается — урон по площади (врагам, не герою)
    /// и ломает секретные стены в радиусе. Урон и радиус — из ConsumableDefinition бомбы.
    /// </summary>
    public sealed class BombView : MonoBehaviour
    {
        [SerializeField] FotF.Data.ConsumableDefinition bomb;
        [SerializeField] float fuseSeconds = 1.2f;
        [SerializeField] float throwSpeed = 10f;
        [SerializeField] float maxThrowDistance = 4f;

        Vector2 _to;
        Team _team;
        float _fuse;
        bool _armed;

        public void Throw(Vector2 target, Team team)
        {
            Vector2 from = transform.position;
            _to = from + Vector2.ClampMagnitude(target - from, maxThrowDistance);
            _team = team; _fuse = fuseSeconds; _armed = true;
        }

        void Update()
        {
            if (!_armed) return;
            transform.position = Vector2.MoveTowards(transform.position, _to, throwSpeed * Time.deltaTime);
            if ((_fuse -= Time.deltaTime) > 0f) return;
            _armed = false;
            int damage = bomb ? bomb.areaDamage : 40;
            float radius = bomb && bomb.areaRadius > 0f ? bomb.areaRadius : 2f;
            Vector2 at = transform.position;
            HitResolver.Area(at, radius, new HitPayload { Damage = damage, HitStop = true }, _team, at, null);
            SecretWallView.BreakAround(at, radius);
            if (CombatContext.Current) CombatContext.Current.Explosion(at, radius);
            Destroy(gameObject);
        }
    }
}
