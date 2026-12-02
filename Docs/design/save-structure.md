# Структура сейва

Сгенерировано `Tools/data/gen_design_docs.py` из `Assets/Tests/SaveSamples/save_schema_snapshot.txt` (его сверяет тест `SaveSchemaSnapshot`). Руками не править.

**Правило 1:** структура меняется только после ревью владельца. Агент сначала показывает предлагаемые поля, после «да» — код, снимок и эта заметка. Добавление поля миграции не требует; переименование, удаление, смена типа — `saveVersion + 1` и миграция.

Файлы лежат в `Application.persistentDataPath`. В сейве только состояние и id, без чисел баланса.


## ProfileState (saveVersion 1)

| Поле | Тип |
|---|---|
| saveVersion | Int32 |
| crystals | Int32 |
| unlockedHeroes | List<String> |
| fusionDiary | List<FusionRecord> |
| stats | ProfileStats |
| refugeUnlocks | List<String> |

### FusionRecord

| Поле | Тип |
|---|---|
| parentA | String |
| parentB | String |
| timesForged | Int32 |
| jackpot | Boolean |

### ProfileStats

| Поле | Тип |
|---|---|
| runs | Int32 |
| deaths | Int32 |
| victories | Int32 |
| kills | Int32 |
| bestFloor | Int32 |
| playSeconds | Double |

## SettingsState (saveVersion 1)

| Поле | Тип |
|---|---|
| saveVersion | Int32 |
| masterVolume | Single |
| musicVolume | Single |
| sfxVolume | Single |
| language | String |
| gameFeel | Single |
| screenShake | Boolean |
| bindingOverrides | String |

## Сейв новой игры

Все поля по умолчанию: 0 кристаллов, пустые списки; настройки — громкость 1, язык системы, game feel 1, тряска вкл.
