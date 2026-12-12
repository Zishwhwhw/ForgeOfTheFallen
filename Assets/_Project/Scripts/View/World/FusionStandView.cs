using TMPro;
using UnityEngine;

namespace FotF.View.World
{
    /// <summary>
    /// Стенд полигона сплавов (GDD §9.1, п.168): листать увиденное оружие и гибриды из дневника, E — взять на пол.
    /// Три точки взаимодействия (назад / взять / вперёд) — ServicePointView, логику ставит HubDirector.
    /// </summary>
    public sealed class FusionStandView : MonoBehaviour
    {
        public ServicePointView prev, take, next;
        [SerializeField] TextMeshPro label;
        [SerializeField] SpriteRenderer preview;
        [Tooltip("Куда падает взятое оружие")]
        public Transform dropPoint;

        public void Show(string text, Sprite icon)
        {
            if (label) label.text = text;
            if (preview) { preview.sprite = icon; preview.enabled = icon != null; }
        }
    }
}
