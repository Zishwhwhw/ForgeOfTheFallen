# Конфиги

Сгенерировано `Tools/data/gen_design_docs.py` из `Tools/data/balance_schema.json` и `Assets/_Project/Data/Balance/*.json`. Руками не править.

Путь данных: JSON баланса → импорт (меню **FotF/Данные/Импорт баланса**, авто при изменении JSON) → ScriptableObject → игра. Значения правит агент по словам владельца; **структуру** (новые поля и виды) — только после ревью владельца (AGENTS.md, правило 1).

## Перечисления

- **Rarity**: Common, Rare, Epic, Legendary, Franken
- **Element**: Physical, Fire, Ice, Lightning, Poison, Rust, Dark, Holy, Blood
- **AttackType**: Melee, Projectile
- **WeaponFamily**: Sword, Sledgehammer, Pistol, Shotgun, Rifle, Bow, Crossbow, Staff
- **HoldType**: OneHandMelee, TwoHandHeavy, Pistol, TwoHandGun, Staff, Bow
- **SizeClass**: S, M, L
- **EnemyTier**: Normal, Elite, MiniBoss
- **Stacking**: None, RefreshTimer, Accumulate
- **AttackShape**: Circle, Ring, Fan, Line
- **EncounterPool**: Combat, Elite, MiniBoss

## weapon — `weapons.json` → `WeaponDefinition`

| Поле | Тип |
|---|---|
| id | id |
| nameKey | string |
| displayName | string |
| family | enum WeaponFamily |
| rarity | enum Rarity |
| element | enum Element |
| attackType | enum AttackType |
| damage | int ≥0 |
| critChance | число ≥0 ≤1 |
| attacksPerSecond | число ≥0 (калибровать: null) |
| manaCost | int ≥0 |
| projectilesPerShot | int ≥1 |
| spreadDegrees | число ≥0 (калибровать: null) |
| projectileSpeed | число ≥0 (калибровать: null) |
| projectileLifetime | число ≥0 (калибровать: null) |
| stunSeconds | число ≥0 |
| meleeRadius | число ≥0 (калибровать: null) |
| meleeArcDegrees | число ≥0 (калибровать: null) |
| cutsProjectiles | bool |
| statusChance | число ≥0 ≤1 (калибровать: null) |
| holdType | enum HoldType |
| sizeClass | enum SizeClass |
| special | object (null = нет) |

Записи (13): `weapon.eternal_sword`, `weapon.duelist_sabre`, `weapon.sledgehammer`, `weapon.nailgun`, `weapon.sawed_off`, `weapon.rattler`, `weapon.hunting_bow`, `weapon.repeating_crossbow`, `weapon.spark_staff`, `weapon.ember_staff`, `weapon.frost_staff`, `weapon.storm_staff`, `weapon.golem_fist`
Есть черновые числа (✏️, см. [[drafts-review]]): `weapon.rattler`, `weapon.hunting_bow`, `weapon.ember_staff`, `weapon.frost_staff`, `weapon.storm_staff`

## hero — `heroes.json` → `HeroDefinition`

| Поле | Тип |
|---|---|
| id | id |
| nameKey | string |
| maxHp | int ≥1 |
| maxArmor | int ≥0 |
| maxMana | int ≥0 |
| armorRegenDelay | число ≥0 (калибровать: null) |
| armorRegenPerSecond | число ≥0 (калибровать: null) |
| moveSpeed | число ≥0 (калибровать: null) |
| dashCharges | int ≥1 |
| dashCooldown | число ≥0 (калибровать: null) |
| dashDuration | число ≥0 (калибровать: null) |
| dashDistance | число ≥0 (калибровать: null) |
| dashInvulnerability | число ≥0 (калибровать: null) |
| ultimateCooldown | число ≥0 (калибровать: null) |
| startWeapon | ссылка → weapon |
| unlockedFromStart | bool |

Записи (2): `hero.knight`, `hero.mage`

## enemy — `enemies.json` → `EnemyDefinition`

