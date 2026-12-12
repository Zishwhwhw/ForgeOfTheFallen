using FotF.Data;
using TMPro;
using UnityEngine;

namespace FotF.View.World
{
    /// <summary>
    /// Герой в зале убежища (GDD §4.3): подошёл → E. Неоткрытый — силуэт с ценой.
    /// Взаимодействие — ServicePointView на том же объекте (подсказку и действие ставит HubDirector).
    /// </summary>
    [RequireComponent(typeof(ServicePointView))]
    public sealed class HeroPedestalView : MonoBehaviour
    {
        [SerializeField] HeroDefinition hero;
        [SerializeField] SpriteRenderer figure;
        [SerializeField] TextMeshPro label;
        [Tooltip("Цвет силуэта неоткрытого героя")]
        [SerializeField] Color silhouette = new Color(0.08f, 0.08f, 0.12f, 0.9f);
        [Tooltip("Отметка выбранного героя (свет, кольцо под ногами)")]
        [SerializeField] GameObject selectedMark;

        public HeroDefinition Hero => hero;
        public ServicePointView Point => GetComponent<ServicePointView>();

        public void Show(bool unlocked, bool selected, string text)
        {
            if (figure) figure.color = unlocked ? Color.white : silhouette;
            if (label) label.text = text;
            if (selectedMark) selectedMark.SetActive(selected);
        }
    }
}
