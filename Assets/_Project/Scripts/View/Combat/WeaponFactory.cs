using FotF.Data;
using FotF.State;

namespace FotF.View.Combat
{
    /// <summary>WeaponDefinition (данные) → WeaponInstance (состояние забега). Тонкая обёртка над DataBridge.</summary>
    public static class WeaponFactory
    {
        public static WeaponInstance Create(WeaponDefinition d) => Bridge.DataBridge.Weapon(d);
    }
}
