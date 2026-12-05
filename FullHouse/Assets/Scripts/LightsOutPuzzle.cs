using UnityEngine;
using UnityEngine.InputSystem;

public class LightsOutPuzzle : MonoBehaviour
{
    [Header("Настройки сетки")]
    public int gridSizeX = 3;
    public int gridSizeY = 3;
    public GameObject switchPrefab;
    public float spacing = 1f;

    [Header("Генерация")]
    public int shuffleMoves = 6; // сколько случайных нажатий сделать для перемешивания

    [Header("Записка (появляется при решении)")]
    public GameObject noteItemObject;
    public ClickableNote noteScript;
    private string symbolForDoor;

    [Header("Тайник: рычаг, который отъезжает после решения (x, y в сетке)")]
    public Vector2Int secretSwitch = new Vector2Int(0, 0);

    public System.Action<string> OnSolved;

    private LightSwitch[,] switches;
    private Camera cam;
    private bool isSolved = false;

    void Start()
    {
        symbolForDoor = Cards.Draw(); // карта для кода двери

        cam = Camera.main;
        GenerateGrid();
        ShuffleFromSolvedState();

        if (noteItemObject != null)
        {
            noteItemObject.SetActive(false);
        }
    }


    private void GenerateGrid()
    {
        switches = new LightSwitch[gridSizeX, gridSizeY];

        for (int x = 0; x < gridSizeX; x++)
        {
            for (int y = 0; y < gridSizeY; y++)
            {
                Vector3 worldPos = transform.position + new Vector3(x * spacing, y * spacing, 0f);
                GameObject obj = Instantiate(switchPrefab, worldPos, transform.rotation, transform);

                LightSwitch sw = obj.GetComponent<LightSwitch>();
                sw.SetState(true); // стартуем с "всё включено" (это решённое состояние)
                switches[x, y] = sw;
            }
        }
    }

    private void ShuffleFromSolvedState()
    {
        // Случайные нажатия иногда гасят друг друга (у поля 4×4 есть «пустые» наборы нажатий) —
        // тогда рычаги стояли бы уже решёнными. Перемешиваем, пока хотя бы пара ламп не погаснет.
        for (int attempt = 0; attempt < 20; attempt++)
        {
            for (int i = 0; i < shuffleMoves; i++)
            {
                int randX = Random.Range(0, gridSizeX);
                int randY = Random.Range(0, gridSizeY);
                FlipGroup(randX, randY);
            }
            int off = 0;
            foreach (var s in switches) if (!s.isOn) off++;
            if (off >= 2) return;
        }
    }

    void Update()
    {
        if (isSolved) return;
        if (cam == null) return;

        if (InteractionInput.WorldClickPressed)
        {
            TryClickSwitch();
        }
    }

    private void TryClickSwitch()
    {
        Ray ray = InteractionInput.GetPointerRay(cam);

        if (Physics.Raycast(ray, out RaycastHit hit, 100f))
        {
            LightSwitch clicked = hit.collider.GetComponent<LightSwitch>();
            if (clicked != null)
            {
                for (int x = 0; x < gridSizeX; x++)
                {
                    for (int y = 0; y < gridSizeY; y++)
                    {
                        if (switches[x, y] == clicked)
                        {
                            Sfx.Play("switch_lever", clicked);
                            FlipGroup(x, y);
                            CheckSolved();
                            return;
                        }
                    }
                }
            }
        }
    }

    private void FlipGroup(int x, int y)
    {
        FlipAt(x, y);
        FlipAt(x - 1, y);
        FlipAt(x + 1, y);
        FlipAt(x, y - 1);
        FlipAt(x, y + 1);
    }

    private void FlipAt(int x, int y)
    {
        if (x < 0 || x >= gridSizeX || y < 0 || y >= gridSizeY) return;
        switches[x, y].Flip();
    }

    private void CheckSolved()
    {
        for (int x = 0; x < gridSizeX; x++)
        {
            for (int y = 0; y < gridSizeY; y++)
            {
                if (!switches[x, y].isOn) return; // хотя бы один выключен — не решено
            }
        }

        Solve();
    }

    private void Solve()
    {
        isSolved = true;
        Sfx.Play("light_on", this, 0.6f);
        Sfx.Applause();

        if (secretSwitch.x >= 0 && secretSwitch.x < gridSizeX && secretSwitch.y >= 0 && secretSwitch.y < gridSizeY)
        {
            switches[secretSwitch.x, secretSwitch.y].SwingOpen();
        }

        if (noteItemObject != null)
        {
            noteItemObject.SetActive(true);
            Cards.ShowOn(noteItemObject, symbolForDoor);
        }

        if (noteScript != null)
        {
            string symbol = symbolForDoor;
            noteScript.SetNoteContent(() => Cards.BigDisplay(symbol));
        }

        Hero.Think("hero.lights");
        Debug.Log("Головоломка решена! Карта для двери: " + symbolForDoor);
        OnSolved?.Invoke(symbolForDoor);
    }
}