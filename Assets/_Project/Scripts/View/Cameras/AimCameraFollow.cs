using FotF.View.Heroes;
using UnityEngine;

namespace FotF.View.Cameras
{
    /// <summary>Камера следует за героем со сдвигом к прицелу (GDD §3.1).</summary>
    public sealed class AimCameraFollow : MonoBehaviour
    {
        [SerializeField] HeroController target;
        [Tooltip("Доля расстояния до прицела, на которую сдвигается камера")]
        [SerializeField, Range(0f, 0.5f)] float aimLead = 0.2f;
        [Tooltip("Максимальный сдвиг к прицелу, юниты")]
        [SerializeField] float maxLead = 2.5f;
        [SerializeField] float smoothTime = 0.12f;

        Vector3 _velocity;
        Vector3 _shakeOffset;
        static float _shakeAmp, _shakeLeft, _shakeTotal;

        /// <summary>Тряска (GDD §10.2: слабая, отключаемая). Вызывать через GameFeel.Shake — там учтены настройки.</summary>
        public static void Shake(float amplitude, float seconds)
        {
            if (amplitude <= 0f || seconds <= 0f) return;
            _shakeAmp = Mathf.Max(_shakeLeft > 0f ? _shakeAmp : 0f, amplitude);
            _shakeLeft = _shakeTotal = Mathf.Max(_shakeLeft, seconds);
        }

        /// <summary>Герой появился из префаба (забег): следить за ним, камера сразу на месте.</summary>
        public void SetTarget(HeroController hero)
        {
            target = hero;
            _shakeOffset = Vector3.zero;
            if (hero) transform.position = new Vector3(hero.transform.position.x, hero.transform.position.y, transform.position.z);
        }

        /// <summary>Телепорт героя (новый этаж, арена): без плавного перелёта.</summary>
        public void Snap() => SetTarget(target);

        void LateUpdate()
        {
            if (target == null) return;
            Vector2 hero = target.transform.position;
            Vector2 lead = Vector2.ClampMagnitude((target.AimWorldPoint - hero) * aimLead, maxLead);
            Vector3 goal = new Vector3(hero.x + lead.x, hero.y + lead.y, transform.position.z);
            var basePos = transform.position - _shakeOffset;
            basePos = Vector3.SmoothDamp(basePos, goal, ref _velocity, smoothTime);
            _shakeOffset = Vector3.zero;
            if (_shakeLeft > 0f && Time.timeScale > 0f)
            {
                _shakeLeft -= Time.unscaledDeltaTime;
                float k = _shakeTotal > 0f ? Mathf.Clamp01(_shakeLeft / _shakeTotal) : 0f;
                _shakeOffset = (Vector3)(Random.insideUnitCircle * _shakeAmp * k);
            }
            transform.position = basePos + _shakeOffset;
        }
    }
}
