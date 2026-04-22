using UnityEngine;
using TMPro;

public class GameUI : MonoBehaviour
{
    [Header("Panel Héroe")]
    public TextMeshProUGUI heroName;
    public TextMeshProUGUI heroDE;
    public TextMeshProUGUI heroHP;

    [Header("Panel Villano")]
    public TextMeshProUGUI villainName;
    public TextMeshProUGUI villainDE;
    public TextMeshProUGUI villainHP;

    [Header("Banner de Turno")]
    public TextMeshProUGUI turnText;

    // Colores
    private static readonly Color colorHero = new Color(1f, 0.85f, 0.2f);
    private static readonly Color colorVillain = new Color(0.5f, 0.5f, 1f);
    private static readonly Color colorActive = new Color(1f, 1f, 1f);
    private static readonly Color colorInactive = new Color(0.5f, 0.5f, 0.5f);

    private PlayerData hero;
    private PlayerData villain;

    void Start()
    {
        hero = TurnManager.Instance.hero;
        villain = TurnManager.Instance.villain;

        // Suscribirse a eventos
        hero.onDEChanged.AddListener(_ => RefreshHero());
        hero.onHPChanged.AddListener(_ => RefreshHero());
        villain.onDEChanged.AddListener(_ => RefreshVillain());
        villain.onHPChanged.AddListener(_ => RefreshVillain());
        TurnManager.Instance.onTurnChanged.AddListener(OnTurnChanged);

        // Estado inicial
        RefreshHero();
        RefreshVillain();
        RefreshTurnBanner(TurnManager.Instance.currentPlayer);
    }

    // ── Refresh panels ────────────────────────────
    void RefreshHero()
    {
        if (heroName != null) heroName.text = hero.playerName;
        if (heroDE != null) heroDE.text = $"DEs: {hero.currentDE}";
        if (heroHP != null) heroHP.text = $"HP: {hero.currentHP} / {hero.maxHP}";
    }

    void RefreshVillain()
    {
        if (villainName != null) villainName.text = villain.playerName;
        if (villainDE != null) villainDE.text = $"DEs: {villain.currentDE}";
        if (villainHP != null) villainHP.text = $"HP: {villain.currentHP} / {villain.maxHP}";
    }

    // ── Turn banner ───────────────────────────────
    void OnTurnChanged(PlayerData current)
    {
        RefreshTurnBanner(current);
        RefreshActivePanel(current);
    }

    void RefreshTurnBanner(PlayerData current)
    {
        if (current == null) return;  // ← agregar esta línea
        if (turnText == null) return;

        bool isHero = current.role == PlayerData.Role.Hero;
        turnText.text = $"Turno de: {current.playerName}";
        turnText.color = isHero ? colorHero : colorVillain;
    }

    void RefreshActivePanel(PlayerData current)
    {
        if (current == null) return;
        bool heroActive = current.role == PlayerData.Role.Hero;

        // Panel activo → blanco, inactivo → gris
        SetPanelColor(heroName, heroActive ? colorActive : colorInactive);
        SetPanelColor(heroDE, heroActive ? colorActive : colorInactive);
        SetPanelColor(heroHP, heroActive ? colorActive : colorInactive);

        SetPanelColor(villainName, !heroActive ? colorActive : colorInactive);
        SetPanelColor(villainDE, !heroActive ? colorActive : colorInactive);
        SetPanelColor(villainHP, !heroActive ? colorActive : colorInactive);
    }

    void SetPanelColor(TextMeshProUGUI text, Color color)
    {
        if (text != null) text.color = color;
    }
}