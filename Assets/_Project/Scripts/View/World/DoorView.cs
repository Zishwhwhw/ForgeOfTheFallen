using FotF.View.Combat;
using UnityEngine;

namespace FotF.View.World
{
    /// <summary>
    /// Дверь комнаты: запирается на время боя (GDD §3.1). Решётка падает сверху за dropTime и поднимается обратно;
    /// при ударе о пол — пыль. Проход закрыт сразу (коллайдер), анимация только визуальная.
    /// </summary>
    public sealed class DoorView : MonoBehaviour
    {
        [SerializeField] Collider2D blocker;
        [SerializeField] SpriteRenderer lockedVisual;
        [SerializeField] bool lockedOnStart;
        [Tooltip("Высота, с которой падает решётка, юниты")]
        [SerializeField] float dropHeight = 1.2f;
        [SerializeField] float dropTime = 0.18f;
        [SerializeField] float raiseTime = 0.35f;

        bool _locked;
        float _t = 1f, _from, _to;      // 0 — поднята (скрыта), 1 — опущена
        float _state;
        Vector3 _rest;
        bool _ready;

        void Awake()
        {
            if (lockedVisual) _rest = lockedVisual.transform.localPosition;
            _ready = true;
            Apply(lockedOnStart, instant: true);
        }

        public void SetLocked(bool locked) => Apply(locked, instant: !_ready || !isActiveAndEnabled);

        void Apply(bool locked, bool instant)
        {
            if (blocker) blocker.enabled = locked;
            bool changed = locked != _locked;
            _locked = locked;
            if (!lockedVisual) return;
            if (instant || !Application.isPlaying) { _state = locked ? 1f : 0f; _t = 1f; Show(); return; }
            if (!changed) return;
            _from = _state; _to = locked ? 1f : 0f; _t = 0f;
        }

        void Update()
        {
            if (_t >= 1f || !lockedVisual) return;
            float dur = _to > _from ? dropTime : raiseTime;
            _t = Mathf.Min(1f, _t + Time.deltaTime / Mathf.Max(0.01f, dur));
            float k = _to > _from ? _t * _t : 1f - (1f - _t) * (1f - _t);      // падает с ускорением, поднимается плавно
            _state = Mathf.Lerp(_from, _to, k);
            Show();
            if (_t >= 1f && _to > _from)
            {   // удар решётки о пол
                var lib = CombatContext.Current ? CombatContext.Current.FxLib : null;
                if (lib && lib.dashDust) CombatContext.Fx(lib.dashDust, lockedVisual.transform.position, 0f, 1.4f, 3);
            }
        }

        void Show()
        {
            lockedVisual.enabled = _state > 0.01f;
            lockedVisual.transform.localPosition = _rest + Vector3.up * dropHeight * (1f - _state);
            var c = lockedVisual.color; c.a = Mathf.Clamp01(_state * 1.5f); lockedVisual.color = c;
        }
    }
}
