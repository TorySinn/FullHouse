using TMPro;
using UnityEngine;

// Надпись в мире (TextMeshPro 3D), создаётся при старте игры из ключа Loc и меняется вместе с языком.
// Нужна там, где TMP, созданный из редактора скриптом, теряет смещение при сохранении сцены:
// здесь текст живёт в нуле этого объекта, а позицию задаёт сам объект.
public class RuntimeLabel : MonoBehaviour
{
    public string key;
    public float fontSize = 1f;
    public Vector2 box = new Vector2(1f, 0.3f);
    public Color color = Color.black;
    public float emission = 0f;            // >0 — светится (неон, табличка «ВЫХОД»)
    public FontStyles style = FontStyles.Bold;
    public TMP_FontAsset font;

    private TextMeshPro tmp;

    void Start()
    {
        var go = new GameObject("Text", typeof(RectTransform));
        go.transform.SetParent(transform, false);
        tmp = go.AddComponent<TextMeshPro>();
        if (font != null) tmp.font = font;
        ((RectTransform)go.transform).sizeDelta = box;
        tmp.fontSize = fontSize; tmp.color = color; tmp.fontStyle = style;
        tmp.alignment = TextAlignmentOptions.Center; tmp.textWrappingMode = TextWrappingModes.Normal;
        // не влезает в рамку (русские строки длиннее) — шрифт уменьшается, но не больше чем вчетверо
        tmp.enableAutoSizing = true; tmp.fontSizeMax = fontSize; tmp.fontSizeMin = fontSize * 0.25f;
        if (emission > 0f)
        {
            var m = new Material(tmp.fontSharedMaterial);
            m.SetColor(ShaderUtilities.ID_FaceColor, color * emission);
            tmp.fontMaterial = m;
        }
        Refresh();
        Loc.Changed += Refresh;
    }

    void OnDestroy() { Loc.Changed -= Refresh; }

    private void Refresh() { if (tmp != null) tmp.text = Loc.T(key); }
}
