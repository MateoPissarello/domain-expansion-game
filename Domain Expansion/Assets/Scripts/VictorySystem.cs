using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class VictorySystem : MonoBehaviour
{
    public static VictorySystem Instance { get; private set; }

    [Header("Panel de Victoria")]
    public GameObject victoryPanel;
    public TextMeshProUGUI winnerText;
    public TextMeshProUGUI reasonText;
    public Button restartButton;
    public Button quitButton;

    [Header("Botón de Rendición (visible durante partida)")]
    public Button surrenderButton;

    [Header("Temporizador")]
    public TextMeshProUGUI timerText;  // null = no mostrar timer

    private float timeRemaining;
    private bool timerActive = false;
    private bool gameOver    = false;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        if (victoryPanel != null) victoryPanel.SetActive(false);
        if (timerText   != null) timerText.gameObject.SetActive(false);  // oculto hasta que haya timer
        if (restartButton  != null) restartButton.onClick.AddListener(OnRestart);
        if (quitButton     != null) quitButton.onClick.AddListener(OnQuit);
        if (surrenderButton != null) surrenderButton.onClick.AddListener(OnSurrender);
    }

    // Called by GameSetup; seconds=0 disables the timer
    public void StartTimer(float seconds)
    {
        if (seconds <= 0) return;
        timeRemaining = seconds;
        timerActive   = true;
        if (timerText != null)
        {
            timerText.gameObject.SetActive(true);
            UpdateTimerDisplay();
        }
    }

    void Update()
    {
        if (!timerActive || gameOver) return;

        timeRemaining -= Time.deltaTime;
        UpdateTimerDisplay();

        if (timeRemaining <= 0f)
        {
            timerActive = false;
            OnTimerExpired();
        }
    }

    void UpdateTimerDisplay()
    {
        if (timerText == null) return;
        int m = Mathf.FloorToInt(timeRemaining / 60f);
        int s = Mathf.FloorToInt(timeRemaining % 60f);
        timerText.text = $"{m:00}:{s:00}";
        timerText.color = timeRemaining <= 60f ? Color.red : Color.white;
    }

    void OnTimerExpired()
    {
        var hero    = TurnManager.Instance.hero;
        var villain = TurnManager.Instance.villain;
        PlayerData winner;
        if (hero.currentPower != villain.currentPower)
            winner = hero.currentPower > villain.currentPower ? hero : villain;
        else
            winner = hero.currentDE >= villain.currentDE ? hero : villain; // desempate por DEs
        DeclareVictory(winner, "Tiempo");
    }

    public void DeclareVictory(PlayerData winner, string reason)
    {
        if (gameOver) return;
        gameOver    = true;
        timerActive = false;

        Debug.Log($"[VictorySystem] ¡{winner.playerName} gana por {reason}!");

        if (surrenderButton != null) surrenderButton.gameObject.SetActive(false);
        if (victoryPanel != null) victoryPanel.SetActive(true);

        string roleLabel = winner.role == PlayerData.Role.Hero ? "Héroe" : "Villano";
        if (winnerText != null)
            winnerText.text = $"¡{winner.playerName} ({roleLabel}) gana!";
        if (reasonText != null)
            reasonText.text = GetReasonText(reason, winner);
    }

    string GetReasonText(string reason, PlayerData winner) => reason switch
    {
        "Poder"          => $"Alcanzó la meta de {TurnManager.Instance.powerGoal} Poder.",
        "Dominio Total"  => "Dominó el mapa completo.",
        "Tiempo"         => $"Tenía más Poder al acabar el tiempo ({winner.currentPower} pts).",
        "Rendición"      => "El rival se rindió.",
        _                => reason
    };

    void OnSurrender()
    {
        if (gameOver) return;
        PlayerData loser  = TurnManager.Instance.currentPlayer;
        PlayerData winner = loser == TurnManager.Instance.hero
            ? TurnManager.Instance.villain
            : TurnManager.Instance.hero;
        DeclareVictory(winner, "Rendición");
    }

    void OnRestart()
    {
        UnityEngine.SceneManagement.SceneManager.LoadScene(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
    }

    void OnQuit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
