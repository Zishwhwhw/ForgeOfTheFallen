using FotF.Data;

namespace FotF.State
{
    /// <summary>Активные статусы существа (GDD §7.3). Реакций между статусами нет никогда (п.23).</summary>
    public sealed class StatusSet
    {
        // Горение: обновляет таймер
        public float BurnLeft, BurnTick;
        // Холод: копится до заморозки
        public int ColdStacks; public float ColdLeft, FrozenLeft;
        // Шок: оглушение
        public float ShockLeft;
        // Яд: до 5 стаков
        public int PoisonStacks; public float PoisonLeft, PoisonTick;

        public bool Burning => BurnLeft > 0f;
        public bool Frozen => FrozenLeft > 0f;
        public bool Shocked => ShockLeft > 0f;
        public bool Poisoned => PoisonStacks > 0 && PoisonLeft > 0f;
        public bool Chilled => ColdStacks > 0 && ColdLeft > 0f;
        /// <summary>Не может действовать (заморожен или оглушён шоком).</summary>
        public bool Incapacitated => Frozen || Shocked;
        public bool Any => Burning || Frozen || Shocked || Poisoned || Chilled;

        public bool Has(Element e)
        {
            switch (e)
            {
                case Element.Fire: return Burning;
                case Element.Ice: return Chilled || Frozen;
                case Element.Lightning: return Shocked;
                case Element.Poison: return Poisoned;
                default: return false;
            }
        }

        public void Clear()
        {
            BurnLeft = BurnTick = 0f; ColdStacks = 0; ColdLeft = FrozenLeft = 0f;
            ShockLeft = 0f; PoisonStacks = 0; PoisonLeft = PoisonTick = 0f;
        }
    }
}