| Поле | Тип |
|---|---|
| id | id |
| nameKey | string |
| tier | enum EnemyTier |
| maxHp | int ≥1 |
| attackDamage | int ≥0 (калибровать: null) |
| windupSeconds | число ≥0 (калибровать: null) |
| moveSpeed | число ≥0 (калибровать: null) |
| attackRange | число ≥0 (калибровать: null) |
| strikeRadius | число ≥0 (калибровать: null) |
| strikeArcDegrees | число ≥0 (калибровать: null) |
| recoverSeconds | число ≥0 (калибровать: null) |
| aggroRange | число ≥0 (калибровать: null) |
| goldMin | int ≥0 |
| goldMax | int ≥0 |
| special | object (null = нет) |
| parents | список ссылка → enemy |

Записи (14): `enemy.skeleton_swordsman`, `enemy.skeleton_archer`, `enemy.skeleton_shieldbearer`, `enemy.rat`, `enemy.bat`, `enemy.slime`, `enemy.cultist`, `enemy.mimic`, `enemy.gargoyle`, `enemy.chimera_rat_bat`, `enemy.chimera_shield_gargoyle`, `enemy.chimera_archer_cultist`, `enemy.captain_of_the_guard`, `enemy.golem_shield`
Есть черновые числа (✏️, см. [[drafts-review]]): `enemy.skeleton_archer`, `enemy.skeleton_shieldbearer`, `enemy.rat`, `enemy.bat`, `enemy.slime`, `enemy.cultist`, `enemy.mimic`, `enemy.gargoyle`, `enemy.chimera_rat_bat`, `enemy.chimera_shield_gargoyle`, `enemy.chimera_archer_cultist`, `enemy.captain_of_the_guard`

## boss — `bosses.json` → `BossDefinition`

| Поле | Тип |
|---|---|
| id | id |
| nameKey | string |
| maxHp | int ≥1 |
| rageAtHpFraction | число ≥0 ≤1 |
| rageSpeedMultiplier | число ≥0 |
| phases | список объектов |
| reward | object |

Записи (1): `boss.armor_golem`
Есть черновые числа (✏️, см. [[drafts-review]]): `boss.armor_golem`

## passive — `passives.json` → `PassiveDefinition`

| Поле | Тип |
|---|---|
| id | id |
| nameKey | string |
| displayName | string |
| effect | string |
| values | map |

Записи (15): `passive.second_dash`, `passive.reflecting_blade`, `passive.stray_bullet`, `passive.piercing_tip`, `passive.bounce`, `passive.fireproof`, `passive.thrift`, `passive.dash_shadow`, `passive.chain_reaction`, `passive.magnet`, `passive.iron_vow`, `passive.glass_cannon`, `passive.greed`, `passive.berserk`, `passive.double_holster`

## status — `statuses.json` → `StatusDefinition`

| Поле | Тип |
|---|---|
| id | id |
| element | enum Element |
| tickDamage | число ≥0 (калибровать: null, необязательно) |
| tickSeconds | число ≥0 (калибровать: null, необязательно) |
| durationSeconds | число ≥0 (калибровать: null, необязательно) |
| slowFraction | число ≥0 ≤1 (калибровать: null, необязательно) |
| stunSeconds | число ≥0 (калибровать: null, необязательно) |
| stacking | enum Stacking |
| maxStacks | int ≥1 |
| freezeAtStacks | int ≥1 (необязательно) |
| freezeSeconds | число ≥0 (калибровать: null, необязательно) |
| bossResist | число ≥0 ≤1 (калибровать: null) |

Записи (4): `status.burn`, `status.cold`, `status.shock`, `status.poison`
Есть черновые числа (✏️, см. [[drafts-review]]): `status.burn`, `status.cold`, `status.shock`, `status.poison`

## curse — `curses.json` → `CurseDefinition`

| Поле | Тип |
|---|---|
| id | id |
| nameKey | string |
| displayName | string |
| bonus | object |
| penalty | object |

Записи (4): `curse.blood`, `curse.greed`, `curse.darkness`, `curse.haste`
Есть черновые числа (✏️, см. [[drafts-review]]): `curse.darkness`

## item — `consumables.json` → `ConsumableDefinition`

| Поле | Тип |
|---|---|
| id | id |
| nameKey | string |
| heal | int ≥0 |
| mana | int ≥0 |
| price | int ≥0 (калибровать: null) |
| areaDamage | int ≥0 (необязательно) |
| breaksSecretWalls | bool (необязательно) |
| fuseSeconds | число ≥0 (необязательно) |
| radius | число ≥0 (необязательно) |

