using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Вступительная катсцена (сцена Intro, между меню и первой комнатой):
// ночь в «Золотом тузе» — последняя ставка, мимо, крупье забирает фишки; в дверях чёрные
// силуэты людей господина К., героя хватают под руки и уводят из зала. Темнота → пробуждение в камере.
// Вид глазами героя, мысли — субтитрами (Loc: intro.*). Пробел / Esc / Enter — пропустить.
public class IntroCutscene : MonoBehaviour
{
    public Camera cam;
    public string nextScene = "SampleScene";

    [Header("Рулетка")]
    public Transform rotor;               // RouletteWheel/Rotor (крутится по локальной Y, «+» — по часовой)
    public Transform ball;                // RouletteWheel/Ball (координаты — в системе колеса)
    public Transform heroChips;           // последняя стопка героя на 17
    public TMP_Text resultBoard;
    public Transform rake;                // лопатка крупье: тянется к стопке и сгребает её
    public int heroNumber = 17, resultNumber = 25;

    [Header("Люди господина К.")]
    public Transform[] silhouettes;       // 0,1 — хватают под руки; остальные стоят в дверях
    public Transform door;
    public Vector3 doorHinge = new Vector3(-1f, 1.6f, -7f);
    public Light doorwayLight;            // контровой свет из коридора — силуэты чёрные на ярком
    public Transform hallLights;          // свет зала приглушается, когда «всё кончено»

    [Header("Ключевые точки (мир)")]
    public Vector3 seatEye = new Vector3(-0.9f, 1.45f, -0.4f);
    public Vector3 doorway = new Vector3(0f, 1.6f, -7f);

    private static readonly int[] WheelOrder = { 0, 32, 15, 19, 4, 21, 2, 25, 17, 34, 6, 27, 13, 36, 11, 30, 8, 23, 10, 5, 24, 16, 33, 1, 20, 14, 31, 9, 22, 18, 29, 7, 28, 12, 35, 3, 26 };
    private const float Step = 360f / 37f;
    private bool leaving;
    private float shake;
    private Vector3 camPos; private Quaternion camRot;

