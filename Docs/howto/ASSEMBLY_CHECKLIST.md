# Сборка среза в Unity после ветки `feature/slice-logic`

Код написан на Mac без Unity. Проверено: Logic — 97 EditMode-тестов через `Tools/logic-harness/run.sh`;
Data/View/Editor — компиляция против заглушек Unity API (`Tools/logic-harness/check-unity-code.sh`). **В Unity не запускалось.**
Порядок ниже — сверху вниз; после каждого блока — Play и Console. Ошибки присылать Claude целиком (текст Console + шаги).

## 0. Открыть проект
1. `git fetch && git checkout feature/slice-logic`, открыть в Unity 6000.6.7f1.
2. Пакет `com.unity.nuget.newtonsoft-json` 3.2.1 подтянется из `Packages/manifest.json`.
3. Дождаться компиляции. Если в Console ошибки компиляции — прислать все; дальше не идти.
4. Test Runner → EditMode → Run All. Ожидается: Logic зелёные; `BalanceSchemaTests` создаст ассеты (шаг 2 ниже сделает то же).

## 1. Слои и физика
- Слои уже есть: Walls=8, Hero=9, Enemy=10, Projectile=11.
- Добавить `EnemyFlying` (мышь, пикирование, прыжок химеры). Matrix: EnemyFlying **не** сталкивается с укрытиями. Если укрытия сейчас на `Walls` — вынести их в новый слой `Cover`; EnemyFlying ↔ Walls оставить.
- `CombatContext.enemyMask` = Enemy + EnemyFlying; `WeaponView.hittableMask` = Enemy + EnemyFlying + Projectile.

## 2. Баланс → ScriptableObject
- Меню **FotF → Данные → Импорт баланса**. В Console: `[Balance] импорт: создано N, обновлено M…`, ошибок 0.
- Созданы: `Data/<Weapons|Heroes|Enemies|Bosses|Passives|Statuses|Curses|Items|Constants|Floors|GameFeel>/*.asset` и `Data/game_database.asset`. Старые SO серой коробки (hero_knight, weapon_eternal_sword, weapon_nailgun, enemy_skeleton_swordsman, encounter_greybox, fusion_rules) обновлены по id, не продублированы.
- Дальше импорт срабатывает сам при сохранении любого `Balance/*.json`.
- Спрайты/иконки в SO импорт не трогает — назначить руками, когда будет арт.

## 3. Серая коробка должна жить (сцена GreyBox)
Изменились типы полей — ссылки в префабах слетят:
- `enemy_skeleton_swordsman`: поле `telegraph` теперь `TelegraphView`. На дочерний объект телеграфа добавить `TelegraphView`, в `fan` положить старый SpriteRenderer дуги (смотрит вправо), назначить в `telegraph`.
- В сцену добавить объект `CombatContext`: `database` = game_database, `damageNumberPrefab` = fx_damage_number, `enemyPrefabs` = [скелет], маски из п.1.
- `hero_knight`: `bombPrefab` — по желанию (п.4). Клавиша бомбы — **G** (новое действие `Bomb` в FotFControls).
- Play: ходьба, меч/гвоздомёт, Q, рывок, волны, сундук, кузница — как раньше. Новое: криты от «Тени рывка» и т.п. работают только при пассивках (в GreyBox их нет).

