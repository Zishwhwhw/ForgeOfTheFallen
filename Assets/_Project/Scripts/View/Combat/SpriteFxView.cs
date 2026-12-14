using FotF.Data;
using UnityEngine;

namespace FotF.View.Combat
{
    /// <summary>
    /// Проигрывает FxAnimation на своём SpriteRenderer (префаб FX/fx_sprite). Разовый эффект исчезает в конце,
    /// повторяющийся — живёт, пока его не уберут. Спавн — CombatContext.Fx(...).
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class SpriteFxView : MonoBehaviour
    {
        [SerializeField] SpriteRenderer sprite;
        FxAnimation _anim;
        float _t;

        public void Play(FxAnimation anim, float extraScale = 1f, int sortingOrder = 30)
        {
            if (!sprite) sprite = GetComponent<SpriteRenderer>();
            _anim = anim; _t = 0f;
            sprite.sortingOrder = sortingOrder;
            transform.localScale = Vector3.one * (anim ? anim.scale : 1f) * extraScale;
            Apply();
            if (anim && !anim.loop) Destroy(gameObject, anim.Duration);
        }

        void Update()
        {
            if (!_anim) return;
            _t += Time.deltaTime;
            Apply();
        }

        void Apply() { if (_anim && sprite) sprite.sprite = _anim.Frame(_t); }
    }
}
