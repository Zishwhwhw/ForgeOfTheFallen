# Архивный план полного забега в 2D

Для первой версии 2.5D использовать [план ForgeArena](NEXT_SESSION_UNITY.md). Ниже сохранена последовательность для исходного проекта.

Код написан на Mac без Unity. Проверено: Logic — 97 EditMode-тестов через `Tools/logic-harness/run.sh`;
Data/View/Editor — компиляция против заглушек Unity API (`Tools/logic-harness/check-unity-code.sh`). **В Unity не запускалось.**
Порядок ниже — сверху вниз; после каждого блока — Play и Console. Для каждой ошибки сохранить полный отчёт (текст Console + шаги).

## 0. Открыть проект
1. `git fetch && git checkout feature/slice-logic`, открыть в Unity 6000.6.7f1.
2. Пакет `com.unity.nuget.newtonsoft-json` 3.2.1 подтянется из `Packages/manifest.json`.
3. Дождаться компиляции. Если в Console ошибки компиляции — прислать все; дальше не идти.
4. Test Runner → EditMode → Run All. Ожидается: Logic зелёные; `BalanceSchemaTests` создаст ассеты (шаг 2 ниже сделает то же).

## 1. Слои и физика
- Слои уже есть: Walls=8, Hero=9, Enemy=10, Projectile=11.
- Добавить `EnemyFlying` (мышь, пикирование, прыжок химеры) и `Cover` (разрушаемые укрытия/бочки, `DestructibleView`). Matrix: EnemyFlying **не** сталкивается с укрытиями. Если укрытия сейчас на `Walls` — вынести их в новый слой `Cover`; EnemyFlying ↔ Walls оставить.
- `CombatContext.enemyMask` = Enemy + EnemyFlying + Cover (по укрытиям бьют площадные атаки); `WeaponView.hittableMask` = Enemy + EnemyFlying + Projectile + Cover.
- Маг парит сквозь врагов: на время рывка `Rigidbody2D.excludeLayers` = enemyMask — проверить, что стены при этом не пропускают.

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
| room_forge | prop_forge внутри | перековки в срезе нет (reforgeLimit 0) |
| room_landmark (тронный зал) | `RoomView` (тип Landmark, Large) + spawnPoints (для 2 элит) + chestPoint (туда падает редкое оружие) | испытание: двери запираются, после зачистки — оружие |
| room_merchant | `MerchantView` (Collider2D на слое Enemy — чтобы по нему можно было ударить), 7 `ServicePointView` в `slots` (2 оружия + 5 товаров), 1 в `sellCounter` | у каждой ServicePointView — Collider2D isTrigger + TextMeshPro label |
| room_fountain / room_shrine | `FountainView` (fullHeal, maxHp) / `ShrineView` (altar) — ServicePointView с триггером | |
| corridor | `CorridorView`: floor (SpriteRenderer, Tiled), wallLeft/wallRight (BoxCollider2D, Walls), дочерний `SecretWallView` (Collider2D на Walls + спрайт трещины, openedVisual) | |
| boss_arena | `BossArenaView` + trigger, heroEntry, boss_golem внутри, двери, rewardPoint | |
| portal | `PortalView` + Collider2D isTrigger + спрайт | |
| hero_mage | копия hero_knight с hero_mage (после импорта) | спрайт — заглушка |
| fx_storm_sphere | `StormSphereView` + спрайт/свет | в CombatContext → stormSpherePrefab (ульта Мага) |
| hero_* (оба) | + `HeroLightView` (дочерний Light2D Point, outer ≈ 6) | «Сделка тьмы» уменьшает радиус |
| enemy_* | + `EnemyDeathView` (visual = корень спрайта, sprite, flashMaterial = mat_flash_white) → поле `death` в EnemyController | смерть: мерцание → блин |
| hazard_lava, hazard_spikes | `HazardZoneView` (kind) + Collider2D isTrigger + SpriteRenderer visual | лаву класть в объект модификатора LavaFloor комнаты (`modifierVisuals[3]`), шипы — в чанки |
| helper, room_helper_cage | `HelperView` (Rigidbody2D Kinematic/Dynamic gravity 0, без коллайдера с героем, projectilePrefab = proj_nail, body) ; в комнате — `HelperCageView` (helperPrefab, closedVisual, openedVisual) + Collider2D isTrigger | спутник до конца этажа |
| prop_cover, prop_barrel | `DestructibleView` + BoxCollider2D (слой Cover) + дочерний debris (выключен) | |
| ui_settings_panel, ui_pause_menu | **собираются кнопкой** (п.5) | паузу класть в Run, Refuge, Prologue; в RunDirector → `pause` |
| audio_director | `AudioDirector` + 5 AudioSource (4 слоя музыки + SFX), `bank` = SoundBank (Create → FotF/Data/Sound Bank) | в каждую сцену; startMusic: menu / refuge / prologue / castle; клипы — позже |

