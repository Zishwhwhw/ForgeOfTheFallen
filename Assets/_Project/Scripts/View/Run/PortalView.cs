using System;
using FotF.View.Heroes;
using FotF.View.World;
using UnityEngine;

namespace FotF.View.Run
{
    /// <summary>Портал на следующий этаж (GDD §3.1, п.163): появляется в последней зачищенной боевой комнате.</summary>
    public sealed class PortalView : MonoBehaviour, IInteractable
    {
        public event Action Used;
        bool _used;
        public bool CanInteract => !_used;
        public string Prompt => "E — в портал";
        public Vector3 Position => transform.position;
        public void Interact(HeroController hero) { if (_used) return; _used = true; Used?.Invoke(); }
    }
}
