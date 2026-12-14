using UnityEngine;

namespace FotF.Data
{
    /// <summary>Покадровый эффект (взрыв, искры, снаряд): кадры, скорость, повтор. Арт — PixelLab /vfx (Tools/art/gen_vfx.py).</summary>
    [CreateAssetMenu(menuName = "FotF/FX Animation", fileName = "fx_new")]
    public sealed class FxAnimation : ScriptableObject
    {
        public string id;
        public Sprite[] frames = System.Array.Empty<Sprite>();
        [Min(1f)] public float fps = 12f;
        [Tooltip("Повторять по кругу (снаряды, блеск); нет — проиграть раз и исчезнуть")]
        public bool loop;
        [Tooltip("Множитель размера на сцене")]
        public float scale = 1f;

        public float Duration => frames.Length / Mathf.Max(1f, fps);
        public Sprite Frame(float t) => frames.Length == 0 ? null
            : frames[loop ? (int)(t * fps) % frames.Length : Mathf.Min(frames.Length - 1, (int)(t * fps))];
    }
}
