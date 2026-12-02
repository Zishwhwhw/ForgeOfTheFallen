using FotF.Logic.Curses;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace FotF.View.Heroes
{
    /// <summary>
    /// Свет вокруг героя (Docs/design/Проклятия и святилище.md): Сделка тьмы уменьшает радиус этого света
    /// и общий свет сцены во столько же раз. Базовые радиус и яркость — на префабе.
    /// </summary>
    public sealed class HeroLightView : MonoBehaviour
    {
        [SerializeField] HeroController hero;
        [SerializeField] Light2D heroLight;

        Light2D _global;
        float _radius, _globalIntensity, _current = -1f;

        void Start()
        {
            if (heroLight) _radius = heroLight.pointLightOuterRadius;
            foreach (var l in FindObjectsByType<Light2D>(FindObjectsInactive.Exclude))
                if (l.lightType == Light2D.LightType.Global) { _global = l; _globalIntensity = l.intensity; break; }
        }

        void LateUpdate()
        {
            if (!hero) return;
            float m = CurseRules.LightRadiusMultiplier(hero.State);
            if (Mathf.Approximately(m, _current)) return;
            _current = m;
            if (heroLight) heroLight.pointLightOuterRadius = _radius * m;
            if (_global) _global.intensity = _globalIntensity * m;
        }
    }
}
