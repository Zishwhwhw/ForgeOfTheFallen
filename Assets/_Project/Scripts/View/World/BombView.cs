using System.Collections.Generic;
using FotF.View.Combat;
using UnityEngine;

namespace FotF.View.World
{
    /// <summary>
    /// Бомба (Docs/design/Бомбы и секреты.md): лежит fuseSeconds, мигает, взрывается — урон врагам в радиусе,
    /// ломает секретные стены. Героя не ранит (решение 02.12). Числа — ConsumableDefinition item.bomb.
    /// </summary>
    public sealed class BombView : MonoBehaviour
    {
        [SerializeField] SpriteRenderer body;
        [SerializeField] SpriteRenderer explosion;
        [SerializeField] Sprite[] explosionFrames = System.Array.Empty<Sprite>();
        [SerializeField] float explosionFrameSeconds = 0.08f;

        float _fuse, _radius, _t;
        int _damage;
        bool _exploded;
        static readonly List<Collider2D> Hits = new List<Collider2D>();

        public void Arm(int damage, float radius, float fuseSeconds)
        {
            _damage = damage; _radius = radius; _fuse = fuseSeconds;
            if (explosion) explosion.enabled = false;
        }

        void Update()
        {
            _t += Time.deltaTime;
            if (!_exploded)
            {
                if (body) body.color = Mathf.Repeat(_t * (_t > _fuse * 0.6f ? 10f : 4f), 1f) < 0.5f ? Color.white : new Color32(0xff, 0x00, 0x44, 0xff);
                if (_t >= _fuse) Explode();
                return;
            }
            int frame = (int)((_t - _fuse) / explosionFrameSeconds);
            if (frame >= explosionFrames.Length) { Destroy(gameObject); return; }
            if (explosion) explosion.sprite = explosionFrames[frame];
        }

        void Explode()
        {
            _exploded = true;
            if (body) body.enabled = false;
            if (explosion) { explosion.enabled = explosionFrames.Length > 0; explosion.transform.localScale = Vector3.one * _radius; }
            var filter = new ContactFilter2D { useTriggers = true };
            Physics2D.OverlapCircle(transform.position, _radius, filter, Hits);
            var done = new HashSet<Object>();
            foreach (var c in Hits)
            {
                var wall = c.GetComponentInParent<SecretWallView>();
                if (wall && done.Add(wall)) { wall.Break(); continue; }
                var target = c.GetComponentInParent<IDamageable>();
                if (target == null || target.Team == Team.Player || !done.Add((Object)target)) continue;
                Vector2 dir = ((Vector2)(c.transform.position - transform.position)).normalized;
                target.TakeHit(new HitInfo(_damage, false, dir, 0f, Team.Player, null, 0f, 6f));
            }
            HitStop.Request(0.04f);
        }
    }
}
