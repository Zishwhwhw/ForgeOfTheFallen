using System;
using FotF.Logic.Loot;
using FotF.View.Combat;
using FotF.View.Heroes;
using TMPro;
using UnityEngine;
using FotF.Utils.Localization;

namespace FotF.View.World
{
    /// <summary>
    /// Торговец (GDD §7.10): прилавок (точки товаров), скупка оружия из рук. Удар по торговцу — он становится враждебным
    /// (RunDirector запускает бой с мини-боссом).
    /// </summary>
    public sealed class MerchantView : MonoBehaviour, IDamageable
    {
        public ServicePointView[] slots = Array.Empty<ServicePointView>();
        public ServicePointView sellCounter;
        [SerializeField] SpriteRenderer body;
        [SerializeField] TextMeshPro speech;

        public Team Team => Team.Enemy;
        public bool Hostile { get; private set; }
        public event Action<MerchantView> Attacked;
        /// <summary>Решает, что значит удар (RunDirector → MerchantService.Hit). Нет судьи — враждебен с первого удара.</summary>
        public Func<MerchantService.HitResult> Judge { get; set; }
        int _warnings;

        public void TakeHit(in HitInfo hit)
        {
            if (Hostile || hit.Source != Team.Player) return;
            var r = Judge != null ? Judge() : MerchantService.HitResult.Angered;
            if (r == MerchantService.HitResult.Ignored) return;
            if (r == MerchantService.HitResult.Warning) { _warnings++; Say(Loc.T(_warnings == 1 ? "merchant.warn1" : "merchant.warn2")); return; }
            Hostile = true;
            foreach (var s in slots) if (s) s.Enabled = false;
            if (sellCounter) sellCounter.Enabled = false;
            Say(Loc.T("merchant.angry"));
            if (body) body.enabled = false;
            Attacked?.Invoke(this);
        }

        public void Say(string text) { if (speech) { speech.text = text; CancelInvoke(nameof(ClearSpeech)); Invoke(nameof(ClearSpeech), 3f); } }
        void ClearSpeech() { if (speech) speech.text = ""; }
    }
}
