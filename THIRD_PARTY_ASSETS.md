# Сторонние материалы

## Thaleah Fat

Автор шрифта [Rick Hoppmann, Tiny Worlds](https://tinyworlds.itch.io/free-pixel-font-thaleah) распространяет его по лицензии [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Исходный TTF получен со [страницы Thaleah Fat на DaFont](https://www.dafont.com/thaleahfat.font). Версия Thaleah Astra дополняет оригинал кириллицей, пунктуацией и символами интерфейса. Воспроизвести её можно командой `python ArtSource/ThaleahCyrillic.py` с установленным fontTools. Уведомление об авторстве включено в сборку в `StreamingAssets/Thaleah-LICENSE.txt`.

## Звук и музыка Astra Defenders

Две инструментальные темы и игровые эффекты созданы для проекта с помощью Sound. Для меню и передышек используется Bastion, для боя — Siege. Записи смонтированы в циклы с плавным переходом и сжаты в Ogg Vorbis. Короткие эффекты нарезаны из отдельных записей, выровнены по пикам и сохранены в WAV. В проект включены только игровые клипы в Assets/_Game/Resources/Audio. Отдельная загрузка аудиопакетов не нужна.

## KayKit Adventurers — Kay Lousberg

Для варвара и следопыта импортируются barbarian, rogue_hooded, axe_2handed, crossbow_1handed, соответствующие материалы, текстуры и клипы 2H_Melee_Attack_Chop, 2H_Melee_Attack_Spin и 1H_Ranged_Shooting. Игровые префабы в Resources/Champions ссылаются на локальный пакет. После импорта их можно пересобрать через Astra → Refresh additional heroes. Рельефы RimeSeal и EmberSeal созданы для проекта в Blender.

- [Страница автора](https://kaylousberg.itch.io/kaykit-adventurers). Автор указывает CC0 для базового набора. Канал приобретения локальной копии и условия конкретной поставки не установлены, поэтому исходники пакета исключены из Git.
- Локальная поставка KayKit - Adventurers Character Pack for Unity.unitypackage. Версия в имени отсутствует. SHA-256 D0530D86C173CE538ED214D87B35A78CFD66C1670FE84D56A752D9231A0247C8.
- Выборочный импорт через Tools/ImportKayKit.ps1. В проекте используются рыцарь, маг, меч, посох, аватар, текстуры и материалы. Помимо Idle, Running_A, 1H_Melee_Attack_Slice_Horizontal и Spellcast_Shoot подключены боковой бег, ходьба назад, уклонения, боевая стойка, реакция на урон, диагональный удар и поднятие посоха. MotionLibrary.Generate также подключает Take Damage из соответствующих наборов монстров.

## Monsters Ultimate Pack 04 Cute Series v1.0

- Локальная поставка Monsters Ultimate Pack 04 Cute Series v1.0.unitypackage. SHA-256 92335AA69A0D7867562D246BC3842ED030DECCBE850D4AF0C6EC757CEDFD1A55.
- Используются Spore, Scorpling, Golem Earth, Gloom, Grim Reaper и Scorpion King. Выборочный импорт копирует файлы моделей, текстур, материалов, контроллеров и префабов только из этих шести наборов.
- Локальные префабы для игры, материалы URP и контроллеры анимации создаются PrepareMonsters.Generate в Assets/ThirdParty/Monsters/Resources/Bestiary. Исходные ассеты и сгенерированные обёртки исключены из Git.
- Данные о покупке, странице продавца и лицензии конкретной копии не предоставлены. Перед распространением игры проверить условия поставки.
