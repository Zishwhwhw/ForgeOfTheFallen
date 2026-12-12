using FotF.Data;
using FotF.Logic.Enemies;
using UnityEngine;

namespace FotF.View.Enemies
{
    /// <summary>
    /// Красная зона атаки на полу (GDD п.86): круг, кольцо, сектор или линия; заливка растёт по ходу замаха.
    /// Спрайты зон — в префабе (по одному SpriteRenderer на форму); формы масштабируются под радиус/длину.
    /// </summary>
    public sealed class TelegraphView : MonoBehaviour
    {
        [SerializeField] SpriteRenderer circle;
        [SerializeField] SpriteRenderer ring;
        [Tooltip("Сектор 90° (спрайт смотрит вправо); для других углов — масштаб по Y")]
        [SerializeField] SpriteRenderer fan;
        [Tooltip("Полоса 1×1 с опорой слева, смотрит вправо")]
        [SerializeField] SpriteRenderer line;
        [SerializeField] Color startColor = new Color(1f, 0f, 0.27f, 0.15f);
        [SerializeField] Color endColor = new Color(1f, 0f, 0.27f, 0.55f);

        public void Show(in Telegraph t)
        {
            Set(circle, t.Active && t.Shape == AttackShape.Circle);
            Set(ring, t.Active && t.Shape == AttackShape.Ring);
            Set(fan, t.Active && t.Shape == AttackShape.Fan);
            Set(line, t.Active && t.Shape == AttackShape.Line);
            if (!t.Active) return;
            transform.rotation = Quaternion.Euler(0, 0, t.AngleDeg);
            var c = Color.Lerp(startColor, endColor, t.Progress);
            switch (t.Shape)
            {
                case AttackShape.Circle: Shape(circle, Vector3.one * t.Radius * 2f, c); break;
                case AttackShape.Ring: Shape(ring, Vector3.one * t.Radius * 2f, c); break;
                case AttackShape.Fan: Shape(fan, new Vector3(t.Radius, t.Radius * Mathf.Clamp(t.ArcDeg / 90f, 0.2f, 4f), 1f), c); break;
                case AttackShape.Line: Shape(line, new Vector3(t.Length, Mathf.Max(0.3f, t.Radius) * 2f, 1f), c); break;
            }
        }

        static void Set(SpriteRenderer r, bool on) { if (r) r.enabled = on; }
        static void Shape(SpriteRenderer r, Vector3 scale, Color c) { if (!r) return; r.transform.localScale = scale; r.color = c; }
    }
}
