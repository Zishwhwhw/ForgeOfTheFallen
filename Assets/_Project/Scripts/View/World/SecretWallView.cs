using System;
using System.Collections.Generic;
using UnityEngine;

namespace FotF.View.World
{
    /// <summary>
    /// Секретная стена (GDD §8: секрет за стеной, ломается бомбой, п.27). Выглядит как стена с еле заметной трещиной;
    /// бомба в радиусе ломает её: выключает коллайдер/спрайт, включает проход и сообщает RunDirector.
    /// </summary>
    public sealed class SecretWallView : MonoBehaviour
    {
        static readonly List<SecretWallView> All = new List<SecretWallView>();

        [SerializeField] Collider2D wallCollider;
        [SerializeField] SpriteRenderer wallSprite;
        [Tooltip("Что включить после пролома (проход, обломки)")]
        [SerializeField] GameObject openedVisual;

        /// <summary>Id комнаты-секрета за стеной (ставит RunBuilder).</summary>
        public int SecretRoomId { get; set; } = -1;
        public bool Broken { get; private set; }
        public static event Action<SecretWallView> WallBroken;

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public void Break()
        {
            if (Broken) return;
            Broken = true;
            if (wallCollider) wallCollider.enabled = false;
            if (wallSprite) wallSprite.enabled = false;
            if (openedVisual) openedVisual.SetActive(true);
            WallBroken?.Invoke(this);
        }

        public static void BreakAround(Vector2 at, float radius)
        {
            foreach (var w in All.ToArray())
            {
                if (w.Broken) continue;
                var c = w.wallCollider;
                Vector2 closest = c ? c.ClosestPoint(at) : (Vector2)w.transform.position;
                if (Vector2.Distance(closest, at) <= radius) w.Break();
            }
        }
    }
}
