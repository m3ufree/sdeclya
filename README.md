# Стеклянное зимой — карта для VAZ Crash Test Simulator 2

Карта собрана из официального `CreatingMap - Project 1.4` и low-poly набора **Low-Poly Winter Village & Christmas Market Kit** (CC0, Code-Built Props).

## Открытие в Unity

1. Установите Unity **6000.0.84f1** с Android/iOS Build Support.
2. Откройте эту папку как Unity-проект.
3. Откройте `Assets/Steklyannoye - Winter Map/Steklyannoye - Scene.unity`.
4. При первом открытии или через меню **Steklyannoye → Setup Scene** модель автоматически разместится под `static_parent`.
5. Откройте **Map Tools → Map Tools Window**, выберите `Steklyannoye Winter` и нажмите **Build for Android** или **Build for iOS**.
6. Готовый ZIP находится в `MapsBuilds`; установите его в игре через **Maps → Additionally → Select zip**.

`SteklyannoyeSceneSetup` вызывается также автоматически перед сборкой карты через Map Tools, поэтому в AssetBundle попадут модель, материалы и текстуры.

## Состав карты

- заснеженная территория 64 × 64 м;
- главная дорога и центральная площадь;
- деревянные домики и пекарня;
- ёлка, фонари, заборы, скамейки и замёрзший пруд;
- табличка «СТЕКЛЯННОЕ» на въезде;
- `static_parent`, `spawn_point`, точки респавна и границы карты.

## Лицензия модели

Модели: [Low-Poly Winter Village & Christmas Market Kit](https://leftitrunning.itch.io/winter-village-christmas-market-kit), CC0 1.0. Исходный Blender-файл и FBX включены в проект. Полный текст лицензии — `Assets/Steklyannoye - Winter Map/MODEL_LICENSE.txt`.
