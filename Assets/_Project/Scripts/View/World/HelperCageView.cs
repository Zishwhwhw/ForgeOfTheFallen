using FotF.Utils.Localization;
using FotF.View.Allies;
using FotF.View.Heroes;
using UnityEngine;

namespace FotF.View.World
{
    /// <summary>Клетка помощника (GDD §8.3): E — освободить → спутник до конца этажа (решение владельца 13.12). Лежит в префабе room_helper_cage.</summary>
    public sealed class HelperCageView : MonoBehaviour, IInteractable
    {
        [SerializeField] HelperView helperPrefab;
        [Tooltip("Закрытая клетка; выключается при освобождении")]
        [SerializeField] GameObject closedVisual;
        [SerializeField] GameObject openedVisual;

        bool _opened;

        public bool CanInteract => !_opened && helperPrefab;
        public string Prompt => _opened ? "" : Loc.T("prompt.helper_cage");
        public Vector3 Position => transform.position;

        void Start() { if (openedVisual) openedVisual.SetActive(false); }

        public void Interact(HeroController hero)
        {
            if (!CanInteract) return;
            _opened = true;
            if (closedVisual) closedVisual.SetActive(false);
            if (openedVisual) openedVisual.SetActive(true);
            var h = Instantiate(helperPrefab, transform.position, Quaternion.identity);
            h.Bind(hero);
            FotF.View.Audio.AudioDirector.Sfx("helper_free");
        }
    }
}
