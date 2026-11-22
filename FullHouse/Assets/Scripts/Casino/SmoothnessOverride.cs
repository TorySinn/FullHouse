using UnityEngine;

// Приглушить блики поверхности только в этой сцене, не меняя материал художника
// (зеркало за полками бара бликовало от люстры ярким пятном).
public class SmoothnessOverride : MonoBehaviour
{
    public Renderer[] renderers;
    [Range(0f, 1f)] public float smoothness = 0.85f;
    public Color tint = new Color(0.45f, 0.42f, 0.4f);   // старое тёмное зеркало

    void Awake()
    {
        var block = new MaterialPropertyBlock();
        foreach (var r in renderers)
        {
            if (r == null) continue;
            r.GetPropertyBlock(block);
            block.SetFloat("_Smoothness", smoothness);
            block.SetColor("_BaseColor", tint);
            r.SetPropertyBlock(block);
        }
    }
}
