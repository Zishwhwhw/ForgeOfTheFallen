using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace FotF.View.World
{
    /// <summary>Мерцание тёплого света (костры и фонари убежища): шум Перлина по яркости и радиусу. Числа — в Inspector.</summary>
    [RequireComponent(typeof(Light2D))]
    public sealed class LightFlicker : MonoBehaviour
    {
        [Tooltip("Размах яркости, доля от исходной")] [Range(0f, 1f)] public float intensityJitter = 0.18f;
        [Tooltip("Размах радиуса, доля от исходного")] [Range(0f, 1f)] public float radiusJitter = 0.06f;
        [Tooltip("Скорость, колебаний в секунду")] public float speed = 3.5f;

        Light2D _light;
        float _baseIntensity, _baseRadius, _seed;

        void Awake()
        {
            _light = GetComponent<Light2D>();
            _baseIntensity = _light.intensity;
            _baseRadius = _light.pointLightOuterRadius;
            _seed = Random.value * 100f;
        }

        void Update()
        {
            float n = Mathf.PerlinNoise(_seed, Time.time * speed) * 2f - 1f;
            _light.intensity = _baseIntensity * (1f + n * intensityJitter);
            _light.pointLightOuterRadius = _baseRadius * (1f + n * radiusJitter);
        }
    }
}
