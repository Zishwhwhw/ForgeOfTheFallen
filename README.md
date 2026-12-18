# Forge of the Fallen

В кузнице можно сплавить Обрез и Посох углей. Положи первым Обрез и получишь огненную дробь. Начни с посоха и сохранишь взрыв огненного шара. Цель первой версии — дать игроку проверить оба варианта в одной комнате.

**Windows · Unity 6000.6.7f1 · URP · C#**

Сейчас в репозитории есть прототип GreyBox в 2D и игровая логика. Следующий этап — арена 2.5D с объёмными моделями и фиксированной камерой сверху под углом. Играбельной сборки этой арены пока нет.

## С чего начать

1. [Первый плейтест и правила сплава](Docs/GDD.md) — §2.0 и §6.
2. [Сборка арены на Windows](Docs/howto/NEXT_SESSION_UNITY.md) и [архитектура](Docs/ARCHITECTURE.md).
3. [Текущее состояние](Docs/SESSION_CONTEXT.md), [решения и лицензии](Docs/DECISIONS.md), [правила разработки](AGENTS.md).

## Проверки без Unity

Из корня проекта с Python 3 и .NET SDK 8 выполните команды ниже. Последняя проверяет совместимость со стендом API. Сцены и префабы проверяются в редакторе.

```powershell
python Tools/data/validate_balance.py
python Tools/data/check_so_fields.py
python -m unittest discover -s Tools/data
dotnet test Tools/logic-harness/FotF.Logic.Tests.csproj
dotnet build Tools/logic-harness/FotF.UnityCode.csproj
```
