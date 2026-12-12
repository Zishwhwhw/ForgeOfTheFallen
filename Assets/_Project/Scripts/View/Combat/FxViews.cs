using UnityEngine;

namespace FotF.View.Combat
{
    /// <summary>Вспышка взрыва: круг нужного радиуса, гаснет за lifetime (префаб, арт — позже).</summary>
    public sealed class ExplosionFxView : MonoBehaviour
    {
        [SerializeField] SpriteRenderer circle;
        [SerializeField] float lifetime = 0.25f;
        float _t;

        public void Play(float radius) { transform.localScale = Vector3.one * radius * 2f; Destroy(gameObject, lifetime); }

        void Update()
        {
            _t += Time.deltaTime;
            if (circle) { var c = circle.color; c.a = Mathf.Clamp01(1f - _t / lifetime); circle.color = c; }
        }
    }

    /// <summary>Цепная молния: ломаная LineRenderer по целям, гаснет быстро.</summary>
    [RequireComponent(typeof(LineRenderer))]
    public sealed class ChainFxView : MonoBehaviour
    {
        [SerializeField] float lifetime = 0.15f;

        public void Play(Vector2[] points)
        {
            var line = GetComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = points.Length;
            for (int i = 0; i < points.Length; i++) line.SetPosition(i, points[i]);
            Destroy(gameObject, lifetime);
        }
    }
}