## 5. Сцены (имена — ARCHITECTURE §3, `GameSession`: Boot, Refuge, Prologue, Run)
- **Одной кнопкой: FotF → Собрать → UI: меню, настройки, пауза + сцена Boot.** Создаёт `Prefabs/UI/ui_settings_panel`, `ui_pause_menu`, `Scenes/Boot.unity` (камера, EventSystem с InputSystemUIInputModule, главное меню) и ставит Boot первым в Build Settings. Нужен импортированный баланс (game_database) и TMP Essentials.
- **Refuge.unity** (было Hub): `CombatContext` (database, маски, префабы fx), `HubDirector` (combat, heroPrefabs [knight, mage], heroSpawn, cameraFollow, pedestals, portal, stand, weaponPickupPrefab = pickup_weapon, hud, crystalsText, statsText). Пьедестал героя: SpriteRenderer + `ServicePointView` (Collider2D isTrigger) + `HeroPedestalView` (hero, figure, label TMP, selectedMark). Стенд: `FusionStandView` (3 ServicePointView: prev/take/next, label, preview, dropPoint). 2–3 `prop_training_dummy`. `portal` (PortalView). HUD-канвас + ui_pause_menu. Main Camera + AimCameraFollow.
- **Prologue.unity**: 5 комнат в ряд, 4 двери (`DoorView`) между ними → `PrologueDirector.gates`; комната 2 — манекен; комната 3 — провал/шипы (`hazard_spikes`), через которые проходит рывок; комната 4 — `RoomController` с `encounter_greybox` (gates/doors свои); комната 5 — prop_forge → `forge`; `exitPortal` (выключится сам). heroPrefab = hero_knight (secondWeapon = гвоздомёт). `hintText` — TMP вверху экрана.
- **Run.unity**: `CombatContext` (всё из п.3 + все префабы врагов + stormSpherePrefab), `RunBuilder` (templates, corridor, bossArena, root), `RunDirector` (combat, builder, heroPrefabs [knight, mage], cameraFollow, hud, minimap, passiveChoice, summary, **pause**, chest=prop_chest, portal, pickup_weapon, pickup_item), Main Camera + `AimCameraFollow` (target пустой). Canvas: HeroHudView (+ поля bombs/status/build/floor/**skill/ultimate**), MinimapView (grid + cellPrefab Image 16×16), PassiveChoiceView (панель, 3 кнопки, «Пропустить»), RunSummaryView (панель, «В убежище»).
- Статичные надписи UI — компонент `LocalizedText` (ключ из `Assets/_Project/Localization/ru.json`), динамичные — код через `Loc.T`.
- Build Settings: Boot (0), Refuge, Prologue, Run, GreyBox — UiBuilder ставит их сам, если сцены существуют (запустить ещё раз после создания остальных сцен).

## 6. Плейтест — что проверить (формат багов: Сейчас → Должно быть → Шаги → Сцена/коммит)
0. Boot: меню, «Играть» → пролог (первый раз) / убежище; настройки: язык RU/EN/PL меняет тексты сразу, громкость, сила ощущений 0/1/2 (0 — нет микропауз), тряска, цифры урона.
0a. Пролог: 5 комнат, двери открываются по шагам, подсказки; герой не умирает (HP не ниже 1); после сплава — портал → убежище; второй раз «Играть» ведёт сразу в убежище.
1. Refuge: Рыцарь на пьедестале выбран; Маг — силуэт с ценой (E — открыть за кристаллы, E — играть за); стенд полигона листает увиденное оружие и гибриды дневника (E — взять), манекены; Esc — пауза; портал → Run.
1a. Навыки: F — Рыцарь блокирует удар спереди и бьёт в ответ; Маг — цепная молния. R — бастион 10 с / грозовая сфера. Рывок Рыцаря толкает, Маг пролетает сквозь врагов.
2. Этаж: стартовая комната, мини-карта (туман, значки торговца/фонтана/мини-босса/святилища), коридоры, двери.
3. Бой: двери запираются, 2–3 волны, телеграфы (красные зоны), лучники стреляют, мышь пикирует, слизень делится 50 → 2×20 → 4×8, культист лечит лучом (шок/удар прерывает), щитоносец блокирует снаряды спереди (взрыв — нет), мимик в сундуке.
4. Лут: золото и сферы маны с врагов, сферы летят после зачистки, сундук: золото/зелье/оружие/бомба/сердце.
5. Оружие: обрез отбрасывает вблизи, посох углей взрывается, посох искр бьёт цепью, лук натягивается, арбалет очередью, перегрев автомата.
6. Статусы: горение, холод→заморозка, шок, яд на врагах и герое (HUD строка статусов).
7. Бомба (G): ломает секретную стену → тайный проход, мини-карта показывает секрет.
8. Сервисы: кузница + подсказка дневника на повторной паре (перековки нет); торговец (покупка, скидка, продажа; 1-й и 2-й удар — реплики, 3-й → Капитан; дробь = один удар); фонтан; святилище.
8a. Зелья копятся (HUD «Зелья: N (H)», максимум 3), H — выпить самое старое; 4-е подобранное выпивается сразу. Касание любого врага ранит (мимик в сундуке — нет).
8b. Тронный зал (если выпал): 2 элиты → редкое оружие у chestPoint. Клетка помощника: E → спутник стреляет до конца этажа.
9. Портал в последней зачищенной комнате → выбор пассивки 1 из 3 → следующий этаж; после 4-го — арена Голема.
10. Голем: 3 фазы, щиты во 2-й, ударная волна (рывок сквозь), кольцо пуль, рывок ядра, ярость на 15%; награда, портал в убежище, итоги, кристаллы в Hub.
11. Смерть: панель итогов, «В убежище», кристаллы сохранены (`persistentDataPath/profile.json`).
