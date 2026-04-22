using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class GameSetup : MonoBehaviour
{
    public static GameSetup Instance { get; private set; }

    [Header("Panel")]
    public GameObject setupPanel;

    [Header("Campos de configuración")]
    public TMP_Dropdown durationDropdown;   // Opcional; si null usa selectedDurationIdx
    public TMP_InputField heroNameInput;
    public TMP_InputField villainNameInput;
    public Button startButton;

    [Header("Botones de duración (alternativa al dropdown)")]
    public Button[] durationButtons;        // [0]=Corta, [1]=Normal, [2]=Larga

    [Header("Resultado dado de esquinas")]
    public TextMeshProUGUI cornerResultText;

    // Corta=25% con timer 10min, Normal=35% sin timer, Larga=50% sin timer
    private static readonly float[] goalFactors  = { 0.25f, 0.35f, 0.50f };
    private static readonly float[] timerSeconds = { 600f,  0f,    0f    };

    private int selectedDurationIdx = 1; // Normal por defecto

    private static readonly Color colorSelected   = new Color(0.15f, 0.55f, 0.15f);
    private static readonly Color colorUnselected = new Color(0.25f, 0.25f, 0.35f);

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        if (setupPanel != null) setupPanel.SetActive(true);
        if (startButton != null) startButton.onClick.AddListener(OnStartClicked);
    }

    void OnStartClicked()
    {
        int idx = durationDropdown != null ? Mathf.Clamp(durationDropdown.value, 0, 2) : 1;

        string heroName    = heroNameInput != null && heroNameInput.text.Trim().Length > 0
            ? heroNameInput.text.Trim() : "Héroe";
        string villainName = villainNameInput != null && villainNameInput.text.Trim().Length > 0
            ? villainNameInput.text.Trim() : "Villano";

        // Dado de esquinas — determina qué esquina ocupa cada jugador
        int heroRoll, villainRoll;
        do {
            heroRoll    = DiceSystem.Instance.RollForCombat();
            villainRoll = DiceSystem.Instance.RollForCombat();
        } while (heroRoll == villainRoll);

        bool heroAtCorner00 = heroRoll > villainRoll;
        string winnerName   = heroAtCorner00 ? heroName : villainName;

        if (cornerResultText != null)
            cornerResultText.text =
                $"Dados de inicio: {heroName} [{heroRoll}] vs {villainName} [{villainRoll}]\n"
              + $"{winnerName} comienza en la esquina superior izquierda.";

        TurnManager.Instance.Configure(heroName, villainName, goalFactors[idx]);
        VictorySystem.Instance?.StartTimer(timerSeconds[idx]);

        if (setupPanel != null) setupPanel.SetActive(false);
        TurnManager.Instance.StartGame(heroAtCorner00);
    }
}
