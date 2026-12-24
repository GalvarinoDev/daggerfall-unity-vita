# Daggerfall Unity Vita

[English](README.md) | [Deutsch](README.de.md) | [Español](README.es.md) | [Français](README.fr.md) | [Italiano](README.it.md) | [Português](README.pt.md) | Русский | [中文](README.zh.md)

<p align="center"><img src="./.github/images/intro.png"></p>

Это порт [Daggerfall Unity](https://github.com/Interkarma/daggerfall-unity), открытого воссоздания The Elder Scrolls II: Daggerfall, для *PS Vita*.

Порт работает на собственном проигрывателе Unity для Vita, поэтому ничего не эмулируется. Код оригинального проекта перенесён на Unity 2018.2.19f1 и собирается через IL2CPP, а игра рисуется в родном разрешении 960x544. Большая часть данных игры заранее обработана на ПК в пакеты для Vita и лежит внутри VPK, поэтому загрузки короче, а памяти уходит меньше.

Это альфа-версия, так что ждите ошибок. Делайте копию сохранений перед обновлением.

## История версий

### v.0.5.1-alpha

- Когда «Сенсорный экран» выключен, палец на переднем экране уже не двигает камеру, и от касания задней панели вы не приседаете.
- «Сенсорный экран» можно включать и выключать в списке настроек меню паузы.
- Песня при запуске игры снова звучит в записи, потому что в 0.5.0 она могла прерываться.

<details>
<summary>Предыдущие версии</summary>

### v.0.5.0-alpha

- Один VPK (`DFU.vpk`, около 125 МБ) для всех языков. При первом запуске игра спросит, какой вам нужен, а позже его можно сменить в лаунчере или в меню паузы. Сохранения переключаются вместе с ним.
- Появился русский язык, в переводе Jagget. Китайская версия теперь использует перевод, графику и шрифт Pack Rat, а надписи на картинках меню сделаны заново во всех языках.
- Случайные персонажи заданий больше не носят одно и то же имя, а заказчики платят, когда вы к ним возвращаетесь. Спасибо DownTriangle и fatherfigure.
- Исправлены чёрный экран после выхода из здания, сохранения в городах из модов, которые не загружались, и ожидание от 5 до 10 минут на стартовом экране в некоторых сетях. Спасибо DownTriangle, fatherfigure и Jsjsjdjdusie.
- Стиль интерфейса и другие настройки больше не сбрасываются при каждом запуске. Спасибо snoman_003 и DownTriangle.
- Системная клавиатура открывается на вашем языке, а загадки и дворцовая стража принимают ответы на всех языках.
- Follow Road в меню транспорта (удерживать Круг), с Dragon Rider или без него.
- Новый дополнительный мод: Daggerfall Dungeon Variety от demifiend000.
- Новая настройка «Сенсорный экран», консоль с системной клавиатурой и поворот автокарты кнопками L и R.
- Музыка играет из собственных MIDI-песен игры, а код объединён с последней версией Daggerfall Unity.

### v.0.4.3-alpha

- Исправлена смерть персонажа сразу после перезапуска, которым игра освобождает память. Загрузка после него шла без паузы, и можно было утонуть раньше, чем город достроится. Спасибо DownTriangle за сообщение.
- Во время такого перезапуска экран загрузки остаётся на месте, если не считать короткого мигания. Раньше экран был чёрным около 15 секунд.
- Дистанция местности на Vita ограничена значением 1, потому что при больших значениях с модами не хватало памяти. Спасибо energy_underthesun за отчёт о сбое.
- Пока загружается движок, играет главная тема.
- Новый пункт в меню паузы: короткое нажатие вверх на крестовине может открывать автокарту вместо карты путешествий. Удержание открывает другую карту.

### v.0.4.2-alpha

- Исправлено зависание в городах после долгих покупок: картинка застывала, а музыка играла дальше. Меню оставляли в памяти мелкие текстуры, и удаление больше тысячи за раз подвешивало Vita. Спасибо DownTriangle за сообщение.
- Стиль интерфейса, выбранный через Select, сохраняется между запусками.
- В кольце действий появилась ячейка «Состояние» со сведениями о персонаже.
- Подходит только версия Daggerfall из Steam. Версии из GOG и с CD не работают.

### v.0.4.1-alpha

- Китайский: мелкий текст в быстром меню, кольце действий, окне стиля интерфейса, окне эффектов и окне управления больше не теряет черты иероглифов, а сведения о предмете в инвентаре теперь стоят в рамке под портретом. Длинные подсказки при создании персонажа снова помещаются на экран, поэтому видна кнопка завершения. Спасибо Lin за сообщения.
- Вернулись скалы и горы из World of Daggerfall. Их не было с версий 0.3.x.
- SphincterVision Snowless Swamp and Jungle (asphinctersayswhat) заменяет мою прежнюю бесснежную настройку для Vita: зимой земля и здания в болотах и джунглях остаются без снега, и вместо снегопада там идёт дождь. Если вы пользовались старой настройкой, включите новый мод на экране модов.
- VPK стал меньше: код для тестов больше не входит в игру.

### v.0.4.0-alpha

- Новое управление. Удерживайте L, чтобы открыть быстрое меню с оружием, заклинаниями и предметами, или вниз на крестовине, чтобы открыть кольцо действий: разговор, информация, взять, кража, отдых и карты. Кнопки влево и вправо на крестовине дают четыре горячие клавиши. См. [Управление](#управление). Новая раскладка есть и в руководстве на LiveArea.
- Кнопки Dragon Rider изменились под неё: R выпускает снаряд, а короткое нажатие L даёт взмах крыльев и ускорение. См. [Управление Dragon Rider](#управление-dragon-rider).
- VPK на португальском (Бразилия, `DFU-pt.vpk`) в переводе Equipe Adaga.
- С модами игра работает быстрее: в среднем 56 FPS вместо 49 на тех же 46 точках, а все загрузки вместе занимают 85 с вместо 150 с. См. [Производительность](#производительность).
- Добавлены 50 изменений из основного проекта Daggerfall Unity.
- Исправлено зависание, которое случалось, если много раз подряд применять одни и те же заклинания при множестве активных эффектов.
- Dragon Rider: сохранение, сделанное в полёте, возвращает вас на ту же высоту над землёй.
- Деревья, которых издалека всё равно не видно, больше не рисуются, и в лесах игра идёт быстрее.
- Чувствительность обзора по умолчанию выше. Её можно изменить в меню паузы.

### v.0.3.2-alpha

Китайский язык, два новых мода, новая раскладка крестовины и несколько исправлений.

- VPK на китайском (`DFU-zh.vpk`) в переводе Czy2007.
- Два новых мода, оба по умолчанию выключены: Dragon Rider (relentlessp0sitivity и Kamer) и Travel Options (Hazelnut). Включайте их кнопкой модов на экране настройки. Они тяжелы для Vita и могут снижать частоту кадров. См. [Управление Dragon Rider](#управление-dragon-rider).
- В китайском VPK сообщения Dragon Rider и его задание The Stolen Egg переведены на китайский. Строки, которых нет у переводчика, остаются на английском.
- Длинные сообщения вверху экрана переносятся на вторую строку. Раньше они уходили за оба края.
- Кнопка вправо на крестовине открывает карту путешествий, её удержание открывает автокарту, а кнопка вниз заставляет присесть или встать. Присесть по-прежнему можно и касанием задней панели.
- При самом крупном масштабе карты путешествий курсор выбирает то место, на которое указывает. Раньше выбиралось место на несколько строк ниже.
- С Dynamic Skies вокруг лун больше нет светлого прямоугольника, а далёкие холмы на горизонте снова рисуются перед восходящей луной.

### v.0.3.1-alpha

Исправления для переведённых версий и настройка частоты кадров.

- Новый пункт «Частота кадров» в меню паузы: зафиксируйте 30 FPS для ровного темпа или оставьте частоту без ограничения.
- Скорость CPU/GPU по умолчанию теперь быстрая. Быстрого режима без Wi-Fi больше нет, потому что Wi-Fi мог остаться выключенным после выхода из игры. Если он был у вас выбран, теперь включится обычный быстрый.
- Выход в меню паузы теперь всегда возвращает на титульный экран. Чтобы закрыть игру, используйте кнопку PS.
- В переведённых всплывающих окнах больше нет лишних вопросительных знаков, а длинные строки не выходят за экран.
- Буквы с диакритикой в мелком шрифте интерфейса больше не опускаются ниже строки.
- Испанский: заново сделанные надписи на картинках меню, испанский заголовок на карте рас, правки в книгах и вопросах о классе и несколько исправленных опечаток.

### v.0.3.0-alpha

Встроенные моды и ещё четыре языка.

- Французский, немецкий, итальянский и испанский, отдельный VPK для каждого языка. Переведены меню, книги, задания, диалоги, карта, изображения и субтитры роликов.
- В порт встроен 21 мод. Все выключены, пока вы не включите их кнопкой модов на экране настройки. См. [Моды](#моды).
- Экран настройки открывается при первом запуске, чтобы новые игроки нашли кнопку модов.
- Длинные переведённые надписи уменьшаются, чтобы поместиться в своё поле.
- Исправлена полоса цвета воды на дальних склонах при включённом World of Daggerfall - Terrain.
- На странице настроек видео «Частота кадров» больше не накладывается на кнопку закрытия.

### v.0.2.0-alpha

В основном более плавная игра: города строятся понемногу, пока вы идёте, скрытые жители больше не двигаются, песни повторяются без зависания, сборка мусора реже вызывает рывки, а камера движется ровнее.

### v.0.1.0-alpha

- Первый выпуск.

</details>

## Отказ от ответственности

Это неофициальный фанатский проект. Он не связан с Bethesda Softworks, Sony или Unity и не одобрен ими.

Чтобы играть, нужна своя копия Daggerfall. Версия для DOS бесплатна в [Steam](https://store.steampowered.com/app/1812390/The_Elder_Scrolls_II_Daggerfall/). Подходит только версия из Steam. Версии из GOG и с CD не работают.

Об ошибках порта сообщайте здесь, а не команде Daggerfall Unity.

## Установка

Нужна Vita с HENkaku или Enso, установленный [VitaShell](https://github.com/TheOfficialFloW/VitaShell/releases) и около 1 ГБ свободного места на `ux0:` для установки. После удаления VPK игра и её данные занимают около 0,8 ГБ.

- Скачайте `DFU.vpk` со страницы [Releases](https://github.com/GalvarinoDev/daggerfall-unity-vita/releases) и установите через VitaShell. В нём есть все языки: при первом запуске игра спросит, какой вам нужен, а позже его можно сменить кнопкой языка в лаунчере или в меню паузы. Если у вас уже стоит прежняя версия на любом языке, ставьте поверх: сохранения и настройки останутся.
- Установите Daggerfall для DOS на ПК. В Steam вам нужна папка `DF/DAGGER/ARENA2` внутри папки игры.
- Скопируйте папку `ARENA2` целиком на Vita, чтобы получилось так:

```
ux0:data/DaggerfallUnity/ARENA2
```

- Запустите игру с LiveArea. Загрузка движка может занять около минуты.

Руководство открывается кнопкой на экране LiveArea игры. В нём есть страницы порта на всех языках, оригинальное руководство 1996 года на английском и полное итальянское.

Игра хранит сохранения и настройки в `ux0:data/DaggerfallUnity/UserData`.

## Впервые в Daggerfall?

Эти материалы на английском.

- [Неофициальный FAQ по Daggerfall на UESP](https://en.uesp.net/wiki/Daggerfall:Unofficial_Daggerfall_FAQ) отвечает на большинство вопросов о заданиях, создании персонажа, навыках и заклинаниях.
- [Complete Daggerfall Unity Settings and Beginner's Guide 2026](https://www.youtube.com/watch?v=rv5-9PAu_OU) от Shpan: видеоруководство для новых игроков. Оно о версии для ПК, поэтому некоторые настройки на Vita выглядят иначе или отсутствуют.
- Ещё больше помощи есть в [вики](https://github.com/GalvarinoDev/daggerfall-unity-vita/wiki) этого проекта.

[![The Complete Daggerfall Unity Settings and Beginner's Guide 2026](https://img.youtube.com/vi/rv5-9PAu_OU/hqdefault.jpg)](https://www.youtube.com/watch?v=rv5-9PAu_OU)

## Управление

<p align="center"><img src="./.github/images/controls-ru.png"></p>
<p align="center"><img src="./.github/images/menus-ru.png"></p>
<p align="center"><img src="./.github/images/rings-ru.png"></p>

Новая игра начинается со скрытым интерфейсом. Удерживайте Select, выберите стиль интерфейса движением влево или вправо и отпустите. Игра запомнит выбор. В текстовом поле Треугольник снова открывает системную клавиатуру.

### Быстрое меню (удерживать L)

Удерживайте L, чтобы открыть кольцо с оружием, заклинаниями и предметами. Наведите правый стик на ячейку, а кнопкой R переключайтесь между оружием, заклинаниями и предметами. Если на странице больше восьми ячеек, остальные открывают кнопки вверх и вниз. Отпустите L, чтобы закрыть меню.

- Оружие: Крестик кладёт оружие в правую руку, Квадрат в левую. Повторное нажатие той же кнопки убирает его. Отдельная ячейка меняет оружие в руках местами.
- Заклинания: Крестик применяет заклинание. Квадрат назначает его на L, и дальше его можно применять коротким нажатием L. Книгу заклинаний открывает отдельная ячейка.
- Предметы: Крестик использует зелье или магический предмет. Квадрат на магическом предмете назначает его силу на L.
- Горячие клавиши: на любой странице нажмите влево или вправо на крестовине, чтобы назначить ячейку на клавишу 1 или 2, или удерживайте для клавиши 3 или 4. В игре теми же нажатиями вы применяете заклинание, достаёте оружие или пьёте зелье.

По умолчанию игра стоит на паузе, пока кольцо открыто. В меню паузы в пункте «Быстрое меню» можно выбрать реальное время или замедление.

### Кольцо действий (удерживать вниз на крестовине)

Удерживайте вниз на крестовине, чтобы открыть второе кольцо: разговор, информация, взять, кража, отдых, лист персонажа, карта путешествий и автокарта. Рядом показано, где вы находитесь, дата, ваше положение перед законом и здоровье. Наведите правый стик и отпустите кнопку, чтобы выбрать. Коротким нажатием вниз, как и раньше, можно присесть или встать.

### Управление Dragon Rider

Это относится только к моду Dragon Rider (по умолчанию он выключен). Без него кнопки работают так, как описано выше.

- Активируйте дракона в режиме кражи или взятия, чтобы сесть на него, или в режиме разговора, чтобы велеть ему следовать за вами, ждать или взять самоцвет. Сесть и слезть можно и через меню транспорта (удерживать Круг).
- R выпускает снаряд стихии вашего дракона. Короткое нажатие L даёт взмах крыльев и ускорение. Нажимайте снова и снова, чтобы не терять скорость. Удержание L по-прежнему открывает быстрое меню.
- Треугольник поднимает дракона выше, Крестик опускает.
- Короткое нажатие вниз на крестовине переключает зависание и полёт.
- Резко отклоните левый стик в сторону, чтобы увернуться. Отклоните дважды, чтобы сделать бочку.

## Моды

Vita не может загружать файлы `.dfmod` с ПК, поэтому каждый мод преобразован для неё. Включайте их кнопкой модов на экране настройки, до загрузки игры. Экран модов, Dragon Rider, Travel Options, а также статуи и храмы из Finding My Religion переведены на все языки. Остальной текст модов остаётся на английском.

Если мод не работает на Vita, скорее всего, это моя ошибка при преобразовании. Сообщайте об этом здесь, а не автору мода.

Я переупаковываю каждый мод для Vita и выпускаю его только внутри релизов этого порта, как необязательное дополнение. Текстуры переводятся в 256-цветную палитру Daggerfall или в форматы самой Vita и собираются в атласы, а модели, карты и прочие данные запекаются в пакеты порта. Исходные файлы модов я не распространяю. Все права остаются у авторов, и разрешение они дали только для этого порта (см. «Лицензия»).

Dragon Rider и Travel Options тяжелы для Vita и могут снижать частоту кадров.

<details>
<summary>Все моды и их авторы</summary>

| Мод | Версия | Авторы | Ссылки |
|---|---|---|---|
| Basic Roads | 1.3.1 | Hazelnut | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/134), [GitHub](https://github.com/ajrb/dfunity-mods) |
| Beautiful Cities of Daggerfall | 0.5.0 | carademono | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/720) |
| Beautiful Villages of Daggerfall | 1.4.2 | carademono | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/566), [GitHub](https://github.com/drcarademono/beautiful-villages) |
| Daggerfall Dungeon Variety | 1.3 | demifiend000 | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/1341) |
| Daggerfall Expanded Textures | 1.3.0 | Ninelan-Ruinar | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/307) |
| DET Harvestable Crops | 1.0.1 | carademono, Ninelan и TheLacus | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/882) |
| DIEP - Rosy's Resources | 1.1 | AlexanderSig, BenGamey974, PRAEst76 и RosyTheRascal | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/1053) |
| Distant Terrain of the World of Daggerfall | 3.69 | MaoDeVaca, на основе [Distant Terrain](https://www.nexusmods.com/daggerfallunity/mods/128) от Nystul | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/1284) |
| Dragon Rider | 1.1 | relentlessp0sitivity и Kamer (SquidKamer) | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/1334) |
| Dynamic Skies | 2.3.4 | BadLuckBurt и carademono | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/376), [GitHub](https://github.com/drcarademono/dynamic-skies) |
| Finding My Religion | 1.23 | Cliffworms, статуи: King of Worms | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/344) |
| Fixed Desert Architecture | 1.3.7 | Cliffworms | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/333) |
| Fixed Dungeon Exteriors | 1.4.4 | Cliffworms | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/225) |
| Low Poly Trees | 5 | Kamer (SquidKamer) | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/380) |
| Redguards of Hammerfell | 0.6 | WilhelmBlack | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/666) |
| RMB Resource Pack | 0.3.0 | много авторов; загрузка: Cliffworms, поддержка: carademono | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/528), [GitHub](https://github.com/drcarademono/rmb-resource-pack) |
| SphincterVision Snowless Swamp and Jungle | 1.2.1 | asphinctersayswhat | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/735) |
| Travel Options | 1.11 | Hazelnut | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/122), [GitHub](https://github.com/ajrb/dfunity-mods) |
| Vanilla Friendly Loading Screens | 1.1 | WilhelmBlack | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/838) |
| Windmills of Daggerfall | 2.2 | Kamer (SquidKamer) | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/33) |
| World of Daggerfall | 0.4.0 | команда World of Daggerfall: carademono, Cliffworms, JayH и Kamer; Location Loader: KABoissonneault и UncannyValley | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/249), [GitHub](https://github.com/drcarademono/world-of-daggerfall), [Location Loader](https://github.com/KABoissonneault/DFU-LocationLoader) |
| World of Daggerfall - Biomes | 0.4.0 | carademono и KABoissonneault | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/249), [GitHub](https://github.com/drcarademono/wod-biomes) |
| World of Daggerfall - Terrain | 1.5.0 | carademono, Freak2121, monobelisk и Ninelan | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/249), [GitHub](https://github.com/drcarademono/wod-terrain) |

У автора или руководителя каждого мода спросили разрешение. Если с автором не удалось связаться, но мод выпущен под лицензией MIT, он всё равно включён. Если вы сделали один из этих модов и хотите, чтобы его убрали из порта, откройте issue, и я его удалю.

Один мод сделан специально для Vita: Old Masters of Tamriel, набор картин из Wikimedia Commons, перешедших в общественное достояние.

Сильнее всего частоту кадров снижают World of Daggerfall - Terrain и Distant Terrain.

</details>

## Настройки света

<details>
<summary>Свет в подземельях, факелы и цвет огня</summary>

Эти настройки находятся в выпадающем списке меню паузы. При нажатии пункт переходит к следующему значению, и изменение действует сразу.

| Настройка | Значения | По умолчанию |
|---|---|---|
| Свет в подземельях | 30%, 50%, 70%, 100% | 100% |
| Свет огня (факелы и фонари) | 50%, 75%, 100%, 150%, 200% | 100% |
| Цвет огня | белый, слегка тёплый, тёплый, самый тёплый | белый |
| Дальность факела | 6 м, 9 м, 12 м | 6 м |

Значения по умолчанию соответствуют виду Daggerfall Unity на ПК.

</details>

## Производительность

<details>
<summary>Частота кадров и время загрузки</summary>

Измерено на одной PCH-1000 с версией 0.4.0. Бот на бегу обходил одни и те же 46 точек: подземелье, дикую местность и города Даггерфолл, Вэйрест и Сентинель (улицы в полдень и ночью, таверны, лавки и дворцы). Для каждой точки взят лучший из двух прогонов.

| | Без модов | Все моды |
|---|---|---|
| В среднем | 59 FPS | 56 FPS |
| Таверны, лавки, дворцы, подземелье | 60 FPS | 60 FPS |
| Улицы городов | 52-60 FPS | 31-60 FPS |
| Дикая местность | 46-60 FPS | 51-60 FPS |
| Все загрузки вместе | 81 с | 85 с |
| Самая долгая загрузка | 11 с | 11 с |

Для сравнения, версия 0.3.2 давала в среднем 58 FPS без модов и 49 FPS со всеми модами, а загрузки занимали в сумме 100 с и 150 с.

Ни один прогон не закончился сбоем. Скорость по умолчанию поднимает процессор до 444 МГц, повышает частоту графики и ограничивает яркость экрана. Это меняется в меню паузы, в пункте скорости CPU/GPU.

</details>

## Известные проблемы

- В китайской версии имена людей остаются на английском, как и в китайском переводе для ПК. Игра составляет их из английского списка имён.
- В замке Даггерфолл у некоторых дверей всё ещё бывают короткие подёргивания.
- Браузер и PlayStation Store не могут работать одновременно с игрой, потому что она использует расширенный режим памяти Vita.
- Заменённые ролики, Post Processing и шрифты TextMeshPro из Daggerfall Unity для ПК недоступны. Оригинальные ролики работают.

## Самостоятельная сборка

<details>
<summary>Как собрать</summary>

Поддержка Vita в Unity не распространяется открыто, поэтому нужна собственная лицензионная копия Unity 2018.2.19f1 с поддержкой сборки для PS Vita.

Скрипты в `vita/` написаны для Linux, где редактор работает через Proton, и пути в них придётся поправить под вашу систему. `vita/unity2017.sh` ожидает файл `vita/local.env` для конкретной машины, его нет в репозитории. Запечённых данных, отрендеренной музыки и части изображений там тоже нет, так что для свежей копии их нужно создать. Это ещё не проверено.

Закройте редактор Unity и выполните из корня репозитория:

```bash
vita/apply_settings.sh

# Запекание данных игры. Задайте ARENA2, если ваша копия лежит не там, где её ставит Steam.
export ARENA2=/path/to/ARENA2
for s in textures texfiles skies models blocks weapons maps mapdata blockdata images fonts strings books quests careers biogs locbooks; do
  vita/tools/bake_$s.sh
done
vita/tools/faction_bake.sh
vita/tools/namegen_bake.sh

# Музыка, собственным синтезатором Daggerfall Unity.
vita/tools/render_music.sh

# Сборка и упаковка vita/build/DFU.vpk.
vita/build.sh && python3 vita/tools/pack_vpk.py
```

Изменения файлов оригинала, нужные только для Vita, стоят внутри `#if UNITY_PSP2`, а исходные строки сохранены рядом, чтобы слияния с оригиналом легко читались. В этом помогает `vita/tools/guard_diff.py`. Ни преобразованных данных модов, ни их кода в репозитории нет, они есть только в VPK. Перед сборкой уберите `VITA_MODS`, `VITA_DRAGONRIDER` и `VITA_TRAVELOPTIONS` из `Assets/csc.rsp`. Сборка без них ещё не проверена.

`vita/bootmusic` собирает модуль, который играет главную тему во время загрузки движка и держит экран загрузки при перезапуске для освобождения памяти. Игра загружает его из своего пакета, плагин taiHEN не нужен.

</details>

## Благодарности

- Моей девушке. Порт появился потому, что она собиралась взять мою Vita с собой в поездку к семье на День благодарения.
- [Interkarma](https://github.com/Interkarma), Daggerfall Workshop и всем участникам Daggerfall Unity за [Daggerfall Unity](https://github.com/Interkarma/daggerfall-unity).
- Bethesda Softworks за The Elder Scrolls II: Daggerfall.

### Переводы

- Китайский: [Pack Rat (驮鼠汉化组)](https://www.nexusmods.com/daggerfallunity/mods/1523), пропуски заполнены [китайским переводом](https://www.nexusmods.com/daggerfallunity/mods/1418) [Czy2007](https://www.nexusmods.com/daggerfallunity/users/230972787)
- Французский: [Daneel53](https://www.nexusmods.com/daggerfallunity/users/6838829) ([GitHub](https://github.com/Daneel53)) и Pango, [French Daggerfall](https://www.nexusmods.com/daggerfallunity/mods/456)
- Немецкий: [Deepfighter](https://github.com/deepfighter) и Numenorean, [Daggerfall Deutsch](https://www.nexusmods.com/daggerfallunity/mods/826)
- Итальянский: [XSpettro101X](https://www.nexusmods.com/profile/XSpettro101X?gameId=2927), изображения и ролики: [Rotary00](https://www.nexusmods.com/profile/Rotary00), [Traduzione Italiana](https://www.nexusmods.com/daggerfallunity/mods/1182)
- Португальский (Бразилия): Equipe Adaga (Geavy, NecroBardo и Darkuby), загрузка: [Antony827](https://www.nexusmods.com/profile/Antony827?gameId=2927), [Tradução de Daggerfall Unity](https://www.nexusmods.com/daggerfallunity/mods/565)
- Русский: Jagget, на основе перевода Triplay и работы VorteX DrAgON, с благодарностью Alexium, [Daggerfall in Russian](https://www.nexusmods.com/daggerfallunity/mods/511)
- Испанский: [raulpuro](https://forums.dfworkshop.net/memberlist.php?mode=viewprofile&u=1633), часть строк: [NarrodRecandriall](https://github.com/Narrod-Dev), [испанский перевод](https://www.nexusmods.com/daggerfallunity/mods/1251)

Другие языки тоже можно добавить, если переводчики согласны. Если вы сделали перевод Daggerfall Unity и хотите видеть его на Vita, откройте здесь issue или напишите мне в Discord-сервере Lysandus' Tomb: DFU Fan Server.

### Авторы модов

Эти авторы разрешили перенести свои моды на Vita. Страница каждого мода указана в разделе [Моды](#моды).

[AlexanderSig](https://www.nexusmods.com/profile/alexandersig?gameId=2927), [BadLuckBurt](https://github.com/BadLuckBurt), [BenGamey974](https://en.uesp.net/wiki/User:Bengamey_974), [carademono](https://www.nexusmods.com/daggerfallunity/users/107697598) ([GitHub](https://github.com/drcarademono)), [Cliffworms](https://www.nexusmods.com/daggerfallunity/users/13821) ([GitHub](https://github.com/Cliffworms)), [Freak2121](https://www.nexusmods.com/daggerfallunity/users/1626563) ([GitHub](https://github.com/Freak2121)), [Hazelnut](https://github.com/ajrb), [JayH](https://github.com/JayH2971), [KABoissonneault](https://www.nexusmods.com/daggerfallunity/users/5856175) ([GitHub](https://github.com/KABoissonneault)), [Kamer (SquidKamer)](https://github.com/SquidKamer), [King of Worms](https://www.nexusmods.com/profile/KingOfWormsDFU?gameId=2927), [MaoDeVaca](https://www.nexusmods.com/daggerfallunity/users/98208923), [monobelisk](https://www.nexusmods.com/daggerfallunity/users/14045140) ([GitHub](https://github.com/monobelisk)), [Ninelan-Ruinar](https://www.nexusmods.com/daggerfallunity/users/39888770), [Nystul](https://www.nexusmods.com/daggerfallunity/users/91388288) ([GitHub](https://github.com/Nystul-the-Magician)), [PRAEst76](https://www.nexusmods.com/daggerfallunity/users/56241), [RosyTheRascal](https://www.nexusmods.com/daggerfallunity/users/50021166), [TheLacus](https://github.com/TheLacus), [UncannyValley](https://forums.dfworkshop.net/memberlist.php?mode=viewprofile&u=72) и [WilhelmBlack](https://www.nexusmods.com/profile/WilhelmBlack?gameId=2927).

### Помощь с портом

- [AJ](https://github.com/AJ170) и сервер PS Vita Forever.
- [Vwing](https://github.com/Vwing) за идеи из порта Daggerfall Unity для Android.
- [Kenney](https://www.kenney.nl) за набор [Input Prompts](https://kenney.nl/assets/input-prompts) (CC0). На нём основаны значки кнопок в быстром меню.
- [shoui520](https://github.com/shoui520) за [vita-agent-use](https://github.com/shoui520/vita-agent-use). Он позволяет ИИ-помощнику управлять Vita, и с его помощью шли нагрузочные тесты и диагностика на самой консоли: помощник ставил тестовые сборки, ночами гонял в них бота, а потом читал отчёты о сбоях и журналы частоты кадров. Игра размером примерно с Великобританию, и обойти всё самому невозможно. Так нашлось много сбоев и медленных мест, которые вручную было бы не найти.

## Лицензия

Код порта распространяется по лицензии MIT, как и сама Daggerfall Unity. См. [LICENSE](./LICENSE).

Лицензия относится только к коду. Она не распространяется на данные игры и на моды, преобразованные или нет, и ни того, ни другого в репозитории нет. Моды принадлежат их авторам, которые дали разрешение только для этого порта, поэтому тот, кто хочет использовать их в форке или где-то ещё, должен сначала спросить авторов.
