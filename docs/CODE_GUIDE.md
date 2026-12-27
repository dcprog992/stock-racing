# Навигация по коду

В [Source/Platforms/Android](../Source/Platforms/Android) опубликован снимок игровых C#-скриптов 0.19.0. Сцены, ассеты, настройки Unity и редакторские скрипты в него не входят. Для запуска на телефоне скачай APK из [Releases](https://github.com/dcprog992/stock-racing/releases).

В [Shared](../Source/Shared) и [PC](../Source/Platforms/PC) сохранены исходные файлы 0.6.2. В Android 0.19.0 уже есть свои версии общих классов. Объединение этих папок создаст дубликаты типов.

## От меню до финиша

1. `GameFlow` загружает сцену и применяет `GameGraphics`. Меню собрано из частей `GameMenu`, включая `GridMenu`, `RankView` и `PaintBooth`.
2. `SpeedwayRace` управляет стартом, кругами, финишем и сходом. За соперников отвечают `SpeedwayOpponent` и `OpponentTactics`, за тренировку — `TrainingGhost`.
3. `MobileControls`, `MobilePedal` и `MobileSteeringWheel` передают ввод через `MobileDriveInput`. `FirstRaceGuide` ведёт игрока по первому заезду.
4. `CarController` отвечает за управление, `VehicleDamage` и `CrashPanels` — за повреждения. `GarageRepairs` хранит состояние, `MenuShowroom` показывает его в меню и гараже.
5. `RaceRewards` и `ManeuverBonus` рассчитывают награды. `PlayerWallet` фиксирует выплату и очки `DriverRank` один раз за сессию. `SpeedwayFinishOverlay` показывает результат.
