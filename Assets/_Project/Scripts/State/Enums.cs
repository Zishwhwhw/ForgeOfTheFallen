namespace FotF.Data
{
    /// <summary>Редкость оружия (GDD §5.2). Franken — только сплавы.</summary>
    public enum Rarity { Common, Rare, Epic, Legendary, Franken }

    /// <summary>Стихии (GDD §5.4). В срезе используются Fire, Ice, Lightning, Poison.</summary>
    public enum Element { Physical, Fire, Ice, Lightning, Poison, Rust, Dark, Holy, Blood }

    /// <summary>Тип атаки оружия.</summary>
    public enum AttackType { Melee, Projectile }

    /// <summary>Семейство оружия (GDD §7.1).</summary>
    public enum WeaponFamily { Sword, Sledgehammer, Pistol, Shotgun, Rifle, Bow, Crossbow, Staff }

    /// <summary>Тип хвата (Art Bible §5.1).</summary>
    public enum HoldType { OneHandMelee, TwoHandHeavy, Pistol, TwoHandGun, Staff, Bow }

    /// <summary>Класс размера оружия (Art Bible §5.1): S ≤1/3, M ≤3/4, L ≤ роста героя.</summary>
    public enum SizeClass { S, M, L }

    public enum EnemyTier { Normal, Elite, MiniBoss }

    /// <summary>Как статус ведёт себя при повторном наложении (GDD §7.3).</summary>
    public enum Stacking { None, RefreshTimer, Accumulate }

    /// <summary>Форма атаки/телеграфа (красные зоны на полу, GDD п.86).</summary>
    public enum AttackShape { Circle, Ring, Fan, Line }

    /// <summary>Нестандартные механики оружия (поле special в weapons.json).</summary>
    public enum SpecialType { None, Knockback, Overheat, Charge, Burst, Explosion, Homing, ChainLightning, Shockwave }
}
