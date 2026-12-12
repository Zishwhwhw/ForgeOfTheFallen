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
}
