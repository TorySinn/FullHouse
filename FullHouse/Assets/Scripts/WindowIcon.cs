using UnityEngine;
#if UNITY_STANDALONE_WIN
using System;
using System.Runtime.InteropServices;
using System.Text;
#endif

// Иконка в заголовке окна сборки. Unity теряет её, когда игра стартует на весь экран, а потом
// переключается в окно (в заголовке — пустой значок Windows). Ставим иконку из exe сами:
// при старте и после каждой смены режима экрана или размера окна.
public class WindowIcon : MonoBehaviour
{
#if UNITY_STANDALONE_WIN
    private const int UnityIconId = 103;      // группа иконок в exe сборки Unity
    private const uint WM_SETICON = 0x80, IMAGE_ICON = 1, LR_SHARED = 0x8000;
    private const int SM_CXICON = 11, SM_CXSMICON = 49, GCLP_HICON = -14, GCLP_HICONSM = -34;

    private delegate bool EnumProc(IntPtr hwnd, IntPtr p);
    [DllImport("user32.dll")] private static extern bool EnumWindows(EnumProc cb, IntPtr p);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(IntPtr hwnd, StringBuilder s, int max);
    [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr hwnd, uint msg, IntPtr w, IntPtr l);
    [DllImport("user32.dll", EntryPoint = "SetClassLongPtrW")] private static extern IntPtr SetClassLongPtr(IntPtr hwnd, int index, IntPtr value);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr LoadImage(IntPtr inst, IntPtr name, uint type, int cx, int cy, uint flags);
    [DllImport("user32.dll")] private static extern int GetSystemMetrics(int index);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr GetModuleHandle(string name);
    [DllImport("kernel32.dll")] private static extern uint GetCurrentProcessId();

    private FullScreenMode mode;
    private int width, height;
    private float applyAt = 0.5f;
    private int repeats = 3;                 // сразу после смены режима окно ещё пересоздаётся — ставим несколько раз

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Init()
    {
        if (Application.isEditor) return;
        var go = new GameObject("WindowIcon");
        DontDestroyOnLoad(go);
        go.hideFlags = HideFlags.HideAndDontSave;
        go.AddComponent<WindowIcon>();
    }

    void Update()
    {
        if (Screen.fullScreenMode != mode || Screen.width != width || Screen.height != height)
        {
            mode = Screen.fullScreenMode; width = Screen.width; height = Screen.height;
            applyAt = Time.unscaledTime + 0.3f; repeats = 3;
        }
        if (repeats > 0 && Time.unscaledTime >= applyAt)
        {
            Apply();
            repeats--; applyAt = Time.unscaledTime + 1f;
        }
    }

    private static void Apply()
    {
        try
        {
            IntPtr window = IntPtr.Zero;
            uint me = GetCurrentProcessId();
            var name = new StringBuilder(64);
            EnumWindows((h, p) =>
            {
                GetWindowThreadProcessId(h, out uint pid);
                if (pid != me) return true;
                name.Length = 0; GetClassName(h, name, 64);
                if (name.ToString() != "UnityWndClass") return true;
                window = h; return false;
            }, IntPtr.Zero);
            if (window == IntPtr.Zero) return;

            IntPtr exe = GetModuleHandle(null);
            IntPtr small = LoadImage(exe, (IntPtr)UnityIconId, IMAGE_ICON, GetSystemMetrics(SM_CXSMICON), GetSystemMetrics(SM_CXSMICON), LR_SHARED);
            IntPtr big = LoadImage(exe, (IntPtr)UnityIconId, IMAGE_ICON, GetSystemMetrics(SM_CXICON), GetSystemMetrics(SM_CXICON), LR_SHARED);
            if (small != IntPtr.Zero) { SendMessage(window, WM_SETICON, (IntPtr)0, small); SetClassLongPtr(window, GCLP_HICONSM, small); }
            if (big != IntPtr.Zero) { SendMessage(window, WM_SETICON, (IntPtr)1, big); SetClassLongPtr(window, GCLP_HICON, big); }
        }
        catch (Exception e) { Debug.LogWarning("[WindowIcon] " + e.Message); }
    }
#endif
}
