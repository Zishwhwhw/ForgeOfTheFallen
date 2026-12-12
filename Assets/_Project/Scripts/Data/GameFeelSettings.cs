using System;
using UnityEngine;

namespace FotF.Data
{
    /// <summary>Game feel (GDD §10.2): вспышки, микропаузы, смерть врагов/босса.</summary>
    [CreateAssetMenu(menuName = "FotF/Data/Game Feel", fileName = "gamefeel_default")]
    public sealed class GameFeelSettings : ScriptableObject
    {
        [Serializable]
        public sealed class Death
        {
            public float flashSeconds = 0.15f, squashSeconds = 0.15f, squashScaleY = 0.2f, squashScaleX = 1.3f;
            [Range(0f, 1f)] public float corpseDarken = 0.5f;
            public float bossLieSeconds = 1.5f, bossDissolveSeconds = 1.0f;
        }

        public string id;
        public float enemyHitFlashSeconds = 0.05f;
        public float killMicroPauseSeconds = 0.025f;
        [Tooltip("Hit-stop кувалды и критов в ближнем бою, с (калибровать)")]
        public float hitStopSeconds = 0.06f;
        [Tooltip("Тряска камеры: амплитуда, юниты, и длительность, с (GDD §10.2: слабая и отключаемая; калибровать)")]
        public float shakeAmplitude = 0.08f;
        public float shakeSeconds = 0.15f;
        [Tooltip("Assist aim (GDD §5.5, опция доступности): конус доворота, градусы, и дальность, юниты (калибровать)")]
        public float assistAimDegrees = 16f;
        public float assistAimRange = 9f;
        public Death death = new Death();
    }
}
