using UnityEngine;

namespace FotF.View.Combat
{
    /// <summary>
    /// Микропауза на убийстве и тяжёлых ударах (GDD §10.2: 20–30 мс). Объект кладётся в сцену в редакторе.
    /// </summary>
    public sealed class HitStop : MonoBehaviour
    {
        [Tooltip("Множитель поверх настройки «Сила ощущений» (GDD §10.2: слайдер 0/1/2 → 0 / 0.5 / 1)")]
        [SerializeField, Range(0f, 2f)] float strength = 1f;

        /// <summary>Пауза меню: микропаузы не трогают Time.timeScale.</summary>
        public static bool Paused { get; set; }

        static HitStop _instance;
        float _realTimeLeft;

        void Awake() { _instance = this; }
        void OnDestroy() { if (_instance == this) { _instance = null; Time.timeScale = 1f; } }

        public static void Request(float seconds)
        {
            if (_instance == null || Paused) return;
            float k = _instance.strength * GameFeel.Strength;
            if (k <= 0f || seconds <= 0f) return;
            _instance._realTimeLeft = Mathf.Max(_instance._realTimeLeft, seconds * k);
            Time.timeScale = 0f;
        }

        /// <summary>Сбросить текущую микропаузу (открылось меню паузы).</summary>
        public static void Cancel()
        {
            if (_instance == null || _instance._realTimeLeft <= 0f) return;
            _instance._realTimeLeft = 0f;
            Time.timeScale = 1f;
        }

        void Update()
        {
            if (_realTimeLeft <= 0f) return;
            _realTimeLeft -= Time.unscaledDeltaTime;
            if (_realTimeLeft <= 0f && !Paused) Time.timeScale = 1f;
        }
    }
}
