using UnityEngine;
using TMPro;

// Вешается на текст TMP: показывает строку по ключу и обновляется при смене языка.
[RequireComponent(typeof(TMP_Text))]
public class LocalizedText : MonoBehaviour
{
    public string key;

    private TMP_Text text;

    void Awake()
    {
        text = GetComponent<TMP_Text>();
    }

    void OnEnable()
    {
        Loc.Changed += Refresh;
        Refresh();
    }

    void OnDisable()
    {
        Loc.Changed -= Refresh;
    }

    public void Refresh()
    {
        if (text == null) text = GetComponent<TMP_Text>();
        text.text = Loc.T(key);
    }
}
