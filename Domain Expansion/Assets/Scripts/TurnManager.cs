using UnityEngine;
using UnityEngine.Events;

public class TurnManager : MonoBehaviour
{
    public static TurnManager Instance { get; private set; }

    [Header("Jugadores")]
    public PlayerData hero;
    public PlayerData villain;

    [Header("Tokens")]
    public PlayerToken heroToken;
    public PlayerToken villainToken;

    [Header("Setup")]
    public bool waitForSetup = false;

    public PlayerData currentPlayer { get; private set; }
    public int turnNumber { get; private set; } = 1;
    public int powerGoal { get; private set; }

    private float goalFactor = 0.35f;

    public enum TurnPhase { StartOfTurn, RollDice, Action, EndOfTurn }
    public TurnPhase currentPhase { get; private set; }

    public enum PlayerAction { None, Move, Build, Attack }
    public PlayerAction pendingAction { get; private set; } = PlayerAction.None;
    public bool actionUsed { get; private set; } = false;

    public UnityEvent<PlayerData> onTurnChanged;
    public UnityEvent<TurnPhase> onPhaseChanged;
    public UnityEvent<int> onTurnNumber;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        if (hero == null || villain == null)
        {
            Debug.LogError("[TurnManager] Asigna Hero y Villain en el Inspector.");
            return;
        }
        if (!waitForSetup) StartGame();
    }

    // Called by GameSetup before StartGame
    public void Configure(string heroName, string villainName, float factor)
    {
        if (hero != null) hero.playerName = heroName;
        if (villain != null) villain.playerName = villainName;
        goalFactor = Mathf.Clamp(factor, 0.1f, 1f);
    }

    public void StartGame(bool heroAtCorner00 = true)
    {
        turnNumber = 1;
        currentPlayer = hero;

        CalculatePowerGoal();

        Tile heroStart = heroAtCorner00
            ? GridManager.Instance.GetTile(0, 0)
            : GridManager.Instance.GetTile(GridManager.Instance.columns - 1, GridManager.Instance.rows - 1);
        Tile villainStart = heroAtCorner00
            ? GridManager.Instance.GetTile(GridManager.Instance.columns - 1, GridManager.Instance.rows - 1)
            : GridManager.Instance.GetTile(0, 0);

        heroToken.PlaceOnTile(heroStart);
        villainToken.PlaceOnTile(villainStart);

        BuildingSystem.Instance.PlaceStartingBuildings(heroStart, villainStart);

        Camera.main.GetComponent<IsometricCamera>()?.FocusOnTarget(heroToken.transform);
        Debug.Log($"[TurnManager] ¡Partida iniciada! Meta de Poder: {powerGoal}");
        EnterPhase(TurnPhase.StartOfTurn);
    }

    void CalculatePowerGoal()
    {
        int normal = GridManager.Instance.CountTilesByType(Tile.TileType.Normal);
        int special = GridManager.Instance.CountTilesByType(Tile.TileType.DilemaMoral)
                    + GridManager.Instance.CountTilesByType(Tile.TileType.EventoMundo);
        int strategic = GridManager.Instance.CountTilesByType(Tile.TileType.Estrategica);

        int maxPower = (normal * 1) + (special * 2) + (strategic * 2);
        powerGoal = Mathf.Max(1, Mathf.RoundToInt(maxPower * goalFactor));
        Debug.Log($"[TurnManager] Poder máximo teórico: {maxPower} → Meta ({goalFactor:P0}): {powerGoal}");
    }

    void EnterPhase(TurnPhase phase)
    {
        currentPhase = phase;
        onPhaseChanged?.Invoke(phase);

        Debug.Log($"[TurnManager] Turno {turnNumber} — {currentPlayer.playerName} — Fase: {phase}");

        switch (phase)
        {
            case TurnPhase.StartOfTurn: HandleStartOfTurn(); break;
            case TurnPhase.RollDice:
                Debug.Log($"[TurnManager] {currentPlayer.playerName} debe lanzar el dado.");
                break;
            case TurnPhase.Action:
                actionUsed = false;
                pendingAction = PlayerAction.None;
                break;
            case TurnPhase.EndOfTurn: HandleEndOfTurn(); break;
        }
    }

    void HandleStartOfTurn()
    {
        if (DiceSystem.Instance == null)
        {
            Debug.LogError("[TurnManager] DiceSystem no encontrado.");
            return;
        }

        int buildingDEs   = BuildingSystem.Instance.ProduceDEs(currentPlayer);
        int strategicDEs  = StrategicLocationManager.Instance?.ProduceDEs(currentPlayer) ?? 0;
        int strategicPow  = StrategicLocationManager.Instance?.ProducePower(currentPlayer) ?? 0;

        int totalDEs = buildingDEs + strategicDEs;
        if (totalDEs > 0)   currentPlayer.AddDE(totalDEs);
        if (strategicPow > 0) currentPlayer.AddPower(strategicPow);

        DiceSystem.Instance.Reset();
        EnterPhase(TurnPhase.RollDice);
    }

    void HandleEndOfTurn()
    {
        if (CheckVictory()) return;

        currentPlayer = (currentPlayer == hero) ? villain : hero;
        if (currentPlayer == hero) turnNumber++;

        onTurnChanged?.Invoke(currentPlayer);
        onTurnNumber?.Invoke(turnNumber);

        PlayerToken activeToken = (currentPlayer == hero) ? heroToken : villainToken;
        Camera.main.GetComponent<IsometricCamera>()?.FocusOnTarget(activeToken.transform);

        Debug.Log($"[TurnManager] Ahora juega: {currentPlayer.playerName}");
        EnterPhase(TurnPhase.StartOfTurn);
    }

    public void RollDiceAndMove()
    {
        if (currentPhase != TurnPhase.RollDice)
        {
            Debug.LogWarning("[Dado] BLOQUEADO: no es fase RollDice.");
            return;
        }

        int result = DiceSystem.Instance.Roll();
        Debug.Log($"[Dado] Resultado: {result}");

        EnterPhase(TurnPhase.Action);

        PlayerToken activeToken = (currentPlayer == hero) ? heroToken : villainToken;
        activeToken.ShowReachableTiles(result);
    }

    public void SelectAction(PlayerAction action)
    {
        if (currentPhase != TurnPhase.Action) { Debug.LogWarning("[TurnManager] No es fase de acción."); return; }
        if (actionUsed) { Debug.LogWarning("[TurnManager] Ya usaste tu acción."); return; }
        pendingAction = action;
    }

    public void ConfirmActionUsed()
    {
        actionUsed = true;
        pendingAction = PlayerAction.None;
    }

    public void EndTurn()
    {
        if (currentPhase != TurnPhase.Action) { Debug.LogWarning("[TurnManager] Solo puedes terminar en fase Action."); return; }
        PlayerToken.ClearSelection();
        Debug.Log($"[TurnManager] {currentPlayer.playerName} terminó su turno.");
        EnterPhase(TurnPhase.EndOfTurn);
    }

    bool CheckVictory()
    {
        if (hero.currentPower >= powerGoal)
        {
            Debug.Log($"[TurnManager] ¡{hero.playerName} alcanzó la meta de Poder ({powerGoal})!");
            VictorySystem.Instance?.DeclareVictory(hero, "Poder");
            return true;
        }
        if (villain.currentPower >= powerGoal)
        {
            Debug.Log($"[TurnManager] ¡{villain.playerName} alcanzó la meta de Poder ({powerGoal})!");
            VictorySystem.Instance?.DeclareVictory(villain, "Poder");
            return true;
        }

        int totalTiles = GridManager.Instance.columns * GridManager.Instance.rows;
        if (GridManager.Instance.CountTilesOwnedBy(currentPlayer.owner) >= totalTiles)
        {
            Debug.Log($"[TurnManager] ¡{currentPlayer.playerName} domina el mapa completo!");
            VictorySystem.Instance?.DeclareVictory(currentPlayer, "Dominio Total");
            return true;
        }

        return false;
    }

    public bool IsCurrentPlayer(PlayerData player) => player == currentPlayer;
    public bool IsActionPhase() => currentPhase == TurnPhase.Action;
    public bool CanAct() => IsActionPhase() && !actionUsed;
}
