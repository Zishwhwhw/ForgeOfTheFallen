using FotF.Data;
using FotF.View.Cameras;
using FotF.View.Run;
using UnityEngine;

namespace FotF.View.Combat
{
    /// <summary>
    /// Game feel по данным (gamefeel.json) и настройкам игрока (GDD §10.2): слайдер силы ощущений 0/1/2 масштабирует
    /// микропаузы и тряску (0 — выкл, 1 — половина, 2 — полностью), тряска отключается отдельно.
    /// </summary>
    public static class GameFeel
    {
        static GameFeelSettings Data => CombatContext.Current && CombatContext.Current.Database ? CombatContext.Current.Database.gameFeel : null;

        /// <summary>Множитель силы ощущений из настроек: 0 / 0.5 / 1.</summary>
        public static float Strength => Mathf.Clamp(GameSession.Settings.GameFeel, 0, 2) * 0.5f;

        /// <summary>Микропауза на убийстве любым оружием (GDD §10.2: 20–30 мс).</summary>
        public static void KillPause() => HitStop.Request(Data ? Data.killMicroPauseSeconds : 0.025f);

        /// <summary>Hit-stop кувалды и критов в ближнем бою.</summary>
        public static void HeavyHit() => HitStop.Request(Data ? Data.hitStopSeconds : 0.06f);

        /// <summary>Слабая тряска; scale — во сколько раз сильнее базовой (взрыв, удар босса).</summary>
        public static void Shake(float scale = 1f)
        {
            if (!GameSession.Settings.ScreenShake) return;
            var d = Data;
            AimCameraFollow.Shake((d ? d.shakeAmplitude : 0.08f) * scale * Strength, d ? d.shakeSeconds : 0.15f);
        }
    }
}
