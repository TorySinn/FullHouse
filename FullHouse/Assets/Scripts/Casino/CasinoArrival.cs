using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Появление героя в казино после затемнения в первой комнате: темнота, щелчок — прожектор
// бьёт прямо в героя, потом «Мотор!» — свет зала включается с миганием. Герой не понимает,
// как здесь оказался.
public class CasinoArrival : MonoBehaviour
{
    public Light followSpot;              // включается первым — прямо на героя
    public Renderer spotLens;             // светящееся «стекло» прожектора — видно, откуда бьёт свет
    public float headDownPitch = 50f;
    public float darkTime = 1.6f;
    public float spotOnlyTime = 2.2f;
    public string[] spotLines = { "hero.casino_wake1" };
    public string[] afterLines = { "hero.casino_wake2", "hero.casino_1", "hero.casino_2" };

    private readonly List<Light> lights = new List<Light>();
    private readonly List<float> baseI = new List<float>();
    private Color ambient;
    private PlayerMovement player;

    void Awake()
    {
        foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Exclude))
        {
            if (l == followSpot) continue;
            lights.Add(l); baseI.Add(l.intensity);
        }
        ambient = RenderSettings.ambientLight;
        Set(0f);
        if (followSpot != null) followSpot.enabled = false;
    }

    IEnumerator Start()
    {
        player = FindAnyObjectByType<PlayerMovement>();
        if (player != null) player.isChained = true;
        if (ScreenFader.Instance != null) ScreenFader.Instance.SetBlack(true);
        if (spotLens != null) spotLens.enabled = false;

        // голова опущена: герой видит себя в круге света, потом поднимает взгляд
        var cam = Camera.main;
        var look = cam != null ? cam.GetComponent<CameraLookController>() : null;
        if (look != null) look.enabled = false;
        if (cam != null) cam.transform.localRotation = Quaternion.Euler(headDownPitch, 0f, 0f);

        yield return new WaitForSeconds(darkTime);
        // щелчок — прожектор на героя
        if (ScreenFader.Instance != null) ScreenFader.Instance.SetBlack(false);
        if (followSpot != null) followSpot.enabled = true;
        if (spotLens != null) spotLens.enabled = true;
        Sfx.Play("light_on", followSpot != null ? followSpot.transform.position : (Vector3?)null);
        yield return new WaitForSeconds(0.8f);
        foreach (var k in spotLines) Hero.Think(k);
        yield return new WaitForSeconds(spotOnlyTime);

        // «Мотор!» — зал; герой поднимает голову
        StartCoroutine(HeadUp(cam, 1.8f));
        float[] seq = { 0.45f, 0f, 0.85f, 0.25f, 0.7f, 0.1f, 1f };
        float[] wait = { 0.12f, 0.32f, 0.09f, 0.14f, 0.07f, 0.2f, 0f };
        Sfx.Play2D("light_on", 1f, 0.85f);
        for (int s = 0; s < seq.Length; s++) { Set(seq[s]); yield return new WaitForSeconds(wait[s]); }

        yield return new WaitForSeconds(1.0f);
        if (cam != null) cam.transform.localRotation = Quaternion.identity;
        if (look != null) look.enabled = true;
        if (player != null) player.isChained = false;
        foreach (var k in afterLines) Hero.Think(k);
    }

    private IEnumerator HeadUp(Camera cam, float time)
    {
        if (cam == null) yield break;
        for (float t = 0; t < 1f; t += Time.deltaTime / time)
        {
            cam.transform.localRotation = Quaternion.Euler(Mathf.Lerp(headDownPitch, 0f, Mathf.SmoothStep(0, 1, t)), 0f, 0f);
            yield return null;
        }
        cam.transform.localRotation = Quaternion.identity;
    }

    private void Set(float k)
    {
        for (int i = 0; i < lights.Count; i++) if (lights[i] != null) lights[i].intensity = baseI[i] * k;
        RenderSettings.ambientLight = ambient * Mathf.Lerp(0.02f, 1f, k);
    }

    void OnDestroy() { RenderSettings.ambientLight = ambient; }
}
