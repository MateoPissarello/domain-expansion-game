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
    public UnityEvent<int> onDiceRolled;

    [Header("Timer de turno")]
    public float turnTimeLimit = 60f;
    private float turnTimer = 0f;
    private bool  turnTimerActive = false;
    public float TurnTimeRemaining => turnTimerActive ? Mathf.Max(0f, turnTimer) : 0f;


    private bool firstRoundComplete = false;
    public bool FirstRoundComplete => firstRoundComplete;
    private PlayerData firstPlayer;

    // ── Flags de turno (usados por efectos de cartas) ──
    public bool blockCombatThisTurn { get; private set; } = false;
    public bool blockBuildingThisTurn { get; private set; } = false;
    public bool zeroDEProductionThisTurn { get; private set; } = false;
    public bool zeroAldeasProductionThisTurn { get; private set; } = false;
    public bool doubleCiudadProductionThisTurn { get; private set; } = false;
    public int extraStepsThisTurn { get; private set; } = 0;
    public int buildingDiscountThisTurn { get; private set; } = 0;

    // Métodos para que CardSystem los active
    public void SetBlockCombat() => blockCombatThisTurn = true;
    public void SetBlockBuilding() => blockBuildingThisTurn = true;
    public void SetZeroDEProduction() => zeroDEProductionThisTurn = true;
    public void SetZeroAldeasProduction() => zeroAldeasProductionThisTurn = true;
    public void SetDoubleCiudadProduction() => doubleCiudadProductionThisTurn = true;
    public void SetExtraSteps(int steps) => extraStepsThisTurn += steps;
    public void SetBuildingDiscount(int d) => buildingDiscountThisTurn = Mathf.Max(buildingDiscountThisTurn, d);

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Update()
    {
        if (!turnTimerActive) return;
        turnTimer -= Time.deltaTime;
        if (turnTimer <= 0f) { turnTimerActive = false; EndTurn(); }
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

    // cornerIdx: 0=InfIzq(0,0)  1=InfDer(cols-1,0)  2=SupIzq(0,rows-1)  3=SupDer(cols-1,rows-1)
    // heroGoesFirst: true si el Héroe ganó el dado inicial y por tanto empieza
    public void StartGame(int winnerCornerIdx = 0, bool heroGoesFirst = true)
    {
        int cols = GridManager.Instance.columns;
        int rows = GridManager.Instance.rows;

        (int x, int z)[] corners = { (0,0), (cols-1,0), (0,rows-1), (cols-1,rows-1) };
        (int x, int z)[] rivals  = { (cols-1,rows-1), (0,rows-1), (cols-1,0), (0,0) };

        int idx = Mathf.Clamp(winnerCornerIdx, 0, 3);
        var (wx, wz) = corners[idx];
        var (rx, rz) = rivals[idx];

        Tile heroStart    = heroGoesFirst
            ? GridManager.Instance.GetTile(wx, wz)
            : GridManager.Instance.GetTile(rx, rz);
        Tile villainStart = heroGoesFirst
            ? GridManager.Instance.GetTile(rx, rz)
            : GridManager.Instance.GetTile(wx, wz);

        turnNumber    = 1;
        currentPlayer = heroGoesFirst ? hero : villain;
        firstPlayer = currentPlayer;

        CalculatePowerGoal();

        heroToken.PlaceOnTile(heroStart);
        villainToken.PlaceOnTile(villainStart);
        BuildingSystem.Instance.PlaceStartingBuildings(heroStart, villainStart);

        PlayerToken activeToken = heroGoesFirst ? heroToken : villainToken;
        Camera.main.GetComponent<IsometricCamera>()?.FocusOnTarget(activeToken.transform);
        Debug.Log($"[TurnManager] ¡Partida iniciada! Empieza {currentPlayer.playerName}. Meta de Poder: {powerGoal}");
        onTurnChanged?.Invoke(currentPlayer);   // notifica UI del jugador inicial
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
        // Reset flags de turno
        blockCombatThisTurn = false;
        blockBuildingThisTurn = false;
        zeroDEProductionThisTurn = false;
        zeroAldeasProductionThisTurn = false;
        doubleCiudadProductionThisTurn = false;
        extraStepsThisTurn = 0;
        buildingDiscountThisTurn = 0;

        if (DiceSystem.Instance == null)
        {
            Debug.LogError("[TurnManager] DiceSystem no encontrado.");
            return;
        }

        int buildingDEs = zeroDEProductionThisTurn ? 0 : BuildingSystem.Instance.ProduceDEs(currentPlayer, zeroAldeasProductionThisTurn, doubleCiudadProductionThisTurn);
        int strategicDEs = StrategicLocationManager.Instance?.ProduceDEs(currentPlayer) ?? 0;
        int strategicPow = StrategicLocationManager.Instance?.ProducePower(currentPlayer) ?? 0;

        int totalDEs = buildingDEs + strategicDEs;
        if (totalDEs > 0) currentPlayer.AddDE(totalDEs);
        if (strategicPow > 0) currentPlayer.AddPower(strategicPow);

        DiceSystem.Instance.Reset();
        EnterPhase(TurnPhase.RollDice);
    }

    void HandleEndOfTurn()
    {
        if (CheckVictory()) return;

        currentPlayer = (currentPlayer == hero) ? villain : hero;
        if (currentPlayer == hero) turnNumber++;

        if (!firstRoundComplete && currentPlayer == firstPlayer)
            firstRoundComplete = true;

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

        int result = DiceSystem.Instance.Roll() + extraStepsThisTurn;
        extraStepsThisTurn = 0; // resetear después de usar
        Debug.Log($"[Dado] Resultado: {result}");
        onDiceRolled?.Invoke(result);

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
        // Inicia cuenta regresiva: si no termina el turno en turnTimeLimit segundos, lo hace automáticamente
        turnTimer       = turnTimeLimit;
        turnTimerActive = true;
    }

    public void EndTurn()
    {
        if (currentPhase != TurnPhase.Action) { Debug.LogWarning("[TurnManager] Solo puedes terminar en fase Action."); return; }
        turnTimerActive = false;
        PlayerToken.ClearSelection();
        Debug.Log($"[TurnManager] {currentPlayer.playerName} terminó su turno.");
        EnterPhase(TurnPhase.EndOfTurn);
    }
    void TryShowBuildingOnCurrentTile()
    {
        if (!firstRoundComplete) return;
        if (blockBuildingThisTurn) return;

        PlayerToken activeToken = (currentPlayer == hero) ? heroToken : villainToken;
        Tile tile = activeToken.currentTile;

        if (tile == null) return;
        if (tile.owner != currentPlayer.owner) return;

        bool canAldea = BuildingSystem.Instance.CanBuildAldea(tile, currentPlayer);
        bool canCiudad = BuildingSystem.Instance.CanUpgrade(tile, currentPlayer);
        bool hasCities = BuildingSystem.Instance.GetCities(currentPlayer).Count > 0;
        bool canExpand = currentPlayer.currentDE >= BuildingSystem.EXPAND_COST && hasCities;

        if (canAldea || canCiudad || canExpand)
            BuildingUI.Instance?.ShowForTile(tile, currentPlayer);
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
