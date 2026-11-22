using UnityEngine;

// Процарапанная надпись на поверхности (квад). Текст задаётся в игре (например, случайное время),
// текстура царапин генерируется на лету.
public class ScratchedText : MonoBehaviour
{
    public Renderer target;          // квад с прозрачным материалом
    public float height = 0.12f;     // высота надписи в метрах
    public Color exposed = new Color(0.95f, 0.82f, 0.62f);   // содранная древесина
    public Color dust = new Color(0.55f, 0.4f, 0.26f);

    private Texture2D tex;
    private Material mat;

    public void SetText(string text)
    {
        if (target == null) return;
        if (tex != null) Destroy(tex);
        tex = ScratchGen.ScratchedDigits(text, text.GetHashCode(), exposed, dust, out float aspect);
        if (mat == null) { mat = new Material(target.sharedMaterial); target.material = mat; }
        mat.SetTexture("_BaseMap", tex);
        mat.mainTexture = tex;
        target.transform.localScale = new Vector3(height * aspect, height, 1f);
        target.gameObject.SetActive(true);
    }

    void OnDestroy()
    {
        if (tex != null) Destroy(tex);
        if (mat != null) Destroy(mat);
    }
}
