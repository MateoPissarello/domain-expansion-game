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

                tile.type = (Random.value < specialTileChance)
                    ? Tile.TileType.Special
                    : Tile.TileType.Normal;

                tile.RefreshVisuals();
                grid[x, z] = tile;
            }
        }

        Debug.Log($"[GridManager] Tablero {columns}x{rows} generado.");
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
}