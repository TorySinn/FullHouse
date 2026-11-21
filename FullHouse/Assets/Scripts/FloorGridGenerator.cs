using UnityEngine;
using System.Collections.Generic;

public class FloorGridGenerator : MonoBehaviour
{
    [Header("Настройки сетки (шахматная доска)")]
    public int gridSizeX = 8; // столбцы — буквы (A-H)
    public int gridSizeY = 8; // строки — числа (1-8)
    public GameObject cellPrefab;
    public float cellSpacing = 1f;

    [Header("Фигуры на клетках кода (вместо подсветки)")]
    public GameObject[] piecePrefabs;     // пешка, ладья, слон, ферзь, король
    public Material whitePieceMaterial;   // первая клетка кода — белая фигура (белые ходят первыми)
    public Material blackPieceMaterial;   // вторая клетка — чёрная
    public bool highlightCells = false;   // старый вариант с жёлтыми клетками
    // Генерирует пол, возвращает код из 4 цифр (ряд/столбец двух подсвеченных ячеек)
    public List<int> GenerateFloor()
    {
        List<Vector2Int> allPositions = new List<Vector2Int>();
        for (int x = 0; x < gridSizeX; x++)
            for (int y = 0; y < gridSizeY; y++)
                allPositions.Add(new Vector2Int(x, y));

        Shuffle(allPositions);

        Vector2Int cellA = allPositions[0];
        Vector2Int cellB = allPositions[1];

        List<int> code = new List<int>
        {
            cellA.y + 1, // ряд первой подсвеченной ячейки
            cellA.x + 1, // столбец первой ячейки (A=1, B=2, ...)
            cellB.y + 1, // ряд второй ячейки
            cellB.x + 1  // столбец второй ячейки
        };

        for (int x = 0; x < gridSizeX; x++)
        {
            for (int y = 0; y < gridSizeY; y++)
            {
                Vector2Int pos = new Vector2Int(x, y);
                Vector3 worldPos = transform.position + new Vector3(x * cellSpacing, 0f, y * cellSpacing);

                GameObject cellObj = Instantiate(cellPrefab, worldPos, Quaternion.identity, transform);

                bool isTarget = (pos == cellA || pos == cellB);
                bool isDarkSquare = (x + y) % 2 == 0;

                FloorCell cellScript = cellObj.GetComponent<FloorCell>();
                if (cellScript != null)
                {
                    cellScript.Setup(highlightCells && isTarget, isDarkSquare);
                }

                if (isTarget && piecePrefabs != null && piecePrefabs.Length > 0)
                {
                    PlacePiece(cellObj, pos == cellA ? whitePieceMaterial : blackPieceMaterial);
                }
            }
        }

        return code;
    }

    private void PlacePiece(GameObject cell, Material material)
    {
        var prefab = piecePrefabs[Random.Range(0, piecePrefabs.Length)];
        var r = cell.GetComponent<Renderer>();
        Vector3 top = r != null ? new Vector3(r.bounds.center.x, r.bounds.max.y, r.bounds.center.z) : cell.transform.position;
        var piece = Instantiate(prefab, top, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), transform);
        // FloorGrid масштабирован — возвращаем фигуре её настоящий размер.
        Vector3 ps = transform.lossyScale;
        piece.transform.localScale = new Vector3(1f / ps.x, 1f / ps.y, 1f / ps.z);
        piece.name = prefab.name + (material == whitePieceMaterial ? " (white)" : " (black)");
        var pr = piece.GetComponent<Renderer>();
        if (pr != null && material != null) pr.sharedMaterial = material;
    }

    private void Shuffle(List<Vector2Int> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int randomIndex = Random.Range(0, i + 1);
            (list[i], list[randomIndex]) = (list[randomIndex], list[i]);
        }
    }
}