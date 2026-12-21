using System;
using HarmonyLib;
using TMPro;
using UnityEngine;
using Il2CppInterop.Runtime;
using UnityEngine.UI;

// Host-local tablet. All objective state belongs to ProtocolCampaign.
internal static class UnknownTablet
{
    private static GameObject _root;
    private static RectTransform _rootRect;
    private static TMP_Text _missionHud;
    private static TMP_Text _tabletText;
    private static TMP_Text _inspectText;
    private static TMP_Text _arrowText;
    private static GameObject _tabletPanel;
    private static GameObject _arrowPanel;
    private static bool _open;
    private static bool _active;
    private static float _nextRefresh;

    public static void Tick(bool soloMatch)
    {
        if (!soloMatch)
        {
            if (_active) Reset();
            return;
        }

        _active = true;
        ProtocolCampaign.Begin();
        ProtocolCampaign.Tick();
        TheImitatorEntity.Tick(soloMatch);

        if (_root == null) CreateUi();
        if (_root == null) return;

        HandleInput();
        if (Time.unscaledTime >= _nextRefresh)
        {
            _nextRefresh = Time.unscaledTime + 0.12f;
            RefreshMissionAndNavigation();
        }
    }

    private static void CreateUi()
    {
        try
        {
            _root = new GameObject("TheUnknown_TabletCanvas", Il2CppType.Of<RectTransform>());
            UnityEngine.Object.DontDestroyOnLoad(_root);
            var canvas = _root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;
            _root.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            _root.GetComponent<CanvasScaler>().referenceResolution = new Vector2(1920, 1080);
            _root.GetComponent<CanvasScaler>().matchWidthOrHeight = 0.5f;
            _root.AddComponent<GraphicRaycaster>();
            _rootRect = _root.GetComponent<RectTransform>();

            var hudPanel = MakePanel("MissionHUD", _root.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -20), new Vector2(440, 112), new Color(0.025f, 0.035f, 0.055f, 0.9f));
            _missionHud = MakeText("MissionText", hudPanel.transform, new Vector2(1, 1), new Vector2(0, 1), new Vector2(16, -12), new Vector2(412, 92), 23, new Color(0.9f, 0.96f, 1f), TextAlignmentOptions.TopLeft);

            var tabletButton = MakePanel("TabletButton", _root.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-18, -18), new Vector2(190, 64), new Color(0.12f, 0.18f, 0.24f, 0.97f));
            MakeText("TabletButtonLabel", tabletButton.transform, new Vector2(1, 1), new Vector2(0, 1), new Vector2(8, -8), new Vector2(174, 48), 24, Color.white, TextAlignmentOptions.Center).text = "▣  TABLET";

