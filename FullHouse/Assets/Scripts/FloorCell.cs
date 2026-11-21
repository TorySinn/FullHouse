using UnityEngine;

public class FloorCell : MonoBehaviour
{
    [Header("Цвета шахматной доски")]
    public Color lightSquareColor = new Color(0.85f, 0.85f, 0.85f);
    public Color darkSquareColor = new Color(0.35f, 0.35f, 0.35f);
    public Color highlightColor = Color.yellow;

    private Renderer cellRenderer;

    void Awake()
    {
        cellRenderer = GetComponent<Renderer>();
    }

    public void Setup(bool isHighlighted, bool isDarkSquare)
    {
        if (cellRenderer != null)
        {
            cellRenderer.material.color = isHighlighted ? highlightColor : (isDarkSquare ? darkSquareColor : lightSquareColor);
        }
    }
}