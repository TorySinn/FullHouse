using System.Collections;
using UnityEngine;

// Первые мысли героя после пробуждения.
public class HeroIntro : MonoBehaviour
{
    public float delay = 2.5f;
    public string[] lineKeys = { "hero.wake_1", "hero.wake_2" };

    IEnumerator Start()
    {
        yield return new WaitForSeconds(delay);
        foreach (var k in lineKeys) Hero.Think(k);
    }
}