            _tabletPanel = MakePanel("TabletPanel", _root.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(980, 900), new Color(0.012f, 0.02f, 0.035f, 0.98f));
            _tabletText = MakeText("TabletContent", _tabletPanel.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -26), new Vector2(900, 760), 22, new Color(0.82f, 0.92f, 1f), TextAlignmentOptions.TopLeft);

            var inspectPanel = MakePanel("InspectButton", _tabletPanel.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 18), new Vector2(340, 64), new Color(0.48f, 0.12f, 0.12f, 0.98f));
            _inspectText = MakeText("InspectButtonText", inspectPanel.transform, new Vector2(1, 1), new Vector2(0, 1), new Vector2(10, -6), new Vector2(320, 52), 34, Color.white, TextAlignmentOptions.Center);
            _tabletPanel.SetActive(false);

            _arrowPanel = MakePanel("NavigationArrow", _root.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(86, 86), new Color(0.02f, 0.04f, 0.06f, 0.62f));
            _arrowText = MakeText("ArrowGlyph", _arrowPanel.transform, new Vector2(1, 1), new Vector2(0, 0), Vector2.zero, new Vector2(86, 86), 66, new Color(1f, 0.28f, 0.18f), TextAlignmentOptions.Center);
            _arrowText.text = "▲";
        }
        catch (Exception ex)
        {
            _root = null;
            TheUnknownPlugin.LogExternal("Tablet UI could not be created: " + ex.GetType().Name + ": " + ex.Message);
        }
    }

    private static GameObject MakePanel(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 offset, Vector2 size, Color color)
    {
        var go = new GameObject(name, Il2CppType.Of<RectTransform>(), Il2CppType.Of<CanvasRenderer>(), Il2CppType.Of<Image>());
        go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = offset;
        rect.sizeDelta = size;
        go.GetComponent<Image>().color = color;
        return go;
    }

    private static TextMeshProUGUI MakeText(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 offset, Vector2 size, float fontSize, Color color, TextAlignmentOptions alignment)
    {
        var go = new GameObject(name, Il2CppType.Of<RectTransform>(), Il2CppType.Of<CanvasRenderer>());
        go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = offset;
        rect.sizeDelta = size;
        var text = go.AddComponent<TextMeshProUGUI>();
        text.fontSize = fontSize;
        text.color = color;
        text.alignment = alignment;
        text.enableWordWrapping = true;
        text.raycastTarget = false;
        return text;
    }

    private static void HandleInput()
    {
        Vector2 point;
        if (Input.GetMouseButtonDown(0))
            point = Input.mousePosition;
        else if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
            point = Input.GetTouch(0).position;
        else
            return;

        bool onTabletButton = point.x >= Screen.width - 270f && point.y >= Screen.height - 130f;
        if (onTabletButton)
        {
            _open = !_open;
            if (_tabletPanel != null) _tabletPanel.SetActive(_open);
            return;
        }

        if (!_open) return;

        // The action button is at the bottom-center of the tablet.
        bool onInspectButton = _inspectText != null &&
            RectTransformUtility.RectangleContainsScreenPoint(_inspectText.rectTransform, point, null);

        if (!onInspectButton) return;
        if (ProtocolCampaign.IsPlayerNearTarget())
        {
            if (!ProtocolCampaign.TryInspect())
                ProtocolCampaign.ShowAlert("INSPEÇÃO NÃO ACEITA", 2f);
        }
        else
        {
            ProtocolCampaign.ShowAlert("VÁ ATÉ O LOCAL INDICADO", 2.5f);
        }
        _nextRefresh = 0f;
    }

    private static void RefreshMissionAndNavigation()
    {
        int index = ProtocolCampaign.CurrentIndex;
        string destination = ProtocolCampaign.TargetName;
        string progress = ProtocolCampaign.Progress;
        bool near = ProtocolCampaign.IsPlayerNearTarget();
        string title = ProtocolCampaign.CurrentTitle;
        string instruction = ProtocolCampaign.CurrentInstruction;

        string hud = "UNKNOWN DEVICE  /  PROTOCOL UNKNOWN\n" +
                     "MISSION: " + title + "\n" +
                     instruction + "\n" +
                     "DESTINO: " + destination + "   " + progress +
                     (ProtocolCampaign.Alert.Length > 0 ? "\nALERT: " + ProtocolCampaign.Alert : "");
        if (_missionHud != null) _missionHud.text = hud;

        if (_tabletText != null)
        {
            _tabletText.text =
                "UNKNOWN DEVICE  /  PROTOCOL UNKNOWN\n" +
                "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━\n" +
                "CURRENT MISSION\n" + title + "\n\n" +
                instruction + "\n\n" +
                "DESTINATION: " + destination + "\n" +
                "PROGRESSO: " + progress + "\n" +
                (near ? "STATUS: TARGET IN RANGE — INSPECT AVAILABLE\n\n" : "STATUS: FOLLOW THE DIRECTION ARROW\n\n") +
                "CAMPAIGN\n" + BuildCampaignList(index) + "\n\n" +
                "STORY LOG\n" + ProtocolCampaign.StoryText + "\n\n" +
                "SHIP RECORDS\n" + ProtocolCampaign.RecordsText + "\n\n" +
                (ProtocolCampaign.Alert.Length > 0 ? "ALERT: " + ProtocolCampaign.Alert : "SISTEMA: ONLINE");
        }

        if (_inspectText != null)
            _inspectText.text = index >= 7 ? "CONTINUE EM MOVIMENTO" : (index == 6 ? "REVELAÇÃO EM ANDAMENTO" : (near ? "CONFIRMAR INSPEÇÃO" : "CHEGUE AO DESTINO"));

        bool hasTarget = ProtocolCampaign.HasTarget && index < 6;
        UpdateArrow(hasTarget, ProtocolCampaign.TargetPosition);
    }

    private static string BuildCampaignList(int current)
    {
        string[] names =
        {
            "ROUTINE INSPECTION",
            "RESTORE THE POWER",
            "CHECK THE EXTRA SIGNAL",
            "REVIEW THE CAMERA FEED",
            "RECOVER THE CORRUPTED RECORD",
            "TRACE THE SIGNAL",
            "THE FACE BENEATH THE DISGUISE",
            "THE PURSUIT"
        };
        string result = "";
        for (int i = 0; i < names.Length; i++)
        {
            string mark = i < current ? "[COMPLETE] " : (i == current ? "[ACTIVE] " : "[LOCKED] ");
            result += mark + names[i] + "\n";
        }
        return result.TrimEnd();
    }

    private static void UpdateArrow(bool visible, Vector3 worldTarget)
    {
        if (_arrowPanel == null || Camera.main == null)
        {
            if (_arrowPanel != null) _arrowPanel.SetActive(false);
            return;
        }
        if (!visible)
        {
            _arrowPanel.SetActive(false);
            return;
        }

        object player = AccessTools.Property(AccessTools.TypeByName("PlayerControl"), "LocalPlayer")?.GetValue(null);
        var playerComponent = player as Component;
        if (playerComponent == null) { _arrowPanel.SetActive(false); return; }
        Vector3 playerScreen = Camera.main.WorldToScreenPoint(playerComponent.transform.position);
        Vector3 screen = Camera.main.WorldToScreenPoint(worldTarget);
        bool behind = screen.z <= 0f;
        if (behind) { screen.x = Screen.width - screen.x; screen.y = Screen.height - screen.y; }
        Vector2 direction = new Vector2(screen.x - playerScreen.x, screen.y - playerScreen.y);
        if (behind) direction = -direction;
        if (direction.sqrMagnitude < 0.01f) direction = Vector2.up;
        direction.Normalize();
        const float margin = 90f;
        bool targetOnScreen = !behind && screen.x > margin && screen.x < Screen.width - margin && screen.y > margin && screen.y < Screen.height - margin;
        Vector2 edge;
        if (targetOnScreen) { edge = new Vector2(screen.x, screen.y); _arrowText.text = "⌖"; }
        else {
            float tx = direction.x > 0f ? (Screen.width - margin - playerScreen.x) / direction.x : direction.x < 0f ? (margin - playerScreen.x) / direction.x : float.MaxValue;
            float ty = direction.y > 0f ? (Screen.height - margin - playerScreen.y) / direction.y : direction.y < 0f ? (margin - playerScreen.y) / direction.y : float.MaxValue;
            float distance = Mathf.Max(0f, Mathf.Min(Mathf.Abs(tx), Mathf.Abs(ty)));
            edge = new Vector2(playerScreen.x, playerScreen.y) + direction * distance;
            edge.x = Mathf.Clamp(edge.x, margin, Screen.width - margin);
            edge.y = Mathf.Clamp(edge.y, margin, Screen.height - margin);
            _arrowText.text = "▲";
        }

        Vector2 local;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_rootRect, edge, null, out local))
        {
            var rect = _arrowPanel.GetComponent<RectTransform>();
            rect.anchoredPosition = local;
            rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f);
            _arrowPanel.SetActive(true);
        }
    }

    public static void Reset()
    {
        _active = false;
        _open = false;
        _nextRefresh = 0f;
        ProtocolCampaign.Reset();
        TheImitatorEntity.Reset();
        if (_root != null) UnityEngine.Object.Destroy(_root);
        _root = null;
        _rootRect = null;
        _missionHud = null;
        _tabletText = null;
        _inspectText = null;
        _arrowText = null;
        _tabletPanel = null;
        _arrowPanel = null;
    }
}
