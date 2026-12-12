# Контекст для следующей сессии (передача дел)

Обновлено: 2026-12-13. **Рабочая ветка: `feature/slice-logic`** (поверх `art/concepts-weapon-holds`, PR в неё). Ни то, ни другое ещё не в `main`.
На ноутбуке: `git fetch && git checkout feature/slice-logic` → **`Docs/howto/ASSEMBLY_CHECKLIST.md`** (сборка в Unity по шагам).
Сначала прочитай `AGENTS.md` (правила), затем `Docs/GDD.md` §2, `Docs/ARCHITECTURE.md`, `Docs/DECISIONS.md`.

## Где мы сейчас (ноутбук, Unity 6000.6.7f1) — срез собран, ждёт плейтеста владельца
Выполнено задание `Docs/howto/NEXT_SESSION_UNITY.md`, этапы 1–5. Коммиты в `feature/slice-logic`:
1. Компиляция: 0 ошибок. `FotF.View` → ссылка `Unity.RenderPipelines.Universal.2D.Runtime` (Light2D вынесен из URP Runtime); `GetInstanceID()` запрещён в 6.6 → `GetEntityId().GetHashCode()` (+ заглушка `EntityId`); `Is.AnyOf` нет в NUnit Unity.
2. EditMode 146/146 (+ тест `LoadingCurrentLanguage_RaisesChanged`).
3. Импорт баланса: обновлено 71, ошибок 0; `game_database.localization` = ru/en/pl.
4. **UiBuilder переписан заново**: оригинал остался на Mac — `.gitignore` правило `[Bb]uild/` глотало `Scripts/Editor/Build/` (исправлено на `/[Bb]uild/`). Если на Mac лежит старый `UiBuilder.cs` — не пушить поверх, сравнить.
   Баг `Loc`: надписи `LocalizedText`, включённые до `LocTables.Ensure`, оставались ключами → `Loc.Load` шлёт `Changed` для текущего языка.
5. **FotF → Собрать → Срез** (`Editor/Build/Slice*.cs`): слои EnemyFlying=12, Cover=13 + матрица, все префабы чек-листа п.4 (серая коробка: белые спрайты `Art/Sprites/Greybox` с оттенком), 15 шаблонов комнат + арена, сцены Run/Refuge/Prologue, Build Settings. Повторный запуск пересобирает сгенерированное (GUID префабов стабильны).

Проверено в Play **скриптами** (eval через Unity CLI): Run — 4 этажа (модификаторы тьма/лава, торговец, клетка, кузница, фонтан, тронный зал) → Голем → «Победа» → убежище, кристаллы сохраняются; пролог 5 шагов → портал → убежище, `PrologueDone`; Boot: тексты RU, смена языка, язык сохраняется; пауза (timeScale 0/1). Console — 0 ошибок и предупреждений.
**Живой ввод не проверялся**: `unity command runtime simulate_key` не доходит до Input System (Game view без фокуса). Ощущения боя, F/R, H, G, Q, рывок, телеграфы на глаз — плейтест владельца.

Техфакты ноутбука: Unity CLI `unity` (в PATH), редактор `D:\Unity\Editor\6000.6.7f1`. Батч: `Unity.exe -batchmode -nographics -quit -projectPath … -executeMethod …`. Системного Python нет — `validate_balance.py` здесь не запускался.
В Unity 6.6 устарели `FindFirstObjectByType` и `FindObjectsByType(FindObjectsSortMode)` (CS0618, пока предупреждения) — заменить на `FindAnyObjectByType` / `FindObjectsByType<T>()`.
Тестовый профиль в `persistentDataPath` после проверок: кристаллы 50, пролог пройден, 2 забега — удалить `profile.json`, если нужен чистый старт.

## История: 12.12, Mac без Unity
Весь геймплей вертикального среза написан кодом, **в Unity не запускался**. Следующий шаг — ноутбук: компиляция в Unity, импорт баланса, префабы и сцены Hub/Run по чек-листу, плейтест владельца.

