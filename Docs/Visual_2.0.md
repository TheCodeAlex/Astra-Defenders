# Astra Defenders · 0.0.0.20

**Сборка для проверки** — `Builds/Ultra20/Astra Defenders.exe`. Запускать вместе с содержимым папки. В меню настроек доступны четыре уровня графики. В новом профиле Windows выбран Ultra. Прежняя настройка PC соответствует High, Mobile соответствует Low. Выбор Medium в новой версии переживает повторную загрузку.

[Исходный аудит](Audit_2.0.md) · [Статус работ](../DEVELOPMENT_PROGRESS.md)

## Графика до и после

[Скачать сравнение с ползунком, ZIP, 33,6 МБ](https://github.com/TheCodeAlex/Astra-Defenders/releases/download/0.0.0.20/Graphics-before-after-0.0.0.20.zip). Распакуйте архив целиком и откройте `Graphics20/index.html` в браузере. В таблице нажмите на любой снимок, чтобы открыть оригинал.

Камера мира снята без интерфейса в разрешении 1920 × 1080. Слева исходная версия на PC, справа обновлённая на Ultra. Здесь виден общий результат смены графики и настроек качества. Фазы анимации, частицы и позиции врагов могут отличаться между запусками.

| Сцена | До · PC | После · Ultra |
| --- | --- | --- |
| Деревня | [![Деревня до](Graphics20/before/Village.png)](Graphics20/before/Village.png) | [![Деревня после](Graphics20/after/Village.png)](Graphics20/after/Village.png) |
| Площадь | [![Площадь до](Graphics20/before/TownOrbit.png)](Graphics20/before/TownOrbit.png) | [![Площадь после](Graphics20/after/TownOrbit.png)](Graphics20/after/TownOrbit.png) |
| Герои | [![Герои до](Graphics20/before/Welcome.png)](Graphics20/before/Welcome.png) | [![Герои после](Graphics20/after/Welcome.png)](Graphics20/after/Welcome.png) |
| Кузница | [![Кузница до](Graphics20/before/Smith.png)](Graphics20/before/Smith.png) | [![Кузница после](Graphics20/after/Smith.png)](Graphics20/after/Smith.png) |
| Лес | [![Лес до](Graphics20/before/Wide.png)](Graphics20/before/Wide.png) | [![Лес после](Graphics20/after/Wide.png)](Graphics20/after/Wide.png) |
| Перевал | [![Перевал до](Graphics20/before/Pass.png)](Graphics20/before/Pass.png) | [![Перевал после](Graphics20/after/Pass.png)](Graphics20/after/Pass.png) |
| Кальдера | [![Кальдера до](Graphics20/before/Caldera.png)](Graphics20/before/Caldera.png) | [![Кальдера после](Graphics20/after/Caldera.png)](Graphics20/after/Caldera.png) |
| Стихии | [![Стихии до](Graphics20/before/Elements.png)](Graphics20/before/Elements.png) | [![Стихии после](Graphics20/after/Elements.png)](Graphics20/after/Elements.png) |
| Маг | [![Маг до](Graphics20/before/Battle.png)](Graphics20/before/Battle.png) | [![Маг после](Graphics20/after/Battle.png)](Graphics20/after/Battle.png) |
| Оборона леса | [![Оборона леса до](Graphics20/before/StressForest.png)](Graphics20/before/StressForest.png) | [![Оборона леса после](Graphics20/after/StressForest.png)](Graphics20/after/StressForest.png) |
| Оборона перевала | [![Оборона перевала до](Graphics20/before/StressPass.png)](Graphics20/before/StressPass.png) | [![Оборона перевала после](Graphics20/after/StressPass.png)](Graphics20/after/StressPass.png) |
| Оборона кальдеры | [![Оборона кальдеры до](Graphics20/before/StressCaldera.png)](Graphics20/before/StressCaldera.png) | [![Оборона кальдеры после](Graphics20/after/StressCaldera.png)](Graphics20/after/StressCaldera.png) |

## Реализовано

- В SessionLighting.cs настройки направленного света, трёх цветов рассеянного освещения, тумана и постобработки выбираются отдельно для меню, деревни, леса, перевала и кальдеры. Параметры применяются к одной камере мира при смене места и качества. Для портретной камеры постобработка не включается.
- В Звёздном Доле свет теплее, при ударе молота вспыхивает подсветка наковальни. На лесной поляне по земле движутся тени. В Ледяном перевале видны снежные полосы, в Огненной кальдере меняется яркость лавы между краями базальта.
- В пресетах меняются масштаб рендера, тени, сглаживание, постобработка, плотность травы, атмосферных частиц и искр. Геометрия травы генерируется при загрузке арены. Если сменить качество в бою, новая плотность травы появится при следующей загрузке.
- В Tools/CheckPlayer.ps1 раздельно сохраняются снимки и журнал каждого запуска. Ключ `-astraQuality` задаёт тестовый пресет. Сценарий переключает все режимы и проверяет восстановление выбранного. Кадры QualityLow, QualityMedium, QualityHigh и QualityUltra сняты последовательно.

| Пресет | Масштаб | Карта теней | Каскады | Сглаживание | Группы травы на сектор до исключения площадок |
| --- | ---: | ---: | ---: | --- | ---: |
| Low | 80% | 1024 | 1 | Выкл. | 105 |
| Medium | 92% | 2048 | 2 | FXAA | 180 |
| High | 100% | 2048 | 4 | SMAA Medium | 270 |
| Ultra | 100% | 4096 | 4 | SMAA High | 360 |

## Сравнение производительности

Одна машина, RTX 3070, Windows x64, Direct3D 12, 1920 × 1080. На каждой арене 12 башен и постоянное пополнение до 80 врагов. Одна секунда прогрева и 15 секунд выборки. Клиент в пакетном режиме принудительно отрисовывает камеру мира в текстуру на каждом кадре. Проверяются число отрисовок и выбранный пресет. Вывод окна и слой IMGUI не входят в замер. Сравнение относится к общей стоимости изменений, включая переход с прежнего PC на Ultra.

| Арена | До, PC, FPS | После, Ultra, FPS | p95 до / после, мс | p99 до / после, мс | Кадры дольше 16,67 мс на Ultra |
| --- | ---: | ---: | ---: | ---: | ---: |
| Лесной бастион | 125,0 | 107,7 | 9,2 / 11,5 | 10,3 / 15,2 | 8 из 1616 |
| Ледяной перевал | 128,0 | 110,4 | 8,9 / 10,7 | 10,1 / 12,3 | 1 из 1656 |
| Огненная кальдера | 127,8 | 108,4 | 9,1 / 11,2 | 11,9 / 13,1 | 3 из 1626 |

Для 95% кадров время отрисовки не превышало значения p95. Аналогично p99 относится к 99% кадров. Исходные данные для сравнения — `Builds/Audit20/Checks-20261227-185744-967`. После обновления средняя частота кадров на каждой арене снизилась примерно на 14–15%.

В трёх сериях на Ultra 12 из 4898 кадров заняли более 16,67 мс. Среднее по всем аренам выше 60 FPS. Это короткие проверки мира. Для вывода о стабильности в обычном клиенте остаются длительная сессия с HUD, проверка времени кадра в деревне и профиль памяти. Первые замеры в скрытом окне ограничивались примерно 59,9 FPS, поэтому в таблице приведены повторные прогоны без вывода окна.

## Проверки и ограничения

- 36/36 EditMode и 21/21 выборочных PlayMode после изменений. Среди них возврат из портала, управление камерой, награды, питомцы, деревня, смена героя и классические 20 волн за рыцаря в лесу и следопыта в кальдере. Полные 68 тестов PlayMode запускались до изменения света.
- Клиент завершил сценарий с ASTRA_SMOKE_OK и ASTRA_QUALITY_OK quality=Ultra. В журнале ASTRA_SKIP_WINDOW_RESIZE отмечает отсутствие физической смены размера скрытого окна. В этом режиме проверены подтверждение и отмена. Для скриншотов интерфейса и реального переключения разрешений остаётся проверка на рабочем столе.
- Из 87 кадров Ultra отобраны 12 для сравнения с исходной версией. В репозитории есть 24 PNG и автономная страница просмотра. Клиент Windows и журналы проверок хранятся локально.
- На первом проходе в толпе у Ядра молнии и монеты всё ещё могут перекрывать героя. Остались работа над различимостью атак, деталями окружения и отдельными эффектами, поведение листвы, управление тряской камеры, проверка интерфейса и длительная проверка производительности. Кампания и бесконечный режим в эту сборку не входят.

## Повторная проверка

```powershell
./Tools/Unity.ps1 test . --mode EditMode -o Logs/vis20-final-edit.xml
./Tools/Unity.ps1 test . --mode PlayMode --filter "VillageChecks|SceneChecks|CameraControls|OnlyCompletedVictoryAdvancesOwner|GodModeIsMatchLocal|LootChecks|KnightRun|RangerEmber" -o Logs/vis20-final-play.xml
./Tools/Unity.ps1 build . --target StandaloneWindows64 -o "Builds/Ultra20/Astra Defenders.exe"
./Tools/CheckPlayer.ps1 -Player "Builds/Ultra20/Astra Defenders.exe" -Quality Ultra -Seconds 15
```
