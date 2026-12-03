using System.Collections;
using UnityEngine;

// Проверяет код с кодового замка и открывает дверь.
public class DoorLock : MonoBehaviour
{
    [Header("Связь с менеджером символов")]
    public DoorCodeManager codeManager;

    [Header("Порядок сборки кода (укажи в каком порядке брать символы)")]
    public string[] symbolOrder = { "cabinet", "clock", "lights" };

    [Header("Открытие двери")]
    public Transform doorHinge;          // петля: дверь вращается вокруг неё
    public float openAngle = -90f;       // минус — дверь открывается наружу
    public float openDuration = 1.5f;
    public GameObject doorOpenVisual;    // необязательно: что включить при открытии

    [Header("Засовы (сначала отъезжают, потом дверь открывается)")]
    public Transform[] bolts;
    public float boltTravel = 0.24f;     // насколько засов уезжает влево (в локальных X петли)
    public float boltDuration = 0.5f;

    [Header("Подсказка")]
    public PlayerMovement player;
    public string openedHintKey = "hint.door_opened"; // ключ локализации (Loc)

    private bool isSolved = false;

    public bool IsSolved => isSolved;

    // Вызывается замком при каждом повороте барабана.
    public bool TryCode(string code)
    {
        if (isSolved) return true;
        if (codeManager == null) return false;

        if (code.ToUpper() == BuildCorrectCode())
        {
            OpenDoor();
            return true;
        }
        return false;
    }

    private string BuildCorrectCode()
    {
        var collected = codeManager.GetCollectedSymbols();
        string result = "";

        foreach (string source in symbolOrder)
        {
            if (collected.ContainsKey(source))
            {
                result += collected[source];
            }
            else
            {
                result += "?"; // символ ещё не собран — код точно не совпадёт
            }
        }

        return result;
    }

    private void OpenDoor()
    {
        isSolved = true;

        if (doorOpenVisual != null)
        {
            doorOpenVisual.SetActive(true);
        }

        if (player != null) player.ShowHint(Loc.T(openedHintKey), 4f);
        if (doorHinge != null) StartCoroutine(SwingOpen());
        Hero.Think("hero.door");

        Debug.Log("Дверь открыта! Уровень пройден!");
    }

    private IEnumerator SwingOpen()
    {
        if (bolts != null && bolts.Length > 0)
        {
            var starts = new Vector3[bolts.Length];
            for (int i = 0; i < bolts.Length; i++) { starts[i] = bolts[i].localPosition; Sfx.Play("bolt_slide", bolts[i].position); }
            Sfx.Applause(); RadioBroadcast.React("radio.react_door1");
            float b = 0f;
            while (b < 1f)
            {
                b += Time.deltaTime / boltDuration;
                float e = Mathf.SmoothStep(0f, 1f, b);
                for (int i = 0; i < bolts.Length; i++)
                    bolts[i].localPosition = starts[i] + Vector3.left * boltTravel * e;
                yield return null;
            }
            yield return new WaitForSeconds(0.2f);
        }

        Quaternion from = doorHinge.localRotation;
        Quaternion to = from * Quaternion.Euler(0f, openAngle, 0f);
        Sfx.Play("door_creak", doorHinge.position + Vector3.up * 1.5f, 1f, 0.8f);
        Sfx.Play("metal_heavy", doorHinge.position + Vector3.up * 1.5f, 0.6f);
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / openDuration;
            float eased = 1f - Mathf.Pow(1f - Mathf.Clamp01(t), 3f);
            doorHinge.localRotation = Quaternion.Slerp(from, to, eased);
            yield return null;
        }
    }
}