| Слой | Что есть | Проверено |
|---|---|---|
| Logic (`Scripts/Logic`, `State`) | оружие и спецмеханики (перегрев, натяжение, очередь, веер, отбрасывание, взрыв, цепь, самонаводка, ударная волна, отражение), статусы, 15 пассивок + 4 проклятия (`HeroModifiers`), 13 врагов с мозгами, генератор этажа с гарантиями §8.2, мини-карта, экономика/лут/торговец/фонтан/святилище/кузница-перековка, забег 4 этажа → Голем (3 фазы, щиты), мета и сейвы (атомарно, миграции, снимок схемы) | 97 EditMode-тестов на .NET: `Tools/logic-harness/run.sh` |
| Data (`Scripts/Data`, `Editor/Data`) | SO на все 13 видов баланса (+`floors.json`), `GameDatabase`, импорт JSON → SO (`FotF → Данные → Импорт баланса` + авто), проверка схема ↔ SO | `check_so_fields.py`, валидатор; EditMode `BalanceSchemaTests` — только в Unity |
| View (`Scripts/View`) | герой на `WeaponDriver`, оружие/снаряды по `AttackPlan`, общий `EnemyController` + `TelegraphView`, босс + миньоны + волна, пикапы, бомба (G), секретные стены, `RunDirector`/`RunBuilder`/`RoomView`/коридоры, сервисы, UI (мини-карта, пассивка 1 из 3, итоги, HUD), `HubDirector`, профиль (`GameSession`) | компиляция против заглушек: `Tools/logic-harness/check-unity-code.sh` |

Стенд без Unity: `~/.dotnet/dotnet` (.NET 8). Заглушки Unity API — `Tools/logic-harness/unity-stubs` (только реальные сигнатуры Unity 6; точность API проверит только Unity).
.meta для новых файлов сгенерированы с детерминированными GUID (md5 пути).

### Ночь 12.12 → 13.12: по GDD сверху вниз (владелец: «иди по GDD, меню, настройки, лобби…»)
| GDD | Что сделано | Где |
|---|---|---|
| §2.2 языки | `Utils/Loc` (ключи, {0}, фолбэк ru → ключ), таблицы RU/EN/PL ~230 ключей, все тексты View по ключам, `LocalizedText` для статичных надписей | `Assets/_Project/Localization/*.json` (EN/PL — черновой перевод), `LocalizationTests` |
| меню | `MainMenuView` (сцена Boot: Играть/Пролог/Настройки/Выход; «Играть» → пролог, пока не пройден), `SettingsPanelView` (музыка, звуки, язык, сила ощущений 0/1/2, тряска, цифры урона, помощь в прицеливании, полный экран), `PauseMenuView` (Esc) | `View/UI/Menu` |
| §2.5 пролог | 5 комнат: ходьба → стрельба+смена → dash → бой → сплав → портал; `PrologueDone` в профиле | `Logic/Prologue`, `Run/PrologueDirector` |
| §4.2 герои | навык F / ульта R: Рыцарь — блок спереди + контрудар, 10 с бастиона, щитовой рывок толкает; Маг — цепная молния, грозовая сфера, парение сквозь врагов. **Трактовка ◆**, числа — `heroes.json` skill/ultimate | `Logic/Heroes/HeroAbilities`, `StormSphereView` |
| §4.3, §9.1 убежище | герои на пьедесталах (E, силуэт с ценой), смена героя, стенд полигона (увиденное оружие + гибриды дневника, `FusionService.Build`), портал | `HubDirector`, `HeroPedestalView`, `FusionStandView`, `Logic/Hub/FusionRange` |
| §3.1 | «Запасное сердце» — торговец/босс с шансом, автовоскрешение | `item.spare_heart`, `ItemService.TryRevive` |
| §5.1 | карточка оружия при подходе: редкость, урон/мана ↑↓, стихии | `WeaponCard` |
| §6.4 | 18 реплик Франкена × 3 языка (черновик) | `forge.line.01–18` |
| §8.1, §8.4 | «пол — лава» с телеграфом (огнеупорность спасает), шипы, разрушаемые укрытия/бочки | `HazardCycle`, `HazardZoneView`, `DestructibleView` |
| §10.2 | сила ощущений масштабирует микропаузы и тряску, тряска/цифры урона отключаемы, числа из `gamefeel.json`; смерть врага «мерцание → сплющивание → блин», лимит трупов | `GameFeel`, `HitStop`, `AimCameraFollow.Shake`, `EnemyDeathView` |
| §10.3 звук | `SoundBank` (SO, клипы по id) + `AudioDirector`: 2 слоя биома (барабаны при запертых дверях), треки босса/кузницы, SFX-события, громкость из настроек. Клипов нет — тишина без ошибок | `View/Audio` |
| §5.5 | assist aim — доворот в конусе (gamefeel.json) | `AimAssist` |
| §7.8 | «Сделка тьмы» — `HeroLightView` (Light2D × множитель) | `View/Heroes` |
| сборка | **FotF → Собрать → UI: меню, настройки, пауза + сцена Boot** — префабы и сцена одной кнопкой | `Editor/Build/UiBuilder` |