    IEnumerator Start()
    {
        if (croupierAnim == null) AimRake(rakeRestTarget);
        else if (rake != null) rake.localPosition = Vector3.zero;
        Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
        foreach (var s in silhouettes) if (s != null) s.gameObject.SetActive(false);
        if (doorwayLight != null) doorwayLight.enabled = false;
        if (resultBoard != null) resultBoard.text = "";
        if (ScreenFader.Instance != null) ScreenFader.Instance.SetBlack(true);

        // 1. Последняя ставка
        var chips = heroChips != null ? heroChips.position : seatEye + Vector3.forward;
        SetCam(seatEye + new Vector3(0.25f, 0.2f, -0.35f), chips);
        yield return new WaitForSeconds(0.6f);
        if (ScreenFader.Instance != null) ScreenFader.Instance.FadeIn();
        Hero.Think("intro.1");
        yield return Move(seatEye, chips, 4.5f);

        // 2. Колесо
        Hero.Think("intro.2");
        var wheel = rotor != null ? rotor.parent.position : chips;
        StartCoroutine(Move(seatEye + new Vector3(0.6f, 0.05f, 0.35f), wheel + Vector3.up * 0.05f, 2.5f));
        yield return Spin(6.5f);
        if (resultBoard != null) resultBoard.text = "<color=#e0302a>" + resultNumber + "</color>";
        Hero.Think("intro.3");
        yield return Hold(2.2f);

        // 3. Крупье забирает фишки, всё кончено
        StartCoroutine(Move(seatEye + new Vector3(0.05f, 0.1f, 0.1f), chips + new Vector3(0.1f, -0.05f, 0.25f), 2.5f));
        yield return Rake(heroChips, 1.6f);
        Hero.Think("intro.4");
        StartCoroutine(Dim(0.55f, 3f));
        yield return Hold(4.5f);

        // 4. Обернулся: в дверях — они
        if (door != null) StartCoroutine(SwingDoor(-95f, 1.2f));
        if (doorwayLight != null) doorwayLight.enabled = true;
        for (int i = 0; i < silhouettes.Length; i++) if (silhouettes[i] != null) silhouettes[i].gameObject.SetActive(true);
        if (croupierAnim != null) croupierAnim.SetTrigger("Watch");   // крупье выпрямляется и смотрит
        var look = doorway + Vector3.down * 0.2f;
        // встаёт и делает шаг в сторону от своего стула — иначе спинка с пиджаком закрывает кадр
        yield return Move(seatEye + new Vector3(-0.5f, 0.2f, -0.65f), look, 2.2f);
        Hero.Think("intro.5");
        yield return Hold(1.2f);
        // идут к герою; двое — к нему, остальные остаются в проёме
        yield return Approach(4.2f);

        // 5. Хватают
        Hero.Think("intro.6");
        shake = 0.06f;
        yield return Grab(1.0f);

        // 6. Уводят из зала
        yield return Drag(5.5f);
        foreach (var amb in FindObjectsByType<AmbientSound>(FindObjectsInactive.Exclude)) amb.FadeOut(1.5f);
        if (ScreenFader.Instance != null) ScreenFader.Instance.SetBlack(true);
        yield return new WaitForSeconds(1.6f);
        Leave();
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (!leaving && kb != null && (kb.spaceKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
        {
            leaving = true;
            StopAllCoroutines();
            if (ScreenFader.Instance != null) ScreenFader.Instance.FadeOut(() => SceneManager.LoadScene(nextScene));
            else SceneManager.LoadScene(nextScene);
        }
    }

    void LateUpdate()
    {
        if (cam == null) return;
        Vector3 jitter = shake > 0f ? new Vector3(Mathf.PerlinNoise(Time.time * 9f, 0f) - 0.5f, Mathf.PerlinNoise(0f, Time.time * 9f) - 0.5f, 0f) * shake : Vector3.zero;
        cam.transform.SetPositionAndRotation(camPos + camRot * jitter, camRot * Quaternion.Euler(jitter.y * 40f, jitter.x * 40f, jitter.x * 20f));
    }

    private void Leave()
    {
        if (leaving) return;
        leaving = true;
        SceneManager.LoadScene(nextScene);
    }

    // ---------- камера ----------

    private void SetCam(Vector3 pos, Vector3 target)
    {
        camPos = pos;
        camRot = Quaternion.LookRotation(target - pos);
    }

    private IEnumerator Move(Vector3 pos, Vector3 target, float time)
    {
        Vector3 p0 = camPos; Quaternion r0 = camRot;
        Quaternion r1 = Quaternion.LookRotation(target - pos);
        for (float t = 0; t < 1f; t += Time.deltaTime / time)
        {
            float k = Mathf.SmoothStep(0, 1, t);
            camPos = Vector3.Lerp(p0, pos, k); camRot = Quaternion.Slerp(r0, r1, k);
            yield return null;
        }
        camPos = pos; camRot = r1;
    }

    private IEnumerator Turn(Vector3 target, float time) => Move(camPos, target, time);

    private IEnumerator Hold(float time) { yield return new WaitForSeconds(time); }

    // ---------- рулетка ----------

    private static Vector3 BallPos(float betaDeg, float r, float h)
    {
        float b = betaDeg * Mathf.Deg2Rad;
        return new Vector3(Mathf.Sin(b) * r, h, Mathf.Cos(b) * r);
    }

    private IEnumerator Spin(float T)
    {
        if (rotor == null || ball == null) { yield return new WaitForSeconds(T); yield break; }
        const float trackR = 0.494f, trackH = 0.101f, pocketR = 0.368f, pocketH = 0.057f;
        float w0 = 2f * 360f / T * 1.5f, k = w0 / T, W0 = rotor.localEulerAngles.y;
        float pocket = System.Array.IndexOf(WheelOrder, resultNumber) * Step;
        float lockAt = T * 0.72f, b0 = 900f, kb = b0 / (T * 1.1f);
        float betaLock = W0 + w0 * lockAt - 0.5f * k * lockAt * lockAt + pocket;
        float B0 = betaLock + (b0 * lockAt - 0.5f * kb * lockAt * lockAt);
        var roll = Sfx.Loop("roulette_roll", ball, 1f, false);
        float rollVol = roll != null ? roll.volume : 0f;
        int bounces = 0;
        for (float t = 0; t < T; t += Time.deltaTime)
        {
            if (roll != null) { float s = t < lockAt ? 1f - 0.6f * t / lockAt : 0f; roll.volume = rollVol * s; roll.pitch = 0.7f + 0.5f * s; }
            if (bounces < 4 && t > lockAt - 0.8f + bounces * 0.22f) { bounces++; Sfx.Play("ball_drop", ball.position, 1f - bounces * 0.18f, 1.2f); }
            float W = W0 + w0 * t - 0.5f * k * t * t;
            rotor.localEulerAngles = new Vector3(0, W, 0);
            if (t < lockAt)
            {
                float drop = Mathf.InverseLerp(lockAt - 0.8f, lockAt, t);
                float hop = drop > 0f && drop < 1f ? Mathf.Abs(Mathf.Sin(t * 25f)) * 0.012f : 0f;
                ball.localPosition = BallPos(B0 - (b0 * t - 0.5f * kb * t * t), Mathf.Lerp(trackR, pocketR, drop), Mathf.Lerp(trackH, pocketH, drop) + hop);
            }
            else
            {
                float wob = Mathf.Sin((t - lockAt) * 40f) * 4f * Mathf.Exp(-(t - lockAt) * 4f);
                ball.localPosition = BallPos(W + pocket + wob, pocketR, pocketH);
            }
            yield return null;
        }
        if (roll != null) Destroy(roll.gameObject);
    }

    // ---------- живой крупье (модель художника, docs/CroupierHuman.md) ----------

    [Header("Крупье")]
    public Transform rightHand;           // кость RightHand
    public Transform rakeGrip;            // RightHand/RakeGrip, лопатка — дочерняя к нему
    public float rakeLength = 1.14f;      // от рукояти до латунной лопатки
    private Vector3 rakeRestTarget;       // куда лопатка смотрит в покое (сукно у крупье)

    // Навести лопатку на точку стола: кисть поворачивается на цель, а палка скользит в кулаке
    // ровно настолько, чтобы лопатка легла на эту точку (так крупье и работают — тянут палку сквозь руку).
    private void AimRake(Vector3 target)
    {
        if (rake == null || rightHand == null || rakeGrip == null) return;
        for (int i = 0; i < 4; i++)
            rightHand.rotation = Quaternion.FromToRotation(rakeGrip.forward, target - rakeGrip.position) * rightHand.rotation;
        // палка не уходит за кулак дальше чем на 35 см (иначе торчит из-за плеча)
        float slide = Mathf.Max(Vector3.Distance(rakeGrip.position, target) - rakeLength, -0.35f);
        rake.localPosition = new Vector3(0, 0, slide);
    }

    void Awake()
    {
        // в покое лопатка лежит на сукне перед крупье, к герою
        if (heroChips != null && rakeGrip != null)
        {
            var toHero = -heroChips.parent.forward;
            var p = rakeGrip.position + toHero * 0.95f;
            p.y = heroChips.position.y + 0.012f;
            rakeRestTarget = p;
        }
    }

    [Header("Крупье — анимации художника (#27)")]
    public Animator croupierAnim;         // клипы Croupier_Idle_Table / Rake_Collect / Watch, триггеры Rake и Watch
    public Vector3 rakeStep = Vector3.zero; // на сколько крупье подходит к столу на время сгребания (мир)
    public float rakeTouch = 1.0f, rakeDone = 2.1f; // по заметкам: лопатка за стопкой / стопка подтянута

    // Клип Rake_Collect: на 1.0 с лопатка ложится за стопку, до 2.1 с тянет её к себе.
    // Стопка едет за латунной лопаткой (6 см ближе к крупье), потом исчезает.
    private IEnumerator AnimRake(Transform chips)
    {
        var body = croupierAnim.transform;
        Vector3 home = body.position;
        if (rake != null) rake.localPosition = Vector3.zero;
        croupierAnim.SetTrigger("Rake");
        // шаг к столу — за первые 0.6 с
        for (float t = 0; t < 0.6f; t += Time.deltaTime)
        {
            body.position = home + rakeStep * Mathf.SmoothStep(0, 1, t / 0.6f);
            yield return null;
        }
        body.position = home + rakeStep;
        yield return new WaitForSeconds(rakeTouch - 0.6f);
        Vector3 a = chips.position;
        Sfx.Play("chips_handle", chips);
        for (float t = 0; t < rakeDone - rakeTouch; t += Time.deltaTime)
        {
            Vector3 blade = rake != null ? rake.TransformPoint(0, 0, rakeLength) : a;
            Vector3 toBody = Vector3.ProjectOnPlane(body.position - blade, Vector3.up).normalized;
            Vector3 p = blade + toBody * 0.06f; p.y = a.y;
            chips.position = Vector3.Lerp(a, p, Mathf.Clamp01(t / 0.2f));
            yield return null;
        }
        chips.gameObject.SetActive(false);
        // возвращается на место, пока клип доигрывает
        for (float t = 0; t < 0.9f; t += Time.deltaTime)
        {
            body.position = home + rakeStep * (1f - Mathf.SmoothStep(0, 1, t / 0.9f));
            yield return null;
        }
        body.position = home;
    }

    // Крупье дотягивается лопаткой до стопки героя и сгребает её к себе — и её нет.
    private IEnumerator Rake(Transform chips, float time)
    {
        if (chips == null) yield break;
        if (croupierAnim != null) { yield return AnimRake(chips); yield break; }
        Vector3 a = chips.position, b = a + chips.parent.forward * 0.3f;
        Vector3 felt = Vector3.up * 0.012f;
        Vector3 behind = a + chips.parent.forward * 0.05f + felt;          // лопатка ложится за стопку
        for (float t = 0; t < 1f; t += Time.deltaTime / 0.9f)
        {
            AimRake(Vector3.Lerp(rakeRestTarget, behind, Mathf.SmoothStep(0, 1, t)));
            yield return null;
        }
        for (float t = 0; t < 1f; t += Time.deltaTime / time)
        {
            float k = Mathf.SmoothStep(0, 1, t);
            chips.position = Vector3.Lerp(a, b, k);
            AimRake(Vector3.Lerp(behind, b + chips.parent.forward * 0.05f + felt, k));
            yield return null;
        }
        chips.gameObject.SetActive(false);
        Vector3 from = b + chips.parent.forward * 0.05f + felt;
        for (float t = 0; t < 1f; t += Time.deltaTime / 0.7f)
        {
            AimRake(Vector3.Lerp(from, rakeRestTarget, Mathf.SmoothStep(0, 1, t)));
            yield return null;
        }
    }

    private IEnumerator Dim(float to, float time)
    {
        if (hallLights == null) yield break;
        var lights = hallLights.GetComponentsInChildren<Light>();
        var from = new float[lights.Length];
        for (int i = 0; i < lights.Length; i++) from[i] = lights[i].intensity;
        for (float t = 0; t < 1f; t += Time.deltaTime / time)
        {
            for (int i = 0; i < lights.Length; i++) lights[i].intensity = from[i] * Mathf.Lerp(1f, to, t);
            yield return null;
        }
    }

    // ---------- люди господина К. ----------

    private IEnumerator SwingDoor(float angle, float time)
    {
        if (door != null) { Sfx.Play("door_open", door.position + Vector3.up); Sfx.Play("door_creak", door.position + Vector3.up, 0.8f, 0.9f); }
        float done = 0f;
        while (done < 1f)
        {
            float step = Mathf.Min(Time.deltaTime / time, 1f - done);
            door.RotateAround(doorHinge, Vector3.up, angle * step);
            done += step;
            yield return null;
        }
    }

    // Походка: покачивание вверх-вниз и чуть вбок.
    private static void Bob(Transform s, float phase, float baseY)
    {
        var pose = s.GetComponent<MrKManPose>();
        if (pose != null)
        {
            // модель с костями: шаг ногами, лёгкое покачивание корпуса
            pose.walk = 1f; pose.walkPhase = phase;
            // шаг — каждые полпериода походки
            int stepN = Mathf.FloorToInt(phase / Mathf.PI);
            if (stepN != pose.lastStep) { pose.lastStep = stepN; Sfx.Play("step_carpet", s.position, 0.9f, 0.9f); }
            var q = s.position; q.y = baseY + Mathf.Abs(Mathf.Sin(phase)) * 0.015f; s.position = q;
            return;
        }
        var p = s.position;
        p.y = baseY + Mathf.Abs(Mathf.Sin(phase)) * 0.04f;
        s.position = p;
        s.localRotation = Quaternion.Euler(0, s.localEulerAngles.y, Mathf.Sin(phase) * 2.5f);
    }

    private void StopWalking(Transform s) { var pose = s.GetComponent<MrKManPose>(); if (pose != null) pose.walk = 0f; }

    private IEnumerator Approach(float time)
    {
        // двое идут к стулу героя — встают слева и справа от него
        var right = camRot * Vector3.right; right.y = 0; right.Normalize();
        var fwd = camRot * Vector3.forward; fwd.y = 0; fwd.Normalize();
        var groundEye = new Vector3(camPos.x, 0f, camPos.z);
        Vector3[] from = new Vector3[2], to = new Vector3[2];
        for (int i = 0; i < 2 && i < silhouettes.Length; i++)
        {
            from[i] = silhouettes[i].position;
            to[i] = groundEye + fwd * 0.85f + right * (i == 0 ? -0.5f : 0.5f);
            // заходят чуть сбоку, а не прямо в камеру
            from[i] = silhouettes[i].position + right * (i == 0 ? -0.4f : 0.4f);
        }
        for (float t = 0; t < 1f; t += Time.deltaTime / time)
        {
            for (int i = 0; i < 2 && i < silhouettes.Length; i++)
            {
                var s = silhouettes[i];
                var p = Vector3.Lerp(from[i], to[i], t); p.y = 0f;
                s.position = p;
                var dir = to[i] - from[i]; dir.y = 0;
                if (dir.sqrMagnitude > 0.001f) s.rotation = Quaternion.LookRotation(dir);
                Bob(s, t * time * 6.5f + i, 0f);
            }
            yield return null;
        }
        for (int i = 0; i < 2 && i < silhouettes.Length; i++)
        {
            var toHero = groundEye - silhouettes[i].position; toHero.y = 0;
            silhouettes[i].rotation = Quaternion.LookRotation(toHero);
            StopWalking(silhouettes[i]);
        }
    }

    private IEnumerator Grab(float time)
    {
        // руки тянутся к герою, рывок — герой поднят со стула
        Sfx.Play2D("cloth", 1f, 0.9f); Sfx.Play2D("cloth", 0.8f, 0.8f);
        for (float t = 0; t < 1f; t += Time.deltaTime / time)
        {
            for (int i = 0; i < 2 && i < silhouettes.Length; i++)
            {
                var pose = silhouettes[i].GetComponent<MrKManPose>();
                if (pose != null)
                {
                    // левый держит героя правой рукой, правый — левой; вторая рука тоже тянется
                    float k = Mathf.SmoothStep(0, 1, t);
                    if (i == 0) { pose.grabRight = k; pose.grabLeft = k * 0.5f; }
                    else { pose.grabLeft = k; pose.grabRight = k * 0.5f; }
                    continue;
                }
                foreach (var arm in new[] { silhouettes[i].Find("ArmL"), silhouettes[i].Find("ArmR") })
                    if (arm != null) arm.localRotation = Quaternion.Euler(Mathf.Lerp(0f, -75f, t), 0, 0);
            }
            yield return null;
        }
        shake = 0.1f;
        yield return Move(camPos + Vector3.up * 0.25f, doorway + Vector3.down * 0.3f, 0.5f);
    }

    private IEnumerator Drag(float time)
    {
        // герой (камера) идёт к двери и дальше в коридор, двое по бокам держат под руки
        Vector3 start = camPos;
        Vector3 end = doorway + new Vector3(0f, 0.05f, -1.4f);
        var offs = new Vector3[2];
        for (int i = 0; i < 2 && i < silhouettes.Length; i++)
            offs[i] = silhouettes[i].position - new Vector3(camPos.x, 0, camPos.z);
        shake = 0.05f;
        for (float t = 0; t < 1f; t += Time.deltaTime / time)
        {
            float k = t * t * (3f - 2f * t);
            camPos = Vector3.Lerp(start, end, k);
            camRot = Quaternion.Slerp(camRot, Quaternion.LookRotation(end + Vector3.down * 0.2f - camPos + Vector3.forward * 0.01f), Time.deltaTime * 3f);
            for (int i = 0; i < 2 && i < silhouettes.Length; i++)
            {
                var side = camRot * Vector3.right; side.y = 0; side.Normalize();
                var fwd = camRot * Vector3.forward; fwd.y = 0; fwd.Normalize();
                var p = new Vector3(camPos.x, 0, camPos.z) + side * (i == 0 ? -0.4f : 0.4f) + fwd * 0.38f;
                silhouettes[i].position = p;
                silhouettes[i].rotation = Quaternion.LookRotation(fwd);
                Bob(silhouettes[i], t * time * 7f + i * 1.3f, 0f);
            }
            if (t > 0.82f && ScreenFader.Instance != null && ScreenFader.Instance.group.alpha < 0.01f) ScreenFader.Instance.FadeOut(null);
            yield return null;
        }
    }
}
