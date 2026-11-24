using System.Collections;
using TMPro;
using UnityEngine;

// Табло «Участник №7 — рейтинг N %»: растёт после загадок (признак шоу), при росте мигает.
public class RatingBoard : MonoBehaviour
{
    public TMP_Text text;
    public Transform bulbsRoot;
    public Color bulbColor = new Color(1f, 0.35f, 0.75f);

    private Renderer[] bulbs;
    private MaterialPropertyBlock block;
    private static readonly int Emission = Shader.PropertyToID("_EmissionColor");

    void Start()
    {
        // свой текст вместо LocalizedText — в нём число
        var lt = text != null ? text.GetComponent<LocalizedText>() : null;
        if (lt != null) Destroy(lt);
        block = new MaterialPropertyBlock();
        if (bulbsRoot != null) bulbs = bulbsRoot.GetComponentsInChildren<Renderer>();
        Loc.Changed += Refresh;
        if (BackroomRound.Instance != null) BackroomRound.Instance.RatingChanged += OnRise;
        Refresh();
    }

    void OnDestroy()
    {
        Loc.Changed -= Refresh;
        if (BackroomRound.Instance != null) BackroomRound.Instance.RatingChanged -= OnRise;
    }

    private void Refresh()
    {
        int r = BackroomRound.Instance != null ? BackroomRound.Instance.Rating : 82;
        if (text != null) text.text = Loc.F("room3.rating_f", r);
    }

    private void OnRise()
    {
        Refresh();
        StartCoroutine(Blink());
    }

    private IEnumerator Blink()
    {
        if (bulbs == null) yield break;
        for (int k = 0; k < 10; k++)
        {
            foreach (var b in bulbs)
            {
                if (b.sharedMaterial != null && b.sharedMaterial.name.Contains("Dead")) continue;
                block.SetColor(Emission, k % 2 == 0 ? bulbColor * 3f : Color.black);
                b.SetPropertyBlock(block);
            }
            yield return new WaitForSeconds(0.15f);
        }
        foreach (var b in bulbs) b.SetPropertyBlock(null);
    }
}