Сцены по ARCHITECTURE §3: `Boot` (меню), `Refuge` (убежище, было «Hub»), `Prologue`, `Run`. Ввод: + `Skill` F, `Ultimate` R, `Pause` Esc.
Компиляция против заглушек OK, валидатор баланса OK. В Unity ничего не запускалось.

### Не сделано (и почему)
- Префабы и сцены Boot/Refuge/Prologue/Run, слои EnemyFlying/Cover — нужен редактор (чек-лист).
- Тьма — только визуал-объект комнаты (Light2D в modifierVisuals).
- Звук/музыка — код готов, клипов нет (AI-генерация + лицензия → DECISIONS).
- Сцены Refuge/Prologue/Run и префабы комнат/врагов — по чек-листу руками (UiBuilder собирает только UI и Boot).

### Решено владельцем 13.12 (два опроса кнопками) — всё внесено в GDD и DECISIONS
**Первый опрос:**
- навыки/ульты — как сделано;
- локализация — свои JSON;
- «низкая гравитация пуль» = снаряды ×0.6 скорость, ×1.6 жизнь;
- клетка помощника = спутник до конца этажа (`HelperBrain`, `HelperView`, `HelperCageView`).

**Второй опрос, подтверждено как сделано:**
- механика гибрида — от более редкого родителя;
- bossResist = шанс, что статус не наложится;
- химеры — числа основного родителя;
- святилище: сделка или снятие проклятия;
- мини-босс 0.3 на этажах 3–4;
- случайный сид;
- лава ранит только героя;
- клавиши F/R/Esc.

**Второй опрос, изменено:**
- касание любого врага ранит (`ContactDamage`, `constants.json` contact);
- зелья в запас, до 3, клавиша H (`HeroState.Potions`, `ItemService.Drink`, действие `Potion`);
- перековки в срезе нет (`fusion.json` reforgeLimit 0);
- торговец враждебен с 3-го удара, первые два — реплики (`MerchantService.Hit`);
- после Голема — отдельный пул сильных пассивок: `passives.json` pool "boss", 4 шт.;
- в прологе герой бессмертен (`HeroController.Immortal`);
- тронный зал — испытание: 2 элиты → редкое оружие;
- бочки — просто укрытие.

**Ждут утверждения владельца (◆):**
- состав 4 сильных пассивок после Голема: Шаг тени, Рикошетная буря, Пронзатель, Арканное эхо;
- числа на калибровку после плейтеста: урон Капитана, кристаллы, шансы мимика и сердца, контактный урон.

Тесты: 128/128. **Дальше — ноутбук с Unity: `Docs/howto/NEXT_SESSION_UNITY.md`** (задание следующей модели + промпт запуска).

## История до 12.12

Обновлено: 2026-11-27 (вечер). **Рабочая ветка: `art/concepts-weapon-holds`** — это `feature/greybox-1-hero` + арт-сессия на Mac (концепты, спецификации, скрипты). `main` ещё не содержит ни то, ни другое — PR не открыт.
На ноутбуке: `git fetch && git checkout art/concepts-weapon-holds`.
Сначала прочитай `AGENTS.md` (правила), затем `Docs/GDD.md` §2, `Docs/ARCHITECTURE.md`, `Docs/DECISIONS.md`.

## Серая коробка 27.11 (поставки 1–3)
Серая коробка вертикального среза (GDD §2.4) собрана в 3 поставки, все закоммичены, EditMode-тесты 46/46, консоль чистая.
**Владелец ещё не сыграл поставку 3** — следующий шаг: его плейтест и правки (формат: Сейчас → Должно быть → Шаги → Сцена/коммит).