## 4. Префабы (из готовых — дублировать скелета/гвоздь)
| Префаб | Компоненты | Заметки |
|---|---|---|
| Враги ×13 (`enemy_<id>`) | Rigidbody2D (Dynamic, gravity 0, freeze rot), Collider2D (слой Enemy), `EnemyController` (+ definition), DirectionalSpriteAnimator, SpriteFlash, дочерний `TelegraphView` (circle/ring/fan/line) | Стрелкам (лучник, культист, гаргулья, химера лучник+культист, капитан не нужен) — `projectilePrefab` = proj_enemy_arrow; культисту — `LineRenderer` в `beam`; `sightBlockers` = Walls (+Cover) |
| proj_enemy_arrow | как proj_nail, `ProjectileView` | `wallMask` = Walls; слой Projectile |
| fx_explosion, fx_chain | `ExplosionFxView` (+ круг), `ChainFxView` (+ LineRenderer) | в CombatContext |
| pickup_gold, pickup_mana_orb, pickup_item | `GoldPickupView` / `ManaOrbView` / `ItemPickupView` + SpriteRenderer | коллайдер не нужен (подбор по дистанции) |
| bomb | `BombView` (`bomb` = item_bomb) + спрайт | в hero_knight → bombPrefab |
| boss_golem | Rigidbody2D, Collider2D (Enemy), `BossGolemController` (definition = boss_armor_golem), TelegraphView, projectile, shockwave, minion | |
| boss_shield_minion | `ShieldMinionController`, TelegraphView, Collider2D (Enemy) | |
| fx_shockwave | `ShockwaveView` + кольцо-спрайт (радиус 0.5 при scale 1) | |
| room_* (шаблоны комнат) | `RoomView` + Collider2D **isTrigger** на весь пол; 4 гнезда (side, anchor на краю по центру стороны, DoorView, глухая стена); spawnPoints, chestPoint, portalPoint | минимум: Start, Combat (Small/Medium/Large/Long), Elite, MiniBoss, Treasure, Forge (внутри prop_forge), Merchant, Fountain, Shrine, Secret, HelperCage, Landmark. Комната должна влезать в `cellSize` (28) минус коридор |
| room_forge | prop_forge внутри | перековка: второй раз дёрнуть рычаг, пока гибрид лежит у наковальни |
| room_merchant | `MerchantView` (Collider2D на слое Enemy — чтобы по нему можно было ударить), 7 `ServicePointView` в `slots` (2 оружия + 5 товаров), 1 в `sellCounter` | у каждой ServicePointView — Collider2D isTrigger + TextMeshPro label |
| room_fountain / room_shrine | `FountainView` (fullHeal, maxHp) / `ShrineView` (altar) — ServicePointView с триггером | |
| corridor | `CorridorView`: floor (SpriteRenderer, Tiled), wallLeft/wallRight (BoxCollider2D, Walls), дочерний `SecretWallView` (Collider2D на Walls + спрайт трещины, openedVisual) | |
| boss_arena | `BossArenaView` + trigger, heroEntry, boss_golem внутри, двери, rewardPoint | |
| portal | `PortalView` + Collider2D isTrigger + спрайт | |
| hero_mage | копия hero_knight с hero_mage (после импорта) | спрайт — заглушка; навыки/ульты не сделаны |

## 5. Сцены
- **Hub.unity**: Canvas + `HubDirector`: 2 HeroCard (hero_knight, hero_mage; Button + TMP label + Image), кнопка «Портал», тексты кристаллов/статистики/сообщений.
- **Run.unity**: `CombatContext` (всё из п.3 + все префабы врагов), `RunBuilder` (templates, corridor, bossArena, root), `RunDirector` (combat, builder, heroPrefabs [knight, mage], cameraFollow, hud, minimap, passiveChoice, summary, chest=prop_chest, portal, pickup_weapon, pickup_item), Main Camera + `AimCameraFollow` (target пустой). Canvas: HeroHudView (+ поля bombs/status/build/floor), MinimapView (grid + cellPrefab Image 16×16), PassiveChoiceView (панель, 3 кнопки, «Пропустить»), RunSummaryView (панель, «В убежище»).
- Build Settings: Hub (0), Run (1), GreyBox (2). Имена сцен — ровно `Hub` и `Run` (`GameSession`).

## 6. Плейтест — что проверить (формат багов: Сейчас → Должно быть → Шаги → Сцена/коммит)
1. Hub: Рыцарь выбран; Маг закрыт ценой (null в heroes.json → 100 по умолчанию SO); портал → Run.
2. Этаж: стартовая комната, мини-карта (туман, значки торговца/фонтана/мини-босса/святилища), коридоры, двери.
3. Бой: двери запираются, 2–3 волны, телеграфы (красные зоны), лучники стреляют, мышь пикирует, слизень делится 50 → 2×20 → 4×8, культист лечит лучом (шок/удар прерывает), щитоносец блокирует снаряды спереди (взрыв — нет), мимик в сундуке.
4. Лут: золото и сферы маны с врагов, сферы летят после зачистки, сундук: золото/зелье/оружие/бомба/сердце.
5. Оружие: обрез отбрасывает вблизи, посох углей взрывается, посох искр бьёт цепью, лук натягивается, арбалет очередью, перегрев автомата.
6. Статусы: горение, холод→заморозка, шок, яд на врагах и герое (HUD строка статусов).
7. Бомба (G): ломает секретную стену → тайный проход, мини-карта показывает секрет.
8. Сервисы: кузница + перековка + подсказка дневника на повторной паре; торговец (покупка, скидка, продажа, удар → Капитан); фонтан; святилище.
9. Портал в последней зачищенной комнате → выбор пассивки 1 из 3 → следующий этаж; после 4-го — арена Голема.
10. Голем: 3 фазы, щиты во 2-й, ударная волна (рывок сквозь), кольцо пуль, рывок ядра, ярость на 15%; награда, портал в убежище, итоги, кристаллы в Hub.
11. Смерть: панель итогов, «В убежище», кристаллы сохранены (`persistentDataPath/profile.json`).
