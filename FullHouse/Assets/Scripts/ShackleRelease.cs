using System.Collections;
using UnityEngine;

// Кандала на ноге героя (модель художника #34). Когда ключ снимает цепь (PlayerMovement.Unchain),
// передняя половина `Half` откидывается на шарнире, кандала падает на доску и остаётся лежать
// вместе с цепями — цепь больше не исчезает целиком.
public class ShackleRelease : MonoBehaviour
{
    public Transform half;                         // передняя половина, pivot на шарнире
    public Vector3 openEuler = new Vector3(0f, 70f, 0f);
    public float openTime = 0.35f;
    public float floorY = 0.21f;                   // верх доски
    public float restHeight = 0.065f;              // центр браслета над доской, когда он лежит на боку
    public float fallTime = 0.3f;

    private bool released;

    public void Release()
    {
        if (released) return;
        released = true;
        StartCoroutine(Run());
    }

    private IEnumerator Run()
    {
        Sfx.Play("latch", transform.position);
        if (half != null)
        {
            Quaternion from = half.localRotation, to = Quaternion.Euler(openEuler);
            for (float t = 0f; t < 1f; t += Time.deltaTime / openTime)
            {
                half.localRotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }
            half.localRotation = to;
        }

        // Падает и ложится на бок.
        Vector3 p0 = transform.position, p1 = new Vector3(p0.x, floorY + restHeight, p0.z);
        Quaternion r0 = transform.rotation, r1 = Quaternion.Euler(0f, r0.eulerAngles.y, 80f);
        for (float t = 0f; t < 1f; t += Time.deltaTime / fallTime)
        {
            float k = t * t; // ускоряется, как при падении
            transform.SetPositionAndRotation(Vector3.Lerp(p0, p1, k), Quaternion.Slerp(r0, r1, k));
            yield return null;
        }
        transform.SetPositionAndRotation(p1, r1);
        Sfx.Play("metal_hit", transform.position, 0.7f);
    }
}