| Поставка | Коммит | Что есть |
|---|---|---|
| 1. Герой | `91f53a7` | Рыцарь X2: WASD, прицел мышью 360°, меч (ЛКМ), гвоздомёт, Q — смена, рывок Space/ПКМ, манекен |
| 2. Бой | `f38e631` | Скелет-мечник (телеграф #ff0044 → удар), двери запираются, 2 волны (2 и 3 врага), сундук +золото, смерть → E рестарт |
| 3. Сплав | `cca2e88` | Оружие на полу (E — взять/обмен), кузница: 2 плиты + рычаг, ритуал 3.2 с (E — пропустить), гибрид падает на пол, HUD «ФРАНКЕН» |

Сцена: `Assets/_Project/Scenes/GreyBox.unity` → Play. Сплав: справа кузница → меч на плиту → Q → гвоздомёт на другую плиту → рычаг.

## Карта кода (сборки по ARCHITECTURE.md)
- **FotF.State** (без движка): `HeroState` (слоты = `WeaponInstance`), `EnemyState`, `WeaponInstance`, `Enums` (namespace FotF.Data, перенесены сюда).
- **FotF.Data** (SO): `HeroDefinition`, `WeaponDefinition` (displayName, spriteForwardAngle), `EnemyDefinition`, `EncounterDefinition`, `WeaponCatalog`, `FusionRulesDefinition`.
- **FotF.Logic** (чистый C#): `Combat/` Vitals, Dash, WeaponAttack, EnemyBrain, Encounter; `Fusion/FusionService` (GDD §6.2); `SeededRandom`.
- **FotF.View**: `Heroes/HeroController` (SetSlot/PickUp/TakeActiveWeapon), `Combat/WeaponView` (база + деталь + оттенок), `WeaponFactory`, `ProjectileView`, `HitStop`, `SpriteFlash`; `Enemies/EnemyController`; `World/` RoomController, DoorView, ChestView, WeaponPickupView, ForgeView, ForgePartView; `UI/HeroHudView`.
- **Данные**: `Assets/_Project/Data/` — hero_knight, weapon_eternal_sword (18 урона, 2.5/с), weapon_nailgun (8, 5/с, 1 мана), weapon_catalog, enemy_skeleton_swordsman, encounter_greybox, Fusion/fusion_rules.
- **Префабы**: `Assets/_Project/Prefabs/` — Heroes/hero_knight, Enemies/enemy_skeleton_swordsman, Projectiles/proj_nail, Interactables/{prop_chest, prop_door, prop_training_dummy, prop_forge, pickup_weapon}, UI/fx_damage_number.
- **Тесты**: `Assets/Tests/EditMode/` — Logic (Vitals, Dash/Weapon, Enemy/Encounter, Fusion), Prefabs (скрипты включены, слои, проводка префабов сплава), Art (палитра Endesga 32, размеры канвасов, импорт).

## Технические факты, которые легко забыть
- Unity 6000.6.7f1 на `D:\Unity\Editor`. Управление редактором — Unity CLI + пакет Pipeline: `unity command script eval --file …`, `unity command test run --mode editor`, `unity command editor.playmode start|stop`, `unity command capture game_view`. Сразу после перекомпиляции команды могут вернуть exit 6 — дождаться `unity status --until-ready` и повторить.
- В eval-скриптах не использовать `??` с компонентами Unity (Unity-null) — только `TryGetComponent`.
- Слои: Walls=8, Hero=9, Enemy=10, Projectile=11. После правки TagManager — `SaveAssetIfDirty`, иначе слои не сохраняются.
- Y-сортировка: Renderer2D CustomAxis (0,1,0) + SortingGroup + pivot у ног.
- Арт: 32 PPU, палитра Endesga 32, канвасы кратны 8 (иначе падает `AllArt_PassesArtBibleChecks`). Привести PNG: `FotF.EditorTools.Art.PixelArtMenu.QuantizeFile(path, false)`. Рыцарь 48 px на холсте 64×64, pivot (0.5, 11/64); скелет 48×48.
- Python для обработки картинок: `D:\AI\ComfyUI\ComfyUI_windows_portable\python_embeded\python.exe` (есть PIL; системного python нет).
- PixelLab REST v2, ключ только из переменной окружения `PIXELLAB_KEY` — **никогда не писать ключ в файлы**. Не больше 2 одновременных задач (иначе 429). CDN-ссылки отдают 403 скриптам — скачивать через `/characters/{id}/zip` и `/rooms/{id}/kit.zip`. Потрачено ~160 генераций из 2000.
- `ArtSource/` (сырой вывод генераций, manifest.json) — локально, не коммитится.
- Незакоммичены автоизменения `ProjectSettings/*`, `Assets/Settings/UniversalRP.asset`, `font_ui_dynamic.asset` (динамический атлас шрифта) — происхождение неясно, не трогать без владельца.

## Открытые вопросы владельцу (не реализовывать молча)
1. Вес доминанты при сплаве — сейчас 0.7 (в GDD нет).
2. Идеальный сплав — сейчас: урон и крит суммируются, лучшая скорость, меньшая мана. Так ли?
3. Имя гибрида — сейчас «А + Б», нужна схема.
4. Реплики Франкена — 3 черновые в `fusion_rules.asset`, тексты за владельцем (GDD п.155).
5. Масштаб врагов/боссов (GDD §13): холст врага 48 vs 32 в Art Bible.
6. Контактный урон врагов — значение не задано.

## Известные недочёты / бэклог
- Плиты и рычаг кузницы — заглушки, нарисованные кодом; подпись над оружием на полу мелкая.
- Нет карт нормалей у спрайтов (решение по свету: 2D-спрайты + normal maps + URP 2D Lights).
- Кадр рывка вверх у рыцаря сдвинут на 5 px; предупреждение Pixel Perfect в маленьком Game view.
- Маг M2 — только концепт, ассетов нет.
- Живой ввод с клавиатуры для поставки 3 не проверялся (ночью экран был заблокирован) — проверено зондами и снимками.

## Утверждённое арт-направление
PixelLab (подписка). Рыцарь X2 (рогатый латунный шлем, светящийся визор, красный плащ, башенный щит), маг M2, скелет S2, комната R3 (тайлсет замка), главное меню «Разлом». Подробности — `Docs/DECISIONS.md`, `Research/07_ART_BIBLE_SPEC.md`.

## Арт-сессия 27.11 (Mac, без Unity) — ветка `art/concepts-weapon-holds`
**Процесс (решение владельца):** Codex рисует концепт-лист (6 клеток, в клетке варианты a/b/c) → владелец выбирает → по выбору генерируем в PixelLab. Порядок: все концепты среза → все модельки среза в PixelLab → затем 1.0. Шаблоны промптов для всех типов ассетов — **GDD §10.5** (общее ядро стиля + запреты + шаблон под тип).

**Концепты (все выбраны)** — `Research/concepts/sheets/01…11` + `CHOICES.md`: Голем 6; оружие I и II; враги I и II; кузница, Сердце, торговец; пропсы; пикапы и VFX; HUD v2 — **вариант 2** (тёмное железо, угли) по схеме владельца: полукруг HP/броня/мана снизу по центру, слева золото + баффы, справа 2 слота оружия, мини-карта сверху справа. Мелкие ассеты владелец доверил выбрать Claude.

**Решения сессии (записаны в документы):**
- Герой — цельная покадровая анимация **без оружия**; оружие — отдельный слой: 6 типов хвата, классы размера S/M/L (≤1/3, ≤3/4, ≤ роста), перчатки-хваты, атака по типу хвата (Art Bible §5.1, DECISIONS).
- Оружие в **правой** руке, щит в левой; клинок смотрит по прицелу (лицом к камере — вниз); спиной — оружие за телом. Повороты запекаются RotSprite (32 угла), без сырого поворота в рантайме.
- Смерть: герои — 6 кадров; мобы/элита/мини-босс — белое мерцание → сплющивание → плоский труп до конца этажа; босс — 1 кадр «лежит» + растворение в угли (GDD §10.2).

**Инструменты:** `Tools/art/pl.py` (PixelLab v2; ключ из env `PIXELLAB_KEY` или Keychain macOS, в файлы не пишется), `Tools/art/check_weapon.py` (класс размера, палитра, альфа, апскейл), `Tools/art/rotsprite.py` (запекание углов оружия).

**PixelLab:** баланс **1796 / 2000** (27.11 вечер). Метод оружия проверен: `generate-with-style-v2`, эталоны — вырезка Рыцаря `NoSword` + меч в холсте класса (M: 28→32), палитра Endesga 32 → 64 варианта за 10 генераций. Проба — `concepts/sheets/10_test_sabre_*` (выбрана сабля `s28_08`). Pro-задачи (`create-character-pro`) стоят 10–25 и списываются даже при отмене — не отменять на ходу.
- Codex для картинок: `codex exec --ephemeral -s read-only -c model_reasoning_effort=low -i a.png,b.png - < prompt.txt` (картинки через запятую, промпт через stdin — иначе `-i` съедает промпт). Лист ≈ 14–23k токенов.

**Следующий шаг (ждёт «go» владельца):** генерация в PixelLab по плану: 1) Маг без посоха + починка вида Рыцаря спиной; 2) 13 видов оружия + «Огнедробь» (~140); 3) Голем 6 (~25); 4) враги + Капитан (~150–250); 5) кузница, Сердце, торговец, пропсы (~100–200); 6) пикапы, VFX, HUD (~50–100). Анимации — считать после п.4.

