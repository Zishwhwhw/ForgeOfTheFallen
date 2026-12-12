using FotF.State;

namespace FotF.Logic.Enemies
{
    /// <summary>
    /// Касание врага ранит героя (решение владельца 13.12: все враги). Атака-касание (пикирование, выпад, таран) бьёт уроном атаки,
    /// обычное касание — базовым (constants.json contact). Мёртвые, замаскированный мимик и спящая статуя не ранят.
    /// </summary>
    public static class ContactDamage
    {
        public static int Amount(EnemyPhase phase, bool attackContact, int attackDamage, int baseDamage)
        {
            if (phase == EnemyPhase.Dead || phase == EnemyPhase.Disguised || phase == EnemyPhase.Statue) return 0;
            return attackContact ? attackDamage : baseDamage;
        }
    }
}
