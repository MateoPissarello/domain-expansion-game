using UnityEngine;
using TMPro;

public class GameUI : MonoBehaviour
{
    [Header("Panel Héroe")]
    public TextMeshProUGUI heroName;
    public TextMeshProUGUI heroDE;
    public TextMeshProUGUI heroPower;

    [Header("Panel Villano")]
    public TextMeshProUGUI villainName;
    public TextMeshProUGUI villainDE;
    public TextMeshProUGUI villainPower;

    [Header("Banner de Turno")]
    public TextMeshProUGUI turnText;
    public TextMeshProUGUI powerGoalText;

    private static readonly Color colorHero = new Color(1f, 0.85f, 0.2f);
    private static readonly Color colorVillain = new Color(0.5f, 0.5f, 1f);
    private static readonly Color colorActive = new Color(1f, 1f, 1f);
    private static readonly Color colorInactive = new Color(0.5f, 0.5f, 0.5f);

    private PlayerData hero;
    private PlayerData villain;
    private bool initialized = false;

    void Start()
    {
        hero = TurnManager.Instance.hero;
        villain = TurnManager.Instance.villain;

        hero.onDEChanged.AddListener(_ => RefreshHero());
        hero.onPowerChanged.AddListener(_ => RefreshHero());
        villain.onDEChanged.AddListener(_ => RefreshVillain());
        villain.onPowerChanged.AddListener(_ => RefreshVillain());
        TurnManager.Instance.onTurnChanged.AddListener(OnTurnChanged);

        RefreshHero();
        RefreshVillain();
        RefreshTurnBanner(TurnManager.Instance.currentPlayer);
        RefreshActivePanel(TurnManager.Instance.currentPlayer);
        RefreshPowerGoal();
        initialized = true;
    }

    void Update()
    {
        if (!initialized && TurnManager.Instance?.currentPlayer != null)
        {
            RefreshTurnBanner(TurnManager.Instance.currentPlayer);
            RefreshActivePanel(TurnManager.Instance.currentPlayer);
            initialized = true;
        }
    }

    void RefreshHero()
    {
        if (heroName != null) heroName.text = hero.playerName;
        if (heroDE != null) heroDE.text = $"DEs: {hero.currentDE}";
        if (heroPower != null) heroPower.text = $"Poder: {hero.currentPower}";
    }

    void RefreshVillain()
    {
        if (villainName != null) villainName.text = villain.playerName;
        if (villainDE != null) villainDE.text = $"DEs: {villain.currentDE}";
        if (villainPower != null) villainPower.text = $"Poder: {villain.currentPower}";
    }

    void RefreshPowerGoal()
    {
        if (powerGoalText != null)
            powerGoalText.text = $"Meta: {TurnManager.Instance.powerGoal} Poder";
    }

    void OnTurnChanged(PlayerData current)
    {
        RefreshTurnBanner(current);
        RefreshActivePanel(current);
    }

    void RefreshTurnBanner(PlayerData current)
    {
        if (current == null || turnText == null) return;
        bool isHero = current.role == PlayerData.Role.Hero;
        turnText.text = $"Turno de: {current.playerName}";
        turnText.color = isHero ? colorHero : colorVillain;
    }

    void RefreshActivePanel(PlayerData current)
    {
        if (current == null) return;
        bool heroActive = current.role == PlayerData.Role.Hero;

        SetColor(heroName, heroActive ? colorActive : colorInactive);
        SetColor(heroDE, heroActive ? colorActive : colorInactive);
        SetColor(heroPower, heroActive ? colorActive : colorInactive);

        SetColor(villainName, !heroActive ? colorActive : colorInactive);
        SetColor(villainDE, !heroActive ? colorActive : colorInactive);
        SetColor(villainPower, !heroActive ? colorActive : colorInactive);
    }

    void SetColor(TextMeshProUGUI text, Color color)
    {
        if (text != null) text.color = color;
    }
}
