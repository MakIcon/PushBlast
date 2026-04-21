# PushBlast

Новый мод `PushBlast` для Content Warning без зависимости на `novinity.Push.dll`.

Что внутри:
- отдельный проект с исходниками
- логика толчка взята по принципу из первого DLL: луч из головы игрока, поиск `Player`, фильтр по `ai`, применение импульса
- вызов внутренних методов игры сделан через reflection, чтобы не было ошибки вида `Cannot access internal method ...`
- настройки вынесены в категорию Mods:
  - `Push Force`
  - `Push Players`
  - `Push Monsters`
  - `Push Key` (по умолчанию `F`)

## Как открыть
1. Распакуй архив.
2. Открой папку `PushBlast` в JetBrains Rider.
3. Открой `PushBlast/PushBlast.csproj`.
4. Собери проект в `Release`.

## Важно
Я не прикладывал первый DLL в этот архив.

В проект я положил DLL, которые были в твоём `ctw.zip`, чтобы у тебя был локальный reference set для сборки.
