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

        // La superficie del tile está en y + mitad de su escala
        float tileTopY = tile.transform.position.y + tile.transform.localScale.y / 2f;
        transform.position = new Vector3(
            tile.transform.position.x,
            tileTopY + tokenHeight,
            tile.transform.position.z
        );
    }

    // ─────────────────────────────────────────────
    // CLICK EN TILE — punto de entrada estático
    // ─────────────────────────────────────────────
    public static void HandleTileClick(Tile clickedTile)
    {
        // ¿Hay un token seleccionado esperando destino?
        if (selectedToken != null)
        {
            // Click en casilla resaltada → mover
            if (highlightedTiles.Contains(clickedTile) && !clickedTile.IsOccupied())
            {
                selectedToken.MoveTo(clickedTile);
                ClearSelection();
                return;
            }

            // Click en otro lado → cancelar selección
            ClearSelection();
            return;
        }

        // ¿Se hizo click sobre un token?
        if (clickedTile.IsOccupied())
        {
            PlayerToken token = clickedTile.occupant;

            // Solo puede seleccionarse el token del jugador activo
            if (!TurnManager.Instance.IsCurrentPlayer(token.playerData)) return;
            if (!TurnManager.Instance.CanAct()) return;
            if (TurnManager.Instance.pendingAction != TurnManager.PlayerAction.Move &&
                TurnManager.Instance.pendingAction != TurnManager.PlayerAction.None) return;

            SelectToken(token);
        }
    }

    // ─────────────────────────────────────────────
    // SELECCIÓN
    // ─────────────────────────────────────────────
    static void SelectToken(PlayerToken token)
    {
        ClearSelection();

        selectedToken = token;
        TurnManager.Instance.SelectAction(TurnManager.PlayerAction.Move);

        // Resaltar casillas alcanzables
        GridManager gm = GridManager.Instance;
        for (int x = 0; x < gm.columns; x++)
        {
            for (int z = 0; z < gm.rows; z++)
            {
                Tile t = gm.GetTile(x, z);
                int dist = token.currentTile.ManhattanDistance(t);

                if (dist > 0 && dist <= token.moveRange && !t.IsOccupied())
                {
                    t.SetHighlight(true);
                    highlightedTiles.Add(t);
                }
            }
        }

        // Resaltar la casilla del token seleccionado
        token.currentTile.SetHighlight(false); // amarillo = seleccionado

        Debug.Log($"[PlayerToken] {token.playerData.playerName} seleccionado. " +
                  $"Casillas alcanzables: {highlightedTiles.Count}");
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