### ТЗ для ноутбука с Unity: оружие в руках (Art Bible §5.1)
1. `WeaponDefinition`: добавить `holdType` (OneHandMelee, TwoHandHeavy, Pistol, TwoHandGun, Staff, Bow), `sizeClass` (S/M/L), `secondGripPixel`, `muzzlePixel` (`gripPixel` уже есть). Заполнить для меча и гвоздомёта.
2. `HeroDefinition`: точки руки по направлениям (south/east/north, west — зеркало) + спрайт перчатки 4×4. Рыцарь — тело из состояния `NoSword`.
3. `WeaponView`: спрайт — ближайший из 32 запечённых углов (`rotsprite.py`), не поворот трансформом; позиция = точка руки + смещение так, чтобы `gripPixel` совпал с рукой; перчатки в `gripPixel`/`secondGripPixel` поверх рукояти; качание 1 px с кадрами бега; сортировка за/перед телом как сейчас.
4. Анимации атаки по `holdType` (таблица §5.1) — твины слоя (DOTween или корутина), длительности в SO, не в коде. VFX — префабы.
5. Готово, если: смена меч ↔ гвоздомёт ↔ посох меняет только слой; в 4 направлениях рукоять в руке, без «висящего» оружия; EditMode-тест на расчёт точки хвата; скриншоты 3 типов хвата владельцу.
- Баг спрайта Рыцаря X2: вид спиной (north) — щит справа от зрителя, должен быть слева. Чинится зеркалом north-кадров (спина симметрична) или перегенерацией направления.

