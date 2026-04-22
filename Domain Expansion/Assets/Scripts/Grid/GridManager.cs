using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

public class GridManager : MonoBehaviour
{
    public static GridManager Instance { get; private set; }
    [Header("Dimensiones del Tablero")]
    public int columns = 12;
    public int rows = 10;

    [Header("Tamaño de Casillas")]
    public float tileSize = 1.1f;

    [Header("Casillas Especiales")]
    [Range(0f, 1f)]
    public float specialTileChance = 0.10f;

    public Tile[,] grid { get; private set; }

    private Tile hoveredTile;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        GenerateGrid(); // ← mover aquí
    }

    void Start()
    {
        // ya no hace nada, puedes dejarlo vacío o borrarlo
    }

    void Update()
    {
        HandleHover();
        HandleClick();
        HandleEndTurn();
    }

    void GenerateGrid()
    {
        grid = new Tile[columns, rows];

        float offsetX = (columns - 1) * tileSize / 2f;
        float offsetZ = (rows - 1) * tileSize / 2f;

        // Generar todas las casillas normales primero
        for (int x = 0; x < columns; x++)
        {
            for (int z = 0; z < rows; z++)
            {
                GameObject tileObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
                tileObj.name = $"Tile_{x}_{z}";
                tileObj.transform.parent = this.transform;

                float worldX = x * tileSize - offsetX;
                float worldZ = z * tileSize - offsetZ;
                tileObj.transform.position = new Vector3(worldX, 0, worldZ);
                tileObj.transform.localScale = new Vector3(tileSize * 0.95f, 0.15f, tileSize * 0.95f);

                Tile tile = tileObj.AddComponent<Tile>();
                tile.gridX = x;
                tile.gridZ = z;
                tile.type = Tile.TileType.Normal;

                tile.RefreshVisuals();
                grid[x, z] = tile;
            }
        }

        // Distribuir casillas especiales aleatoriamente
        // (evitando esquinas donde spawnan los jugadores)
        AssignSpecialTiles(Tile.TileType.DilemaMoral, 10);
        AssignSpecialTiles(Tile.TileType.EventoMundo, 5);
        AssignSpecialTiles(Tile.TileType.Estrategica, 5);

        Debug.Log($"[GridManager] Tablero {columns}x{rows} generado.");
    }
    void AssignSpecialTiles(Tile.TileType type, int count)
    {
        // Casillas excluidas (esquinas de spawn)
        var excluded = new System.Collections.Generic.HashSet<(int, int)>
    {
        (0, 0), (1, 0), (0, 1),                                      // esquina héroe
        (columns-1, rows-1), (columns-2, rows-1), (columns-1, rows-2) // esquina villano
    };

        int assigned = 0;
        int maxTries = 1000;

        while (assigned < count && maxTries-- > 0)
        {
            int x = Random.Range(0, columns);
            int z = Random.Range(0, rows);

            Tile t = grid[x, z];
            if (t.type == Tile.TileType.Normal && !excluded.Contains((x, z)))
            {
                t.type = type;
                t.RefreshVisuals();
                assigned++;
            }
        }
    }
    void HandleClick()
    {
        if (Mouse.current == null) return;
        if (!Mouse.current.leftButton.wasPressedThisFrame) return;

        Vector2 mousePos = Mouse.current.position.ReadValue();
        Ray ray = Camera.main.ScreenPointToRay(mousePos);

        if (Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity))
        {
            Tile tile = hit.collider.GetComponent<Tile>();
            if (tile != null)
                PlayerToken.HandleTileClick(tile);
            else
                Debug.Log("[Click] No era un Tile");
        }
        else {
            Debug.Log("[Click] No golpeó nada");

        }
    }

    void HandleEndTurn()
    {
        if (Keyboard.current == null) return;
        if (Keyboard.current.spaceKey.wasPressedThisFrame)
            TurnManager.Instance.EndTurn();
    }
    void HandleHover()
    {
        if (Camera.main == null || Mouse.current == null) return;

        Vector2 mousePos = Mouse.current.position.ReadValue();
        Ray ray = Camera.main.ScreenPointToRay(mousePos);

        bool hitSomething = Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity);

        if (hitSomething)
        {
            Tile tile = hit.collider.GetComponent<Tile>();
            if (tile != null)
            {
                if (tile != hoveredTile)
                {
                    hoveredTile?.OnHoverExit();
                    hoveredTile = tile;
                    hoveredTile.OnHoverEnter();
                }
            }
            else
            {
                hoveredTile?.OnHoverExit();
                hoveredTile = null;
            }
        }
        else
        {
            hoveredTile?.OnHoverExit();
            hoveredTile = null;
        }
    }

    public Tile GetTile(int x, int z)
    {
        if (x < 0 || x >= columns || z < 0 || z >= rows) return null;
        return grid[x, z];
    }

    public List<Tile> GetNeighbors(Tile tile)
    {
        List<Tile> neighbors = new List<Tile>();
        int x = tile.gridX;
        int z = tile.gridZ;

        if (x > 0) neighbors.Add(grid[x - 1, z]);
        if (x < columns - 1) neighbors.Add(grid[x + 1, z]);
        if (z > 0) neighbors.Add(grid[x, z - 1]);
        if (z < rows - 1) neighbors.Add(grid[x, z + 1]);

        return neighbors;
    }

    public int CountTilesOwnedBy(Tile.TileOwner owner)
    {
        int count = 0;
        foreach (Tile t in grid)
            if (t.owner == owner) count++;
        return count;
    }

    public int CountTilesByType(Tile.TileType type)
    {
        int count = 0;
        foreach (Tile t in grid)
            if (t.type == type) count++;
        return count;
    }
}