Записи (6): `item.potion_hp_small`, `item.potion_hp_big`, `item.potion_mana`, `item.potion_mixed`, `item.bomb`, `item.chest_heart`

## constants — `constants.json` → `BalanceConstants`

| Поле | Тип |
|---|---|
| id | id |
| critChance | число ≥0 ≤1 |
| critMultiplier | число ≥0 |
| weaponPrice | map |
| weaponSellbackFraction | число ≥0 ≤1 |
| gold | map |
| chestLoot | map |
| healing | map |
| miniBossRoomChance | число ≥0 ≤1 |
| corpseLimitPerFloor | int ≥0 |
| passiveChoicesPerFloor | int ≥0 |
| drops | map |
| merchant | map |

Записи (1): `constants.slice`

## fusion — `fusion.json` → `FusionRulesDefinition`

| Поле | Тип |
|---|---|
| id | id |
| dominantWeight | число ≥0.5 ≤1 |
| jackpotChance | число ≥0 ≤0.1 |
| floorOfBestParent | число ≥0 ≤1 |
| ritualSeconds | число ≥0 |
| reforgeLimit | int ≥0 |
| reforgePrice | int ≥0 (калибровать: null) |

Записи (1): `fusion.rules`

## encounter — `encounters.json` → `EncounterDefinition`

| Поле | Тип |
|---|---|
| id | id |
| delayBetweenWaves | число ≥0 |
| waves | список объектов |
| pool | enum EncounterPool |
| minFloor | int ≥1 |
| maxFloor | int ≥1 |

Записи (13): `encounter.greybox`, `encounter.castle_swords_rats`, `encounter.castle_archers`, `encounter.castle_bats`, `encounter.castle_slimes`, `encounter.castle_shields`, `encounter.castle_cult`, `encounter.castle_gargoyle`, `encounter.castle_mimic`, `encounter.elite_rat_bat`, `encounter.elite_shield_gargoyle`, `encounter.elite_archer_cultist`, `encounter.miniboss_captain`

## gamefeel — `gamefeel.json` → `GameFeelDefinition`

| Поле | Тип |
|---|---|
| id | id |
| enemyHitFlashSeconds | число ≥0 |
| killMicroPauseSeconds | число ≥0 |
| hitStopSeconds | число ≥0 (калибровать: null) |
| death | map |

Записи (1): `gamefeel.default`
Есть черновые числа (✏️, см. [[drafts-review]]): `gamefeel.default`

## floor — `floors.json` → `FloorDefinition`

| Поле | Тип |
|---|---|
| id | id |
| floorsPerBiome | int ≥1 |
| combatRoomsMin | int ≥1 |
| combatRoomsMax | int ≥1 |
| forgeChance | число ≥0 ≤1 (калибровать: null) |
| merchantChance | число ≥0 ≤1 (калибровать: null) |
| fountainChance | число ≥0 ≤1 (калибровать: null) |
| shrineChance | число ≥0 ≤1 (калибровать: null) |
| cageChance | число ≥0 ≤1 (калибровать: null) |
| secretChance | число ≥0 ≤1 (калибровать: null) |
| eliteChance | число ≥0 ≤1 (калибровать: null) |
| chestRoomChance | число ≥0 ≤1 (калибровать: null) |
| maxBranches | int ≥0 |

Записи (1): `floor.castle`

## helper — `helpers.json` → `HelperDefinition`

| Поле | Тип |
|---|---|
| id | id |
| nameKey | string |
| displayName | string |
| maxHp | int ≥1 |
| weaponId | ссылка → weapon |
| damageMultiplier | число ≥0 (калибровать: null) |
| followMin | число ≥0 (калибровать: null) |
| followMax | число ≥0 (калибровать: null) |
| teleportDistance | число ≥0 (калибровать: null) |
| attackRange | число ≥0 (калибровать: null) |
| moveSpeed | число ≥0 (калибровать: null) |
| cageHp | int ≥1 |

Записи (1): `helper.squire`
Есть черновые числа (✏️, см. [[drafts-review]]): `helper.squire`
