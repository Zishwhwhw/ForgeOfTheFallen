# Unity API stubs (compile check only)

Минимальные заглушки UnityEngine / UnityEditor / Input System / TextMeshPro / uGUI — **только сигнатуры**, без поведения.
Нужны, чтобы на машине без Unity проверить, что `Scripts/Data`, `Scripts/View`, `Scripts/Editor` компилируются
(ошибки типов, опечатки, связи между нашими файлами). Ошибки в самом Unity API этот стенд не ловит:
в стабы добавляется только то, что точно есть в Unity 6. Окончательная проверка — компиляция в Unity.

Запуск: `Tools/logic-harness/check-unity-code.sh`
