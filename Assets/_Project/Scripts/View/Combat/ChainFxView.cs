using UnityEngine;

namespace FotF.View.Combat
{
    /// <summary>Цепная молния: ломаная LineRenderer по целям, гаснет быстро.</summary>
    [RequireComponent(typeof(LineRenderer))]
    public sealed class ChainFxView : MonoBehaviour
    {
        [SerializeField] float lifetime = 0.15f;

        public void Play(Vector2[] points)
        {
            var line = GetComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = points.Length;
            for (int i = 0; i < points.Length; i++) line.SetPosition(i, points[i]);
            Destroy(gameObject, lifetime);
        }
    }
}
