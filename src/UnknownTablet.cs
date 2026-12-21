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

            var hudPanel = MakePanel("MissionHUD", _root.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -20), new Vector2(560, 170), new Color(0.025f, 0.035f, 0.055f, 0.9f));
            _missionHud = MakeText("MissionText", hudPanel.transform, new Vector2(1, 1), new Vector2(0, 1), new Vector2(16, -12), new Vector2(528, 146), 34, new Color(0.9f, 0.96f, 1f), TextAlignmentOptions.TopLeft);

            var tabletButton = MakePanel("TabletButton", _root.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-20, -20), new Vector2(220, 76), new Color(0.12f, 0.18f, 0.24f, 0.97f));
            MakeText("TabletButtonLabel", tabletButton.transform, new Vector2(1, 1), new Vector2(0, 1), new Vector2(8, -8), new Vector2(204, 60), 32, Color.white, TextAlignmentOptions.Center).text = "UNKNOWN DEVICE";

            _tabletPanel = MakePanel("TabletPanel", _root.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880, 900), new Color(0.012f, 0.02f, 0.035f, 0.98f));
            _tabletText = MakeText("TabletContent", _tabletPanel.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -26), new Vector2(820, 760), 24, new Color(0.82f, 0.92f, 1f), TextAlignmentOptions.TopLeft);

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
                ProtocolCampaign.ShowAlert("INSPECTION NOT ACCEPTED", 2f);
        }
        else
        {
            ProtocolCampaign.ShowAlert("MOVE CLOSER TO THE MARKED LOCATION", 2.5f);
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
                     "DESTINATION: " + destination + "   " + progress +
                     (ProtocolCampaign.Alert.Length > 0 ? "\\nALERT: " + ProtocolCampaign.Alert : "");
        if (_missionHud != null) _missionHud.text = hud;

        if (_tabletText != null)
        {
            _tabletText.text =
                "UNKNOWN DEVICE  /  PROTOCOL UNKNOWN\n" +
                "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━\n" +
                "CURRENT MISSION\n" + title + "\n\n" +
                instruction + "\n\n" +
                "DESTINATION: " + destination + "\n" +
                "PROGRESS: " + progress + "\n" +
                (near ? "STATUS: TARGET IN RANGE — INSPECT AVAILABLE\n\n" : "STATUS: FOLLOW THE DIRECTION ARROW\n\n") +
                "CAMPAIGN\n" + BuildCampaignList(index) + "\n\n" +
                "STORY LOG\n" + ProtocolCampaign.StoryText + "\n\n" +
                "SHIP RECORDS\n" + ProtocolCampaign.RecordsText + "\n\n" +
                (ProtocolCampaign.Alert.Length > 0 ? "ALERT: " + ProtocolCampaign.Alert : "SYSTEM: ONLINE");
        }

        if (_inspectText != null)
            _inspectText.text = index >= 7 ? "KEEP MOVING" : (index == 6 ? "REVEAL IN PROGRESS" : (near ? "INSPECT TARGET" : "MOVE CLOSER"));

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

        Vector3 screen = Camera.main.WorldToScreenPoint(worldTarget);
        if (screen.z < 0f)
        {
            screen.x = Screen.width - screen.x;
            screen.y = Screen.height - screen.y;
        }
        Vector2 center = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        Vector2 direction = new Vector2(screen.x, screen.y) - center;
        if (direction.sqrMagnitude < 0.01f) direction = Vector2.up;
        direction.Normalize();
        Vector2 edge = center + direction * Mathf.Min(Screen.width, Screen.height) * 0.34f;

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
