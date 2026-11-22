# Фишки казино

Фишки «Золотого туза»: 5 номиналов на одном меше и готовые стопки для декора. Общий атлас 1024 px.

## Файлы

| Что | Где |
| --- | --- |
| Префабы | `Assets/Prefabs/CasinoChips/` |
| Модель | `Assets/Models/CasinoChips/CasinoChips.fbx` |
| Материалы (URP/Lit) | `Assets/Materials/CasinoChips/M_Chip_<номинал>.mat` |
| Атлас | `Assets/Textures/CasinoChips/CasinoChips_Atlas.png` |
| Настройки импорта и сборка | `Assets/Scripts/Editor/CasinoChipsSetup.cs` |
| Исходник (Blender) | `art/CasinoChips/CasinoChips.blend` |

Материалы и префабы пересобираются через **Tools → FullHouse → Build Casino Chips**.

## Префабы

Pivot — **центр низа**, лицо вдоль **+Y**. Фишка: Ø 39 мм, толщина 3.3 мм.

| Префаб | Что это | Высота | Треугольники | Лимит |
| --- | --- | --- | --- | --- |
| `Chip_<номинал>` | одна фишка | 3.3 мм | 144 | 150 |
| `ChipStack05_<номинал>` | стопка из 5 | 16.5 мм | 416 | 1 500 |
| `ChipStack10_<номинал>` | стопка из 10 | 33 мм | 736 | 1 500 |
| `ChipStack20_<номинал>` | стопка из 20 | 66 мм | 1 376 | 1 500 |

Номиналы: **1** белая, **5** красная, **25** зелёная, **100** чёрная, **500** фиолетовая с золотом. Всего 20 префабов.

Меш у всех номиналов общий. Номинал задаётся материалом через сдвиг атласа (`_BaseMap` offset), поэтому сменить его можно одной заменой `sharedMaterial`.
У материалов включён GPU Instancing.

## Установка

Высота сукна стола рулетки — 0.90, разметки — **0.9012**. Так как pivot внизу, позиция Y фишки равна высоте поверхности.

**Важно:** не ставьте префаб дочерним к старым `Chip`: у них масштаб `(0.039, 0.002, 0.039)`, и он исказит модель.

- **Декор у крупье:** заменить группы примитивов `Chip` стопками, Y = высота поверхности.
- **Фишка-награда в `PrizeDrawer`:** создать пустой объект без масштаба в локальной позиции `(0.02, 0.015, −0.12)`, перенести на него `ClickableNote` и
  `BoxCollider` (размер `(0.04, 0.006, 0.04)`, центр `(0, 0.0017, 0)`), добавить внутрь `Chip_25` и назначить объект в `BlackjackPuzzle.chip`.
- **Ставка на рулетке:** в `RoulettePuzzle.PlaceBet` заменить примитив на префаб:

```csharp
public GameObject betChipPrefab;

if (betChip == null)
{
    betChip = Instantiate(betChipPrefab, transform, false);
    betChip.name = "BetChip";
}
var cell = transform.Find("BetCells/Cell_" + n);
var pos = cell.localPosition + new Vector3(0.02f, 0f, -0.02f);
pos.y = 0.9012f;
betChip.transform.localPosition = pos;
```

Этот фрагмент не запускался: `RoulettePuzzle` находится в ветке `game`.

## Что ещё не сделано

- Фишки **не поставлены** в `Room2_Casino`.
- У префабов нет коллайдеров.
