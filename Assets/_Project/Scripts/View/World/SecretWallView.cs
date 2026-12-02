using UnityEngine;

namespace FotF.View.World
{
    /// <summary>Стена с трещиной перед секретной комнатой (GDD п.27): ломается только бомбой.</summary>
    public sealed class SecretWallView : MonoBehaviour
    {
        [SerializeField] Collider2D blocker;
        [SerializeField] SpriteRenderer visual;

        public bool Broken { get; private set; }

        public void Break()
        {
            if (Broken) return;
            Broken = true;
            if (blocker) blocker.enabled = false;
            if (visual) visual.enabled = false;
            var hud = FindAnyObjectByType<UI.HeroHudView>();
            if (hud) hud.ShowAnnouncement("Секрет!");
        }
    }
}