### ТЗ для ноутбука: смерть (GDD §10.2, решение 27.11)
- `EnemyDeathView` (на префабе врага): мерцание белым через `SpriteFlash` 0.15 с → твин scale Y 1→0.2, X 1→1.3 за 0.15 с с pivot у ног → спрайт затемнить (тинт ~#262b44 50%), отключить коллайдеры/ИИ, оставить трупом; лимит трупов на этаж — общий (п.165). Длительности и масштабы — в SO.
- Босс: вспышка → кадр `boss_golem_dead` → пауза ~1.5 с → материал растворения (Shader Graph: шум + порог + оранжевая кромка #f77622) за ~1 с → дроп награды.
- Герой: анимация death 6 кадров из PixelLab.

### Баланс в JSON и сейвы (конец сессии 27.11)
Владелец: все сущности и настраиваемые параметры — конфиги баланса; движок их ест; сейв — JSON; при новых фичах (пример — инвентарь) всё должно обновляться. Сначала обсуждали Google Таблицу (закрытую), затем владелец решил: **без Google, сразу JSON, без его участия**.
Сделано на Mac: `Assets/_Project/Data/Balance/*.json` — 12 файлов, 62 сущности среза (оружие 13, герои 2, враги 9 + 3 химеры + Капитан, Голем с фазами, 15 пассивок, 4 статуса, 4 проклятия, расходники, константы экономики, сплав, волны серой коробки, game feel смерти); схема `Tools/data/balance_schema.json`; валидатор `Tools/data/validate_balance.py` (OK) + 11 тестов (зелёные). Числа — только из GDD; «калибровать» = `null`.
Вопрос владельцу (записан в `_note` обреза): GDD «5×6» прочитано как 5 дробин × 6 урона — по аналогии с арбалетом «3×12» и посохом инея «3×6».
Дальше — ноутбук с Unity: ARCHITECTURE §8.6 шаги 2–4 (Newtonsoft, поля SO, импортёр, сейвы).
