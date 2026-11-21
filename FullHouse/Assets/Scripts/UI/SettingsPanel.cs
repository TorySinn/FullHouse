using UnityEngine;
using UnityEngine.UI;

// Окно настроек: общее для главного меню и паузы.
public class SettingsPanel : MonoBehaviour
{
    public Button backButton;
    public System.Action OnBack;

    void Awake()
    {
        if (backButton != null) backButton.onClick.AddListener(Close);
    }

    public void Open()
    {
        gameObject.SetActive(true);
    }

    public void Close()
    {
        gameObject.SetActive(false);
        OnBack?.Invoke();
    }
}
