using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class PlayerToken : MonoBehaviour
{
    [Header("Datos del jugador")]
    public PlayerData playerData;

    [Header("Movimiento")]
    public int moveRange = 3;           // casillas de alcance por turno
    public float moveSpeed = 8f;        // velocidad de la animación
    public float tokenHeight = 0.6f;    // altura sobre la casilla

    // Casilla donde está parado actualmente
    public Tile currentTile { get; private set; }

    // Estado de selección (estático: solo un token activo a la vez)
    private static PlayerToken selectedToken;
    private static List<Tile> highlightedTiles = new List<Tile>();
    
    private bool isMoving = false;

    // ── Variables de pathfinding ──────────────────
    private static int remainingSteps = 0;
    private static List<Tile> currentPath = new List<Tile>();


    // ─────────────────────────────────────────────
    // INICIALIZACIÓN
    // ─────────────────────────────────────────────
    public void PlaceOnTile(Tile tile)
    {
        if (currentTile != null)
            currentTile.ClearOccupant();

        currentTile = tile;
        currentTile.SetOccupant(this);
        tile.SetOwner(playerData.owner);

        float tileTopY = tile.transform.position.y + tile.transform.localScale.y / 2f;
        transform.position = new Vector3(
            tile.transform.position.x,
            tileTopY + tokenHeight,
            tile.transform.position.z
        );

        RepositionSharedTile();
    }

    // ─────────────────────────────────────────────
    // CLICK EN TILE — punto de entrada estático
    // ─────────────────────────────────────────────
    public static void HandleTileClick(Tile clickedTile)
    {
        if (selectedToken == null) return;

        // Click en casilla adyacente resaltada → dar un paso
        if (highlightedTiles.Contains(clickedTile))
        {
            selectedToken.TakeStep(clickedTile);
            return;
        }

        // Click fuera → cancelar
    }

    void TakeStep(Tile targetTile)
    {
        if (isMoving) return;

        TurnManager.Instance?.InvalidateReroll(); // el primer paso cancela el relanzamiento
        currentPath.Add(currentTile);

        currentTile.ClearOccupant();
        targetTile.SetOccupant(this);
        // No reclamamos ownership aquí — solo la casilla final se resuelve

        Tile previous = currentTile;
        currentTile = targetTile;

        remainingSteps--;

        StartCoroutine(StepAnimation(targetTile, previous));

        Debug.Log($"[PlayerToken] Paso a ({targetTile.gridX},{targetTile.gridZ}). " +
                  $"Pasos restantes: {remainingSteps}");
    }

    IEnumerator StepAnimation(Tile targetTile, Tile previous)
    {
        isMoving = true;

        Vector3 start = transform.position;
        Vector3 end = new Vector3(
            targetTile.transform.position.x,
            targetTile.transform.position.y + targetTile.transform.localScale.y / 2f + tokenHeight,
            targetTile.transform.position.z
        );

        float duration = 0.2f; // más rápido por ser un solo paso
        float elapsed = 0f;
        float arcHeight = 0.3f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            Vector3 pos = Vector3.Lerp(start, end, t);
            pos.y += arcHeight * Mathf.Sin(t * Mathf.PI);

            transform.position = pos;
            yield return null;
        }

        transform.position = end;
        isMoving = false;

        // Reposicionar si dos tokens comparten casilla
        RepositionSharedTile();
        // Si el token anterior también tiene al rival, recentrarlo
        PlayerToken rival = GetRivalToken();
        if (rival != null && rival.currentTile == previous)
            rival.RepositionSharedTile();

        // Si quedan pasos → resaltar siguientes opciones (o pausar en casilla especial)
        if (remainingSteps > 0)
        {
            currentTile.SetHighlight(false);

            if (IsSpecialTile(currentTile) && CardUI.Instance != null)
            {
                // Limpiar highlights manualmente (HighlightAdjacentTiles no se llamó)
                foreach (Tile t in highlightedTiles) t.ClearHighlight();
                highlightedTiles.Clear();

                PlayerToken self = this;
                CardUI.Instance.ShowMidMovePopup(
                    currentTile,
                    onStay: () =>
                    {
                        TileResolver.Instance?.Resolve(self.currentTile, self.playerData);
                        ClearSelection();
                        TurnManager.Instance.ConfirmActionUsed();
                    },
                    onContinue: () => self.HighlightAdjacentTiles(self.currentTile)
                );
            }
            else
            {
                HighlightAdjacentTiles(currentTile);
            }
        }
        else
        {
            Debug.Log("[PlayerToken] Pasos agotados.");
            TileResolver.Instance?.Resolve(currentTile, playerData);
            ClearSelection();
            TurnManager.Instance.ConfirmActionUsed();
        }
    }

    PlayerToken GetRivalToken()
    {
        if (TurnManager.Instance == null) return null;
        return this == TurnManager.Instance.heroToken
            ? TurnManager.Instance.villainToken
            : TurnManager.Instance.heroToken;
    }

    void RepositionSharedTile()
    {
        if (currentTile == null || TurnManager.Instance == null) return;

        PlayerToken rival = GetRivalToken();
        float tileTopY = currentTile.transform.position.y + currentTile.transform.localScale.y / 2f;

        if (rival == null || rival.currentTile != currentTile)
        {
            // Solo yo — centrar
            transform.position = new Vector3(
                currentTile.transform.position.x,
                tileTopY + tokenHeight,
                currentTile.transform.position.z
            );
        }
        else
        {
            // Compartimos casilla — separar en X
            float offset = currentTile.transform.localScale.x * 0.27f;
            bool amHero  = (this == TurnManager.Instance.heroToken);

            transform.position = new Vector3(
                currentTile.transform.position.x + (amHero ? -offset : offset),
                tileTopY + tokenHeight,
                currentTile.transform.position.z
            );
            rival.transform.position = new Vector3(
                currentTile.transform.position.x + (amHero ? offset : -offset),
                tileTopY + rival.tokenHeight,
                currentTile.transform.position.z
            );
        }
    }

    static bool IsSpecialTile(Tile tile) =>
        tile.type == Tile.TileType.DilemaMoral ||
        tile.type == Tile.TileType.EventoMundo ||
        tile.type == Tile.TileType.Estrategica;

    void HighlightAdjacentTiles(Tile from)
    {
        // Limpiar highlights anteriores sin tocar la ruta
        foreach (Tile t in highlightedTiles)
            t.ClearHighlight();
        highlightedTiles.Clear();

        if (remainingSteps <= 0) return;

        // Solo las 4 casillas adyacentes
        List<Tile> neighbors = GridManager.Instance.GetNeighbors(from);
        foreach (Tile neighbor in neighbors)
        {
            // No puede volver a una casilla ya visitada en esta ruta
            if (!currentPath.Contains(neighbor))
            {
                neighbor.SetHighlight(true);
                highlightedTiles.Add(neighbor);
            }
        }
    }

    // ─────────────────────────────────────────────
    // SELECCIÓN
    // ─────────────────────────────────────────────
    // Llamado por TurnManager después de tirar el dado
    public void ShowReachableTiles(int diceRoll)
    {
        ClearSelection();
        selectedToken = this;
        remainingSteps = diceRoll;
        currentPath.Clear();

        // Resaltar solo casillas adyacentes al token
        HighlightAdjacentTiles(currentTile);

        currentTile.SetHighlight(false); // amarillo = posición actual

        Debug.Log($"[PlayerToken] Dado={diceRoll}. Pasos restantes: {remainingSteps}");
    }


    public static void ClearSelection()
    {
        foreach (Tile t in highlightedTiles)
            t.ClearHighlight();
        highlightedTiles.Clear();

        if (selectedToken != null)
        {
            selectedToken.currentTile.ClearHighlight();
            selectedToken = null;
        }

        remainingSteps = 0;
        currentPath.Clear();
    }

    // ─────────────────────────────────────────────
    // MOVIMIENTO
    // ─────────────────────────────────────────────
    void MoveTo(Tile targetTile)
    {
        if (isMoving) return;

        // Actualizar ocupantes
        currentTile.ClearOccupant();
        targetTile.SetOccupant(this);

        // Capturar la casilla
        targetTile.SetOwner(playerData.owner);

        Tile previous = currentTile;
        currentTile = targetTile;

        // Animar
        StartCoroutine(MoveAnimation(targetTile));

        // Confirmar acción al TurnManager
        TurnManager.Instance.ConfirmActionUsed();

        Debug.Log($"[PlayerToken] {playerData.playerName} se movió a " +
                  $"({targetTile.gridX}, {targetTile.gridZ})");
    }

    IEnumerator MoveAnimation(Tile targetTile)
    {
        isMoving = true;

        Vector3 start = transform.position;
        Vector3 end = new Vector3(
        targetTile.transform.position.x,
        targetTile.transform.position.y + targetTile.transform.localScale.y / 2f + tokenHeight,
        targetTile.transform.position.z
    );

        // Arco de salto
        float duration = Vector3.Distance(start, end) / moveSpeed;
        float elapsed = 0f;
        float arcHeight = 0.8f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            // Lerp horizontal + arco vertical
            Vector3 pos = Vector3.Lerp(start, end, t);
            pos.y += arcHeight * Mathf.Sin(t * Mathf.PI);

            transform.position = pos;
            yield return null;
        }

        transform.position = end;
        isMoving = false;
    }
}