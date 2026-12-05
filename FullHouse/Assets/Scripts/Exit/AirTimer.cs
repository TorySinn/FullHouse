using TMPro;
using UnityEngine;

// Табло «ДО ЭФИРА 09:59» над дверью «Выход»: идёт обратный отсчёт, на нуле мигает «00:00».
public class AirTimer : MonoBehaviour
{
    public float startSeconds = 599f;
    public TMP_FontAsset font;
    public Color color = new Color(1f, 0.25f, 0.15f);
    public float emission = 3f;
    public Vector2 box = new Vector2(0.75f, 0.2f);
    public float fontSize = 0.9f;

    private TextMeshPro tmp;
    private float left;
    private int shown = -1;

    void Start()
    {
        left = startSeconds;
        var go = new GameObject("Text", typeof(RectTransform));
        go.transform.SetParent(transform, false);
        tmp = go.AddComponent<TextMeshPro>();
        if (font != null) tmp.font = font;
        ((RectTransform)go.transform).sizeDelta = box;
        tmp.fontSize = fontSize; tmp.alignment = TextAlignmentOptions.Center; tmp.textWrappingMode = TextWrappingModes.NoWrap;
        var m = new Material(tmp.fontSharedMaterial); m.SetColor(ShaderUtilities.ID_FaceColor, color * emission); tmp.fontMaterial = m;
        tmp.color = color;
        Loc.Changed += Force;
    }

    void OnDestroy() { Loc.Changed -= Force; }
    private void Force() => shown = -1;

    void Update()
    {
        if (tmp == null) return;
        left = Mathf.Max(0f, left - Time.deltaTime);
        int s = Mathf.CeilToInt(left);
        if (s == 0) tmp.enabled = Mathf.Repeat(Time.time, 1f) < 0.6f;
        if (s == shown) return;
        shown = s;
        tmp.text = Loc.F("exit.timer", $"{s / 60:00}:{s % 60:00}");
    }
}
