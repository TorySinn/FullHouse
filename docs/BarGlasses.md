# Бокалы и украшения для загадки бара

Набор для загадки «Что я пил в ту ночь?» в `Room2_Casino`: 8 бокалов, 7 украшений, диск жидкости и след помады.
Одна общая текстура 512 px и три материала.

## Файлы

| Что | Где |
| --- | --- |
| Префабы | `Assets/Prefabs/BarGlasses/` |
| Модель | `Assets/Models/BarGlasses/BarGlasses.fbx` |
| Материалы (URP/Lit) | `Assets/Materials/BarGlasses/` |
| Текстура | `Assets/Textures/BarGlasses/BarGlasses_Atlas.png` |
| Настройки импорта и сборка | `Assets/Scripts/Editor/BarGlassesSetup.cs` |
| Исходник (Blender) | `art/BarGlasses/BarGlasses.blend` |

Материалы и префабы пересобираются через **Tools → FullHouse → Build Bar Glasses**.

| Материал | На чём |
| --- | --- |
| `M_BarGlass` | бокалы и лёд, прозрачный |
| `M_BarGarnish` | остальные украшения, непрозрачный |
| `M_BarOverlay` | жидкость и след помады, прозрачный |

## Бокалы

Префабы `Glass_<Имя>`. Pivot — центр донышка. Размеры в метрах.

| Префаб | Ø × высота, см | Треугольники | Кромка: высота | Кромка: радиус | Дно внутри | Жидкость: высота | Жидкость: радиус |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `Glass_Highball` | 7 × 15 | 784 | 0.150 | 0.0338 | 0.0120 | 0.0534 | 0.0312 |
| `Glass_Rocks` | 9 × 9 | 784 | 0.090 | 0.0429 | 0.0210 | 0.0417 | 0.0395 |
| `Glass_Martini` | 12 × 17 | 1344 | 0.170 | 0.0592 | 0.1045 | 0.1241 | 0.0191 |
| `Glass_Wine` | 8 × 20 | 1568 | 0.200 | 0.0322 | 0.0925 | 0.1247 | 0.0351 |
| `Glass_Flute` | 5 × 23 | 1456 | 0.230 | 0.0218 | 0.1060 | 0.1432 | 0.0199 |
| `Glass_Coupe` | 11 × 14 | 1344 | 0.140 | 0.0541 | 0.1005 | 0.1124 | 0.0338 |
| `Glass_Shot` | 4.5 × 6 | 784 | 0.060 | 0.0211 | 0.0170 | 0.0299 | 0.0178 |
| `Glass_Mug` | 8 × 15, с ручкой 12.2 | 924 | 0.150 | 0.0382 | 0.0140 | 0.0548 | 0.0350 |

Ручка кружки направлена на +X.

## Точки крепления

В каждом префабе бокала есть три дочерних объекта. Украшение ставится дочерним к точке с нулевой локальной позицией и поворотом:

| Точка | Где | Для чего |
| --- | --- | --- |
| `Anchor_Rim` | на кромке со стороны −X, локальная +Z смотрит наружу | `Garnish_Lemon` |
| `Anchor_Inside` | центр дна внутри | остальные украшения |
| `Anchor_Liquid` | уровень жидкости, масштаб уже подогнан под бокал | `Liquid_Disc` |

```csharp
var item = Instantiate(garnishPrefab, glass.transform.Find("Anchor_Inside"), false);
```

### Подключение к `BarPuzzle`

Порядок префабов совпадает с enum: `glassPrefabs` по `GlassType`, `garnishPrefabs` по `Garnish` (индекс 0, `None`, пустой).

**Важно:** сейчас `BarPuzzle.BuildGlasses` ставит каждое украшение в `(0, rimY, 0)`. Для префабов этого набора так нельзя:
у большинства pivot внизу, и они повиснут над бокалом. Нужно ставить их в точки крепления:

```csharp
// вместо Instantiate(glassPrefab, go.transform, false);
var glassInstance = Instantiate(glassPrefab, go.transform, false);

// при установке украшения из префаба:
var anchorName = d.garnish == Garnish.Lemon ? "Anchor_Rim" : "Anchor_Inside";
Instantiate(gp, glassInstance.transform.Find(anchorName), false);
```

`glassInstance` нужно объявить до ветки `if (glassPrefab != null)`, а для заглушек оставить старый вариант.

## Украшения

| Префаб | Pivot | Треугольники | Подходит |
| --- | --- | --- | --- |
| `Garnish_Olive` | нижний конец шпажки | 388 | Martini, Rocks, Coupe |
| `Garnish_Lemon` | центр дольки, кромка входит в прорезь | 92 | все |
| `Garnish_Cherry` | низ ягоды | 274 | все, кроме Shot |
| `Garnish_Umbrella` | нижний конец палочки | 60 | Highball, Mug, Rocks, Coupe |
| `Garnish_Mint` | основание веточки | 114 | Highball, Rocks, Mug, Coupe |
| `Garnish_Ice` | центр на дне | 132 | Rocks, Highball, Mug |
| `Garnish_Straw` | нижний конец | 208 | Highball, Mug, Rocks |

Шпажка, зонтик и трубочка наклонены к локальной +Z. Лёд шириной около 6 см не помещается в Shot и Flute.
Колонка «Подходит» — рекомендация по размеру. Все сочетания по отдельности не проверялись.

## Жидкость и помада

`Liquid_Disc` — плоский диск радиусом 0.05. Цвет задаётся кодом:

```csharp
var disc = Instantiate(liquidPrefab, glass.transform.Find("Anchor_Liquid"), false);
var block = new MaterialPropertyBlock();
block.SetColor("_BaseColor", new Color(0.32f, 0.02f, 0.05f, 0.85f));
disc.GetComponent<MeshRenderer>().SetPropertyBlock(block);
```

`Lipstick_<Имя>` — наклейка под форму конкретного бокала, со стороны −Z. Поставить дочерней к бокалу с нулевой
локальной позицией и поворотом:

```csharp
Instantiate(lipstickPrefab, glass.transform, false);
```

## Что ещё не сделано

- Набор **не поставлен** в `Room2_Casino`: заглушки в `Bar/Puzzle_Glasses` не тронуты.
- Выбор напитков, бокалов и цен делает код загадки.
- У объектов нет коллайдеров, для кликов их нужно добавить.
- Прозрачные объекты сортируются Unity по расстоянию, при близком пересечении слоёв порядок может меняться.
