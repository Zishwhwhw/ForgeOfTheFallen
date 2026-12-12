using FotF.View.Combat;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace FotF.View.Heroes
{
    /// <summary>
    /// Свет вокруг героя (URP 2D Light, GDD §10.1: тёмные комнаты + тёплые источники). Радиус × множитель проклятия
    /// «Сделка тьмы» (GDD §7.8: радиус света вокруг героя меньше). Базовый радиус — в префабе (раскладка света, не баланс).
    /// </summary>
    public sealed class HeroLightView : MonoBehaviour
    {
        [SerializeField] Light2D heroLight;
        [SerializeField] float baseOuterRadius = 6f;
        [SerializeField] float smoothing = 4f;

        void Update()
        {
            if (!heroLight) return;
            var mods = CombatContext.ModsOrDefault;
            float target = baseOuterRadius * (mods != null ? mods.LightRadiusMultiplier : 1f);
            heroLight.pointLightOuterRadius = Mathf.Lerp(heroLight.pointLightOuterRadius, target, 1f - Mathf.Exp(-smoothing * Time.deltaTime));
        }
    }
}
