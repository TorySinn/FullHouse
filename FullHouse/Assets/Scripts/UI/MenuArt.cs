using UnityEngine;
using UnityEngine.UI;

// Картинки художника для меню (#36 ячейки сохранений, #37 настройки и пауза).
// Ассет — Assets/Resources/MenuArt.asset, его берут панели, которые строятся кодом
// (SaveSlotsPanel, SettingsPanel, SettingRow, PauseMenu), — так не надо править копии префабов во всех сценах.
// Все картинки ×2 к экрану 1920×1080, поэтому в Image — Pixels Per Unit Multiplier = 2.
[CreateAssetMenu(menuName = "FullHouse/Menu Art")]
public class MenuArt : ScriptableObject
{
    [Header("Ячейки сохранений (#36)")]
    public Sprite slot, slotHover, slotEmpty, slotEmptyHover, slotsPanel;
    public Sprite[] roomIcons = new Sprite[4];   // по порядку SaveSystem.Rooms

    [Header("Настройки и пауза (#37)")]
    public Sprite settingsWindow, pauseWindow, tab, tabSelected, divider;
    public Sprite arrowLeft, arrowLeftHover, arrowRight, arrowRightHover;

    private static MenuArt cached;
    private static bool loaded;
    public static MenuArt I
    {
        get
        {
            if (!loaded) { cached = Resources.Load<MenuArt>("MenuArt"); loaded = true; }
            return cached;
        }
    }

    // Картинка художника в Image: 9-slice (если есть границы), масштаб ×2.
    public static void Apply(Image img, Sprite s, bool sliced = true)
    {
        if (img == null || s == null) return;
        img.sprite = s;
        img.color = Color.white;
        img.type = sliced && s.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
        img.pixelsPerUnitMultiplier = 2f;
        img.fillCenter = true;
    }
}
