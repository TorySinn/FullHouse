# Люди господина К.

Громилы для катсцены `Intro` и финала: федора, длинное двубортное пальто ниже колен, поднятый воротник, тёмный шарф, кожаные перчатки. Лицо хмурое (брови сдвинуты, прищур), со щетиной и шрамом на левой щеке, в тени полей шляпы. В левом ухе серебряное кольцо. Оружия нет.

## Файлы

| Что | Где |
| --- | --- |
| Префабы | `Assets/Prefabs/MrKMan/MrKMan_<Black, Charcoal, Brown, Slate>.prefab` |
| Модель | `Assets/Models/MrKMan/MrKMan.fbx` |
| Материалы (URP/Lit) | `Assets/Materials/MrKMan/` |
| Текстуры 2048 px | `Assets/Textures/MrKMan/` |
| Настройки импорта и сборка | `Assets/Scripts/Editor/MrKManSetup.cs` |
| Исходник (Blender) | `art/MrKMan/MrKMan.blend` |

Материалы и префабы пересобираются через **Tools → FullHouse → Build Mr K Men**.

## Размеры и ориентация

- Рост **1.92 м**, со шляпой **1.98 м** (поля шляпы 0.30 м, шляпа низко надвинута на лоб), ширина по рукам 1.00 м. Лицом вдоль **+Z**, pivot — на полу между ступнями.
- Правая рука на **+X**, левая на −X. Руки опущены (A-поза).
- 19 114 треугольников при лимите 20 000. Коллайдеров нет.

## Варианты

Меш один, материалов три: тело, пальто, шляпа. Текстура сукна нейтральная, цвет задаёт `Base Color` материала, поэтому оттенок можно менять прямо в материале.

| Префаб | Пальто | Шляпа |
| --- | --- | --- |
| `MrKMan_Black` | чёрное | чёрная |
| `MrKMan_Charcoal` | тёмно-серое | чёрная |
| `MrKMan_Brown` | тёмно-коричневое | коричневая |
| `MrKMan_Slate` | сине-серое | тёмно-серая |

## Риг

Тип — **Generic**, 52 кости, те же имена, что у живого крупье. Humanoid не ставил: у крупье с этим скелетом он выкручивал тело из A-позы, поэтому готовые Humanoid-анимации напрямую не подойдут. `Optimize Game Objects` выключен, кости доступны по имени.

```text
Hips
  Spine > Chest > UpperChest
    Neck > Head
    LeftShoulder / RightShoulder
      <Side>UpperArm > <Side>LowerArm > <Side>Hand
        <Side>Thumb|Index|Middle|Ring|Little + Proximal > Intermediate > Distal
  LeftUpperLeg / RightUpperLeg
    <Side>LowerLeg > <Side>Foot > <Side>Toes
```

Шляпа, голова и глаза идут за костью `Head`. Поднятый воротник остаётся на `UpperChest`. Полы пальто следуют за бёдрами и расходятся при шаге.

## Позы

Поворачивать лучше вокруг мировых осей, пока человек стоит лицом вдоль +Z. Если он повёрнут, ось брать из `transform.right`.

Держит под руку (проверено):

```csharp
var axis = man.transform.right;
upperArm.Rotate(axis, -34f, Space.World);
lowerArm.Rotate(axis, -72f, Space.World);
```

Шаг (проверено на 24°):

```csharp
leftUpperLeg.Rotate(axis, -24f, Space.World);
rightUpperLeg.Rotate(axis, 24f, Space.World);
rightLowerLeg.Rotate(axis, 19f, Space.World);
```

## Что ещё не сделано

- Человек **не поставлен** в сцену `Intro`.
- Готового цикла ходьбы нет: в заказе он по желанию, позы задаются кодом.
- Лицо у всех четырёх одно, различаются пальто и шляпа.
- Проверено в пустой сцене Unity 6000.4.1f1: размеры, материалы, четыре варианта, силуэт в контровом свете, поза «под руку», шаг и вид с 40 см. В самой сцене `Intro` и её свете не проверялось.
