using FotF.View.Combat;
using FotF.View.Heroes;
using UnityEngine;

namespace FotF.View.Boss
{
    /// <summary>Ударная волна Голема: кольцо растёт от центра; задевает героя на кромке (рывок сквозь — i-frames рывка).</summary>
    public sealed class ShockwaveView : MonoBehaviour
    {
        [SerializeField] SpriteRenderer ring;

        int _damage;
        float _speed, _max, _thickness, _heroRadius, _radius;
        bool _hit, _running;
        HeroController _hero;

        public void Run(int damage, float speed, float maxRadius, float thickness, float heroRadius)
        {
            _damage = damage; _speed = Mathf.Max(0.1f, speed); _max = maxRadius; _thickness = Mathf.Max(0.2f, thickness); _heroRadius = heroRadius;
            _hero = FindFirstObjectByType<HeroController>();
            _running = true;
        }

        void Update()
        {
            if (!_running) return;
            _radius += _speed * Time.deltaTime;
            if (ring) ring.transform.localScale = Vector3.one * _radius * 2f;
            if (!_hit && _hero)
            {
                float d = Vector2.Distance(_hero.transform.position, transform.position);
                if (Mathf.Abs(d - _radius) <= _thickness * 0.5f + _heroRadius)
                {
                    _hit = true;
                    _hero.TakeHit(HitInfo.FromEnemy(_damage, ((Vector2)(_hero.transform.position - transform.position)).normalized, transform.position, false));
                }
            }
            if (_radius >= _max) Destroy(gameObject);
        }
    }
}
