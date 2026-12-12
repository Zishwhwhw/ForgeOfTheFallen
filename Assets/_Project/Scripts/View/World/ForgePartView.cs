using FotF.View.Heroes;
using UnityEngine;
using FotF.Utils.Localization;

namespace FotF.View.World
{
    /// <summary>Часть кузницы, с которой герой взаимодействует клавишей E: плита A, плита B или рычаг.</summary>
    public sealed class ForgePartView : MonoBehaviour, IInteractable
    {
        public enum Part { PlateA, PlateB, Lever }
        [SerializeField] ForgeView forge;
        [SerializeField] Part part;

        public bool CanInteract => forge != null && (part == Part.Lever || !forge.Busy);
        public Vector3 Position => transform.position;
        public string Prompt => part switch
        {
            Part.Lever => Loc.T(forge.Busy ? "prompt.forge_skip" : "prompt.forge_lever"),
            Part.PlateA => Loc.T(forge.OnA == null ? "prompt.forge_put" : "prompt.forge_take"),
            _ => Loc.T(forge.OnB == null ? "prompt.forge_put" : "prompt.forge_take"),
        };

        public void Interact(HeroController hero)
        {
            if (part == Part.Lever) forge.PullLever(hero);
            else forge.UsePlate(part == Part.PlateA, hero);
        }
    }
}
