# Живой крупье

Человек для катсцены `Intro`: белая рубашка с закатанными рукавами, чёрный жилет, красная бабочка, усы-карандаш как у манекена. Лопатка — отдельный префаб.

## Файлы

| Что | Где |
| --- | --- |
| Префабы | `Assets/Prefabs/CroupierHuman/CroupierHuman.prefab`, `CroupierRake.prefab` |
| Модели | `Assets/Models/CroupierHuman/CroupierHuman.fbx`, `CroupierRake.fbx` |
| Материалы (URP/Lit) | `Assets/Materials/CroupierHuman/M_Croupier_<Body, RakeWood, RakeBrass>.mat` |
| Текстуры 2048 px | `Assets/Textures/CroupierHuman/` |
| Настройки импорта и сборка | `Assets/Scripts/Editor/CroupierHumanSetup.cs` |
| Исходник (Blender) | `art/CroupierHuman/CroupierHuman.blend` |

Материалы и префабы пересобираются через **Tools → FullHouse → Build Croupier Human**.

## Размеры и ориентация

- Рост **1.79 м** вместе с причёской, лицом вдоль **+Z**, pivot — на полу между ступнями.
- Правая рука на **+X**, левая на −X. Руки опущены (A-поза).
- 20 115 треугольников (лимит 20 000 чуть превышен ради лица, согласовано художником), один материал. Лопатка — ещё 258 треугольников.
- Коллайдеров нет.

## Риг

Тип — **Generic**, 52 кости. Humanoid проверялся и не подошёл: при установке позы через аватар тело выкручивало. `Optimize Game Objects` выключен, кости доступны по имени.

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

- Оси костей заданы в Blender. **Поворачивать лучше вокруг мировых осей**: `bone.Rotate(Vector3.right, угол, Space.World)`.
- Руки над столом (проверенная поза): `RightUpperArm` и `LeftUpperArm` на −38° по мировой X, затем `RightLowerArm` и `LeftLowerArm` на −46°.
- Голова повернётся за героем костью `Head`. Глаза, волосы и усы следуют за ней. Воротник и бабочка остаются на груди. Костей челюсти и глаз нет.

## Лопатка

- `CroupierRake`: длина около **1.21 м**, латунная лопатка **16 × 2.5 см** на локальном Z = 1.14. Pivot — на рукояти, там где ладонь.
- В префабе крупье правая рука уже сжата в кулак, а внутри неё есть точка **`RightHand/RakeGrip`**.
- Поставить лопатку: сделать её дочерней к `RakeGrip` с нулевой локальной позицией и поворотом.

```csharp
var rake = Instantiate(rakePrefab, rakeGrip, false);
```

Направить лопатку на точку стола (например, на стопку фишек) поворотом кисти:

```csharp
for (int i = 0; i < 4; i++)
    rightHand.rotation = Quaternion.FromToRotation(rakeGrip.forward, target - rakeGrip.position) * rightHand.rotation;
```

Несколько повторов нужны, потому что `RakeGrip` смещён от оси кисти. Код проверен в тестовой сцене, ошибка наведения 0°. При цели далеко в сторону кисть может вывернуться, тогда сначала подвинуть руку.

## Что ещё не сделано

- Крупье **не поставлен** в сцену `Intro`: заменить пустое место за рулеткой и передать сгребание фишек руке с лопаткой.
- Готовой анимации нет: поза и движение задаются кодом, как и предлагалось в задаче.
- Зелёный козырёк не сделан: в задаче он по желанию.
- Проверено в пустой сцене Unity 6000.4.1f1: размеры, ориентация, кости, поза рук, кулак, лопатка и наведение. В самой сцене `Intro` и её свете не проверялось.
