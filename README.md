<p align="center"><img src="docs/images/stock-racing.png" alt="Stock Racing" width="220"></p>

<h1 align="center">Stock Racing</h1>
<p align="center">Гонки на овальной трассе · Unity / C# · Android и ПК</p>
<p align="center"><a href="https://github.com/dcprog992/stock-racing/releases/latest">Скачать Android-демо</a> · <a href="#что-уже-работает">Возможности</a> · <a href="docs/CODE_GUIDE.md">Посмотреть код</a> · <a href="https://github.com/dcprog992/stock-racing/issues">Сообщить об ошибке</a></p>

![Старт заезда в Stock Racing](docs/images/race-start.png)

**Stock Racing** — мой учебный проект об овальных гонках. В Android-демо **0.19.0** можно проехать Rivet Oval и VELA Speedway, сразиться с десятью соперниками или потренироваться с призраком своего лучшего заезда.

## Скачать и попробовать

1. Скачай [Stock-Racing-v0.19.0.apk](https://github.com/dcprog992/stock-racing/releases/download/v0.19.0/Stock-Racing-v0.19.0.apk) для **Android 8.0+ и ARM64**. Размер — 89,4 МБ. Контрольная сумма находится в [манифесте](release-manifest.json) и [SHA256SUMS.txt](https://github.com/dcprog992/stock-racing/releases/download/v0.19.0/SHA256SUMS.txt).
2. Выбери трассу, дистанцию от 1 до 10 кругов и сложность. Остановись в жёлтой рамке, дождись соперников и нажми «Старт».
3. В «Настройки → Графика» можно включить счётчик и выбрать лимит 30, 60, 90 или 120 FPS. Игра учитывает доступные режимы экрана. На фактическую частоту влияют устройство, система и нагрузка.

## Что уже работает

- Четыре уровня ИИ, борьба за позицию, слипстрим и бонусы за манёвры.
- Механическая и автоматическая коробка, ABS, TCS, ESP, отрыв деталей кузова и ремонт отдельных узлов.
- Четыре камеры, приборы в салоне, раздельный звук мотора и коробки, настраиваемые педали и руль.
- Гараж с покраской, ливреями, наклейками, дисками, шинами и обвесами. Покупки и повреждения сохраняются для каждой машины.
- Семь рангов от новичка до легенды. Нажми на эмблему рядом с именем, чтобы увидеть прогресс.

## Разработка и портфолио

Это мой первый игровой проект. Я задаю направление игры, подбираю материалы, расставляю объекты, проверяю сборки и последовательно дорабатываю поведение машины и интерфейс. Код создаётся и изменяется с помощью **OpenAI Codex**. Готовые модели, трасса и часть звуков — сторонние материалы; я не выдаю их за собственную работу.

В репозитории опубликованы игровые C#-скрипты и материалы портфолио. **Это не полный Unity-проект:** сцены, модели, текстуры и исходные звуковые файлы сюда не включены. Для просмотра архитектуры начни с [путеводителя по коду](docs/CODE_GUIDE.md).

Актуальные Android-скрипты находятся в [Source/Platforms/Android](Source/Platforms/Android). В папках Shared и PC сохранён старый снимок 0.6.2.

| Подсистема | Код Android 0.19.0 |
|---|---|
| Машина и трансмиссия | [CarController](Source/Platforms/Android/CarController.cs), [RacePerformance](Source/Platforms/Android/RacePerformance.cs) |
| Заезд и соперники | [SpeedwayRace](Source/Platforms/Android/SpeedwayRace.cs), [OpponentTactics](Source/Platforms/Android/OpponentTactics.cs) |
| Звук и графика | [EngineAudioController](Source/Platforms/Android/EngineAudioController.cs), [GameGraphics](Source/Platforms/Android/GameGraphics.cs) |
| Гараж и ремонт | [PaintBooth](Source/Platforms/Android/PaintBooth.cs), [GarageRepairs](Source/Platforms/Android/GarageRepairs.cs) |
| Прогресс | [DriverRank](Source/Platforms/Android/DriverRank.cs), [PlayerWallet](Source/Platforms/Android/PlayerWallet.cs) |
| Сенсорное управление | [MobileControls](Source/Platforms/Android/MobileControls.cs), [FirstRaceGuide](Source/Platforms/Android/FirstRaceGuide.cs) |

Unity 6000.6.1f1 · C# · Unity Physics · uGUI · Android ARM64 / IL2CPP

## Скриншоты

<details><summary>Настройки и мобильный руль</summary>

![Настройки игры](docs/images/settings.png)
![Сенсорный руль](docs/images/touch-wheel.png)

</details>

Скриншоты сделаны во время разработки; отдельные детали интерфейса могут отличаться от текущей сборки.

Ошибки и предложения можно оставить в [Issues](https://github.com/dcprog992/stock-racing/issues). Укажи версию игры, модель устройства и шаги для повторения проблемы.

## Материалы и права

Список использованных материалов и границы публикации — в [THIRD_PARTY.md](THIRD_PARTY.md). Репозиторий не предоставляет лицензию на сторонние ассеты. Проект не является официальной игрой NASCAR и не аффилирован с производителями автомобилей или гоночными командами.

---

**English:** Stock Racing is a Unity oval racing prototype. [Download the Android demo](https://github.com/dcprog992/stock-racing/releases/latest) or browse the [Android gameplay scripts](Source/Platforms/Android). The public snapshot excludes Unity scenes and source assets. Development is assisted by OpenAI Codex.
