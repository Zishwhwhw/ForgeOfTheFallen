using FotF.Data;
using TMPro;
using UnityEngine;

namespace FotF.View.World
{
    /// <summary>
    /// Место героя в убежище (GDD §4.3): герой сидит, пока не выбран; рядом его манекен для живой примерки.
    /// Подошёл → E: разговор, затем выбор. Неоткрытый — силуэт с ценой.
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
        [Tooltip("Где герой встаёт при примерке и выборе (по умолчанию — сам объект)")]
        [SerializeField] Transform seat;
        [Tooltip("Манекен для живой примерки")]
        [SerializeField] Transform demoTarget;

        public HeroDefinition Hero => hero;
        public ServicePointView Point => GetComponent<ServicePointView>();
        public Transform Seat => seat ? seat : transform;
        public Transform DemoTarget => demoTarget;

        /// <summary>Сидит на месте (фигура видна) или встал (примерка / выбран — вместо фигуры живой герой).</summary>
        public void SetSitting(bool sitting)
        {
            if (figure) figure.enabled = sitting;
            if (label) label.enabled = sitting;
        }

        public void Show(bool unlocked, bool selected, string text)
        {
            if (figure) figure.color = unlocked ? Color.white : silhouette;
            if (label) label.text = text;
            if (selectedMark) selectedMark.SetActive(selected);
        }
    }
}
