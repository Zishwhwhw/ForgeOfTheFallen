using FotF.View.World;
using UnityEngine;

namespace FotF.View.Run
{
    /// <summary>
    /// Коридор между гнёздами дверей двух соседних комнат: пол (Tiled-спрайт) и две стены вдоль, растягиваются по длине.
    /// У секретного ребра у входа стоит SecretWallView (ломается бомбой).
    /// </summary>
    public sealed class CorridorView : MonoBehaviour
    {
        [SerializeField] SpriteRenderer floor;
        [SerializeField] BoxCollider2D wallLeft, wallRight;
        [SerializeField] float width = 3f;
        [SerializeField] float wallThickness = 0.5f;
        [SerializeField] SecretWallView secretWall;

        public SecretWallView SecretWall => secretWall;

        /// <summary>Растянуть от a до b. secretRoomId ≥ 0 — вход закрыт секретной стеной со стороны a.</summary>
        public void Connect(Vector2 a, Vector2 b, int secretRoomId)
        {
            Vector2 d = b - a;
            float len = Mathf.Max(0.1f, d.magnitude);
            transform.position = (a + b) * 0.5f;
            transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            if (floor) { floor.drawMode = SpriteDrawMode.Tiled; floor.size = new Vector2(len, width); }
            float off = width * 0.5f + wallThickness * 0.5f;
            if (wallLeft) { wallLeft.size = new Vector2(len, wallThickness); wallLeft.transform.localPosition = new Vector3(0, off, 0); }
            if (wallRight) { wallRight.size = new Vector2(len, wallThickness); wallRight.transform.localPosition = new Vector3(0, -off, 0); }
            if (secretWall)
            {
                secretWall.gameObject.SetActive(secretRoomId >= 0);
                secretWall.SecretRoomId = secretRoomId;
                secretWall.transform.localPosition = new Vector3(-len * 0.5f + 0.5f, 0, 0);
            }
        }
    }
}
