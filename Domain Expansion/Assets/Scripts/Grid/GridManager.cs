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
<<<<<<< HEAD
    
    [Header("Estética")]
    public TileVisualConfig tileVisualConfig;
=======
>>>>>>> a1c1bb5e1d108fb24397616d7307bede293c0868

    public Tile[,] grid { get; private set; }

    private Tile hoveredTile;
    private System.Action<Tile> expandCallback; // ← agregar aquí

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
<<<<<<< HEAD
                tile.visualConfig = tileVisualConfig;
=======
>>>>>>> a1c1bb5e1d108fb24397616d7307bede293c0868
                tile.type = Tile.TileType.Normal;

                tile.RefreshVisuals();
                grid[x, z] = tile;
<<<<<<< HEAD

=======
>>>>>>> a1c1bb5e1d108fb24397616d7307bede293c0868
            }
        }

        // Distribuir casillas especiales aleatoriamente
        AssignStrategicTiles();         // posiciones fijas según diseño (escalan al tamaño del grid)
        AssignSpecialTiles(Tile.TileType.DilemaMoral, 40);
        AssignSpecialTiles(Tile.TileType.EventoMundo, 20);

        Debug.Log($"[GridManager] Tablero {columns}x{rows} generado.");
    }

    // Posiciones fijas del doc (diseñadas para 30×36), escaladas proporcionalmente
    void AssignStrategicTiles()
    {
        // Fracciones del doc: (14/30,17/36), (7/30,9/36), (22/30,9/36), (7/30,26/36), (22/30,26/36)
        (float fx, float fz)[] fracs =
        {
            (14f/30f, 17f/36f), // Centro
            ( 7f/30f,  9f/36f), // Cuadrante Héroe
            (22f/30f,  9f/36f), // Cuadrante central-derecho
            ( 7f/30f, 26f/36f), // Cuadrante central-izquierdo
            (22f/30f, 26f/36f), // Cuadrante Villano
        };
        foreach (var (fx, fz) in fracs)
        {
            int x = Mathf.Clamp(Mathf.RoundToInt(fx * (columns - 1)), 0, columns - 1);
            int z = Mathf.Clamp(Mathf.RoundToInt(fz * (rows    - 1)), 0, rows    - 1);
            if (grid[x, z].type == Tile.TileType.Normal)
            {
                grid[x, z].type = Tile.TileType.Estrategica;
                grid[x, z].RefreshVisuals();
            }
        }
    }

    void AssignSpecialTiles(Tile.TileType type, int count)
    {
        // Excluye las 4 esquinas de spawn + zona central 3×3 de cada estratégica ya asignada
        var excluded = new System.Collections.Generic.HashSet<(int, int)>();
        for (int dx = -1; dx <= 1; dx++)
        for (int dz = -1; dz <= 1; dz++)
        {
            excluded.Add((dx, dz));                                          // esquina (0,0)
            excluded.Add((columns-1+dx, dz));                                // esquina (cols-1,0)
            excluded.Add((dx, rows-1+dz));                                   // esquina (0,rows-1)
            excluded.Add((columns-1+dx, rows-1+dz));                         // esquina (cols-1,rows-1)
        }

        int assigned = 0;
        int maxTries = 5000;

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
        if (assigned < count)
            Debug.LogWarning($"[GridManager] Solo se asignaron {assigned}/{count} casillas de tipo {type}");
    }
    void HandleClick()
    {
        if (Mouse.current == null) return;
        if (!Mouse.current.leftButton.wasPressedThisFrame) return;

        if (expandCallback != null)
        {
            Vector2 expandMousePos = Mouse.current.position.ReadValue();
            Ray expandRay = Camera.main.ScreenPointToRay(expandMousePos);
            if (Physics.Raycast(expandRay, out RaycastHit expandHit, Mathf.Infinity))
            {
                Tile tile = expandHit.collider.GetComponent<Tile>();
                if (tile != null) expandCallback.Invoke(tile);
            }
            return;
        }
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
        {
            if (CardUI.Instance != null && CardUI.Instance.IsBlocking) return;
            if (BuildingUI.Instance != null && BuildingUI.Instance.IsBlocking) return;
            TurnManager.Instance.EndTurn();
        }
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
    public void SetExpandCallback(System.Action<Tile> callback)
    {
        expandCallback = callback;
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