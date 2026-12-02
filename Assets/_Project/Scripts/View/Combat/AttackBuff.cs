namespace FotF.View.Combat
{
    /// <summary>Баффы пассивок на одну атаку (Docs/design/Пассивки.md): множитель урона, крит, пробитие, рикошет, отражение.</summary>
    public struct AttackBuff
    {
        public float DamageMultiplier;
        public bool ForceCrit;
        public int ExtraPierce;
        public int Bounces;
        public bool ReflectProjectiles;

        public static readonly AttackBuff None = new AttackBuff { DamageMultiplier = 1f };
    }
}
