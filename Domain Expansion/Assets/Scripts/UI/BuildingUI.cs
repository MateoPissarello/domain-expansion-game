using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class BuildingUI : MonoBehaviour
{
    public static BuildingUI Instance { get; private set; }

    public bool IsBlocking => buildPanel != null && buildPanel.activeSelf;

    [Header("Panel de Construcción")]
    public GameObject buildPanel;
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI infoText;

    [Header("Botones")]
    public Button btnBuildAldea;
    public Button btnUpgradeCiudad;
    public Button btnExpand;
    public Button btnUpgradeStrategic;
    public Button btnClose;

    [Header("Expand — selección de casilla")]
    public GameObject expandPanel;
    public TextMeshProUGUI expandInfoText;
    public Button btnCancelExpand;

    // Estado interno
    private Tile currentTile;
    private PlayerData currentPlayer;
    private Tile selectedCityForExpand;
    private List<Tile> expandHighlights = new List<Tile>();

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        if (buildPanel != null) buildPanel.SetActive(false);
        if (expandPanel != null) expandPanel.SetActive(false);

        if (btnBuildAldea != null) btnBuildAldea.onClick.AddListener(OnBuildAldea);
        if (btnUpgradeCiudad != null) btnUpgradeCiudad.onClick.AddListener(OnUpgradeCiudad);
        if (btnExpand != null) btnExpand.onClick.AddListener(OnStartExpand);
        if (btnUpgradeStrategic != null) btnUpgradeStrategic.onClick.AddListener(OnUpgradeStrategic);
        if (btnClose != null) btnClose.onClick.AddListener(OnClose);
        if (btnCancelExpand != null) btnCancelExpand.onClick.AddListener(OnCancelExpand);
    }

    // ── Modo Consolidar: resaltar casillas propias, sin overlay ─────────────
    public void ShowConsolidateMode(PlayerData player)
    {
        currentPlayer = player;
        currentTile   = null;

        CloseAll();

        foreach (Tile t in GridManager.Instance.grid)
        {
            if (t.owner != player.owner) continue;
            bool useful = BuildingSystem.Instance.CanBuildAldea(t, player)
                       || BuildingSystem.Instance.CanUpgrade(t, player)
                       || (t.type == Tile.TileType.Estrategica
                           && (StrategicLocationManager.Instance?.GetLocation(t)?.CanUpgrade(player) ?? false));
            if (useful)
            {
                t.SetHighlight(true);
                expandHighlights.Add(t);
            }
        }

        // Registrar callback: al clickear una casilla resaltada abre el BuildPanel directamente
        GridManager.Instance.SetExpandCallback(OnConsolidateTileClicked);
    }

    void OnConsolidateTileClicked(Tile clicked)
    {
        if (!expandHighlights.Contains(clicked)) return;
        ClearExpandHighlights();
        GridManager.Instance.SetExpandCallback(null);
        ShowForTile(clicked, currentPlayer);
    }

    // Cierra todos los paneles y limpia estado (llamado al cambiar de turno o fase)
    public void CloseAll()
    {
        ClearExpandHighlights();
        GridManager.Instance?.SetExpandCallback(null);
        selectedCityForExpand = null;
        expandPanel?.SetActive(false);
        buildPanel?.SetActive(false);
        currentTile = null;
    }

    // ── Entrada principal ─────────────────────────
    public void ShowForTile(Tile tile, PlayerData player)
    {
        currentTile = tile;
        currentPlayer = player;

        RefreshPanel();
        buildPanel?.SetActive(true);
    }

    void RefreshPanel()
    {
        bool hasCities = BuildingSystem.Instance.GetCities(currentPlayer).Count > 0;
        bool canExpand = currentPlayer.currentDE >= BuildingSystem.EXPAND_COST && hasCities;

        if (currentTile.type == Tile.TileType.Estrategica)
            RefreshStrategicPanel(canExpand);
        else
            RefreshNormalPanel(canExpand);
    }

    void RefreshNormalPanel(bool canExpand)
    {
        bool canAldea  = BuildingSystem.Instance.CanBuildAldea(currentTile, currentPlayer);
        bool canCiudad = BuildingSystem.Instance.CanUpgrade(currentTile, currentPlayer);

        string tileStatus = currentTile.buildingType switch
        {
            Tile.BuildingType.Aldea  => "Aldea",
            Tile.BuildingType.Ciudad => "Ciudad",
            _ => "Casilla vacía"
        };

        if (titleText != null) titleText.text = $"Casilla propia — {tileStatus}";
        if (infoText  != null) infoText.text  = $"DEs: {currentPlayer.currentDE} | Poder: {currentPlayer.currentPower}";

        SetButtonState(btnBuildAldea,    canAldea,  $"Construir Aldea ({BuildingSystem.ALDEA_COST} DEs) → +1 Poder",
            new Color(0.15f, 0.50f, 0.15f));
        SetButtonState(btnUpgradeCiudad, canCiudad, $"Mejorar a Ciudad ({BuildingSystem.CIUDAD_COST} DEs) → +3 Poder",
            new Color(0.65f, 0.45f, 0.05f));
        SetButtonState(btnExpand,        canExpand, $"Expandir Ciudad ({BuildingSystem.EXPAND_COST} DE) → +1 Poder",
            new Color(0.10f, 0.30f, 0.60f));

        if (btnUpgradeStrategic != null) btnUpgradeStrategic.gameObject.SetActive(false);

        if (!canAldea && !canCiudad && !canExpand && infoText != null)
            infoText.text += "\nNo hay acciones disponibles en esta casilla.";
    }

    void RefreshStrategicPanel(bool canExpand)
    {
        var loc = StrategicLocationManager.Instance?.GetLocation(currentTile);
        string locName = LocTypeName(loc?.locationType);
        string state   = loc == null ? "Sin activar"
                       : loc.isUpgraded  ? "Mejorada"
                       : loc.isActivated ? "Normal"
                       : "Sin activar";

        if (titleText != null) titleText.text = $"{locName} — {state}";
        if (infoText  != null)
            infoText.text = $"DEs: {currentPlayer.currentDE} | {GetStrategicEffectDesc(loc)}";

        // Ocultar botones normales de construcción
        if (btnBuildAldea   != null) btnBuildAldea.gameObject.SetActive(false);
        if (btnUpgradeCiudad != null) btnUpgradeCiudad.gameObject.SetActive(false);

        // Mostrar botón de mejora estratégica
        if (btnUpgradeStrategic != null)
        {
            btnUpgradeStrategic.gameObject.SetActive(true);
            bool canUpgrade = loc != null && loc.CanUpgrade(currentPlayer);
            string cost = loc != null ? $"{loc.UpgradeCost} DEs" : "?";
            SetButtonState(btnUpgradeStrategic, canUpgrade, $"Mejorar ubicación ({cost})",
                new Color(0.60f, 0.20f, 0.70f));
        }

        SetButtonState(btnExpand, canExpand, $"Expandir Ciudad ({BuildingSystem.EXPAND_COST} DE) → +1 Poder",
            new Color(0.10f, 0.30f, 0.60f));
    }

    // ── Helpers de texto estratégico ──────────────
    static string LocTypeName(StrategicLocation.LocationType? type) => type switch
    {
        StrategicLocation.LocationType.MinaCentral       => "Mina Central",
        StrategicLocation.LocationType.FortalezaMayor    => "Fortaleza Mayor",
        StrategicLocation.LocationType.SantuarioAntiguo  => "Santuario Antiguo",
        StrategicLocation.LocationType.PuertoComercial   => "Puerto Comercial",
        StrategicLocation.LocationType.TorreDeVigilancia => "Torre de Vigilancia",
        _ => "Ubicación Estratégica"
    };

    static string GetStrategicEffectDesc(StrategicLocation loc)
    {
        if (loc == null) return "Efecto desconocido";
        bool u = loc.isUpgraded;
        return loc.locationType switch
        {
            StrategicLocation.LocationType.MinaCentral =>
                u ? "+4 DEs/ronda, +1 Poder/ronda" : "+2 DEs/ronda | Mejora: +4 DEs +1 Poder",
            StrategicLocation.LocationType.FortalezaMayor =>
                u ? "+3 dado defensivo, atacante pierde 1 Poder si falla" : "+2 dado defensivo | Mejora: +3 dado +penalidad",
            StrategicLocation.LocationType.SantuarioAntiguo =>
                u ? "+2 Poder/ronda, +3 DEs/ronda" : "+1 Poder/ronda, +2 DEs/ronda | Mejora: +2/+3",
            StrategicLocation.LocationType.PuertoComercial =>
                u ? "Mov gratis 1x/turno, +2 DEs por combate ganado" : "Mov (2 DEs), +1 DE/combate ganado | Mejora: gratis +2",
            StrategicLocation.LocationType.TorreDeVigilancia =>
                u ? "Ver 2 cartas/descartar 1, +2 Poder al ganar combate" : "Ver carta antes de aceptar, +1 Poder/combate | Mejora: x2",
            _ => ""
        };
    }

    // ── Acciones ──────────────────────────────────
    void OnBuildAldea()
    {
        bool ok = BuildingSystem.Instance.BuildAldea(currentTile, currentPlayer);
        if (ok)
        {
            Debug.Log("[BuildingUI] Aldea construida.");
            OnClose();
        }
        else
        {
            if (infoText != null) infoText.text = "No se puede construir aldea aquí.";
        }
    }

    void OnUpgradeCiudad()
    {
        bool ok = BuildingSystem.Instance.UpgradeToCiudad(currentTile, currentPlayer);
        if (ok)
        {
            Debug.Log("[BuildingUI] Mejorado a Ciudad.");
            OnClose();
        }
        else
        {
            if (infoText != null) infoText.text = "No se puede mejorar aquí.";
        }
    }

    void OnUpgradeStrategic()
    {
        bool ok = StrategicLocationManager.Instance != null &&
                  StrategicLocationManager.Instance.TryUpgrade(currentTile, currentPlayer);
        if (ok)
        {
            Debug.Log("[BuildingUI] Ubicación estratégica mejorada.");
            OnClose();
        }
        else
        {
            if (infoText != null) infoText.text = "No se puede mejorar esta ubicación (DEs insuficientes o ya mejorada).";
        }
    }

    void OnStartExpand()
    {
        // Si hay una sola ciudad, usarla directamente
        // Si hay varias, el jugador elige desde cuál expandir
        var cities = BuildingSystem.Instance.GetCities(currentPlayer);

        if (cities.Count == 0)
        {
            if (expandInfoText != null) expandInfoText.text = "No tenés ciudades para expandir.";
            return;
        }

        // Ocultar panel principal, mostrar panel de expansión
        buildPanel?.SetActive(false);
        expandPanel?.SetActive(true);

        if (cities.Count == 1)
        {
            // Una sola ciudad → resaltar sus adyacentes directamente
            selectedCityForExpand = cities[0];
            HighlightExpandTargets(selectedCityForExpand);
            if (expandInfoText != null)
                expandInfoText.text = $"Seleccioná una casilla adyacente a tu ciudad en " +
                                      $"({selectedCityForExpand.gridX},{selectedCityForExpand.gridZ})";
        }
        else
        {
            // Varias ciudades → resaltar todas las ciudades primero
            HighlightCities(cities);
            if (expandInfoText != null)
                expandInfoText.text = "Seleccioná desde qué ciudad querés expandir.";
        }

        // Registrar callback de click en GridManager
        GridManager.Instance.SetExpandCallback(OnExpandTileClicked);
    }

    void HighlightExpandTargets(Tile city)
    {
        ClearExpandHighlights();
        foreach (Tile neighbor in GridManager.Instance.GetNeighbors(city))
        {
            // Solo casillas que no sean propias con ciudad
            if (neighbor.owner == currentPlayer.owner &&
                neighbor.buildingType == Tile.BuildingType.Ciudad) continue;

            neighbor.SetHighlight(true);
            expandHighlights.Add(neighbor);
        }
    }

    void HighlightCities(List<Tile> cities)
    {
        ClearExpandHighlights();
        foreach (Tile city in cities)
        {
            city.SetHighlight(false); // amarillo = ciudad seleccionable
            expandHighlights.Add(city);
        }
    }

    // Llamado por GridManager cuando el jugador hace click durante expansión
    public void OnExpandTileClicked(Tile clicked)
    {
        var cities = BuildingSystem.Instance.GetCities(currentPlayer);

        // Si aún no eligió ciudad → el click es sobre una ciudad
        if (selectedCityForExpand == null)
        {
            if (cities.Contains(clicked))
            {
                selectedCityForExpand = clicked;
                HighlightExpandTargets(clicked);
                if (expandInfoText != null)
                    expandInfoText.text = $"Ahora seleccioná la casilla hacia donde expandir.";
            }
            return;
        }

        // Ya eligió ciudad → el click es sobre el destino
        if (expandHighlights.Contains(clicked))
        {
            ClearExpandHighlights();
            bool ok = BuildingSystem.Instance.ExpandFromCity(selectedCityForExpand, clicked, currentPlayer);
            if (ok) Debug.Log("[BuildingUI] Expansión realizada.");

            OnCancelExpand();
        }
    }

    void OnCancelExpand()
    {
        ClearExpandHighlights();
        GridManager.Instance.SetExpandCallback(null);
        selectedCityForExpand = null;
        expandPanel?.SetActive(false);
        buildPanel?.SetActive(false);
    }

    void OnClose()
    {
        ClearExpandHighlights();
        GridManager.Instance.SetExpandCallback(null);
        selectedCityForExpand = null;
        expandPanel?.SetActive(false);
        buildPanel?.SetActive(false);

        // Restaurar visibilidad de botones para la próxima apertura
        if (btnBuildAldea    != null) btnBuildAldea.gameObject.SetActive(true);
        if (btnUpgradeCiudad != null) btnUpgradeCiudad.gameObject.SetActive(true);
        if (btnUpgradeStrategic != null) btnUpgradeStrategic.gameObject.SetActive(false);

        currentTile = null;
        currentPlayer = null;
    }

    void ClearExpandHighlights()
    {
        foreach (Tile t in expandHighlights) t.ClearHighlight();
        expandHighlights.Clear();
    }

    static readonly Color disabledBtnColor = new Color(0.25f, 0.25f, 0.25f, 0.55f);
    static readonly Color disabledTxtColor = new Color(0.55f, 0.55f, 0.55f, 0.8f);

    static void SetButtonState(Button btn, bool interactable, string label, Color activeColor)
    {
        if (btn == null) return;
        btn.interactable = interactable;

        // Colores del ColorBlock: desactivar override de Unity para manejar manualmente
        var cb = btn.colors;
        cb.normalColor    = Color.white;
        cb.disabledColor  = Color.white;  // evitar que Unity aplique su propio tint
        btn.colors = cb;

        var img = btn.GetComponent<UnityEngine.UI.Image>();
        if (img != null)
            img.color = interactable ? activeColor : disabledBtnColor;

        var tmp = btn.GetComponentInChildren<TextMeshProUGUI>();
        if (tmp != null)
        {
            tmp.text  = label;
            tmp.color = interactable ? Color.white : disabledTxtColor;
        }
    }
}