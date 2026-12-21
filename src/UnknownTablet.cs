using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using TMPro;
using UnityEngine;
using Il2CppInterop.Runtime;
using UnityEngine.UI;

// Host-local mission tablet and directional guidance for Protocol UNKNOWN.
// Map data is read reflectively so unsupported map layouts fail closed instead
// of pointing the player toward an invented location.
internal static class UnknownTablet
{
    private sealed class Mission
    {
        public string Title;
        public string Instruction;
        public string[] RoomAliases;
        public int RequiredVisits;
        public int Visits;
    }

    private static readonly List<Mission> Missions = new List<Mission>
    {
        new Mission { Title = "ROUTINE INSPECTION", Instruction = "Visit the marked inspection area.", RoomAliases = new[] { "Cafeteria", "Storage", "Admin" }, RequiredVisits = 3 },
        new Mission { Title = "RESTORE THE POWER", Instruction = "Investigate the power fluctuation.", RoomAliases = new[] { "Electrical" }, RequiredVisits = 1 },
        new Mission { Title = "CHECK THE EXTRA SIGNAL", Instruction = "Verify the additional movement reading.", RoomAliases = new[] { "Admin" }, RequiredVisits = 1 },
        new Mission { Title = "REVIEW THE CAMERA FEED", Instruction = "Find the source of the camera anomaly.", RoomAliases = new[] { "Security" }, RequiredVisits = 1 },
        new Mission { Title = "RECOVER THE CORRUPTED RECORD", Instruction = "Inspect the damaged communication log.", RoomAliases = new[] { "Communications" }, RequiredVisits = 1 },
        new Mission { Title = "TRACE THE SIGNAL", Instruction = "Reach the last known signal location.", RoomAliases = new[] { "Reactor", "Laboratory", "Specimens" }, RequiredVisits = 1 },
        new Mission { Title = "IDENTIFY THE UNKNOWN CREWMATE", Instruction = "The signal is no longer hiding.", RoomAliases = Array.Empty<string>(), RequiredVisits = 1 },
        new Mission { Title = "ESCAPE THE IMITATOR", Instruction = "Keep moving and avoid the entity.", RoomAliases = Array.Empty<string>(), RequiredVisits = 1 }
    };

    private static GameObject _root;
    private static RectTransform _rootRect;
    private static TMP_Text _missionHud;
    private static TMP_Text _tabletText;
    private static TMP_Text _arrowText;
    private static GameObject _tabletPanel;
    private static bool _open;
    private static bool _active;
    private static int _missionIndex;
    private static int _inspectionIndex;
    private static float _nextRefresh;
    private static string _lastRoom = "";
    private static string _lastStatus = "";

    public static void Tick(bool soloMatch)
    {
        if (!soloMatch)
        {
            if (_active) Reset();
            return;
        }

        _active = true;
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
            _root = new GameObject("TheUnknown_TabletCanvas");
            UnityEngine.Object.DontDestroyOnLoad(_root);

            var canvas = _root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;
            _root.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            _root.GetComponent<CanvasScaler>().referenceResolution = new Vector2(1920, 1080);
            _root.GetComponent<CanvasScaler>().matchWidthOrHeight = 0.5f;
            _root.AddComponent<GraphicRaycaster>();
            _rootRect = _root.GetComponent<RectTransform>();

            var hudPanel = MakePanel("MissionHUD", _root.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -24), new Vector2(520, 150), new Color(0.025f, 0.035f, 0.055f, 0.88f));
            _missionHud = MakeText("MissionText", hudPanel.transform, new Vector2(1, 1), new Vector2(0, 1), new Vector2(18, -14), new Vector2(484, 122), 20, new Color(0.9f, 0.96f, 1f), TextAlignmentOptions.TopLeft);

            var tabletButton = MakePanel("TabletButton", _root.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -24), new Vector2(210, 74), new Color(0.12f, 0.18f, 0.24f, 0.96f));
            MakeText("TabletButtonLabel", tabletButton.transform, new Vector2(1, 1), new Vector2(0, 1), new Vector2(8, -8), new Vector2(194, 58), 24, Color.white, TextAlignmentOptions.Center).text = "UNKNOWN DEVICE";

            _tabletPanel = MakePanel("TabletPanel", _root.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760, 500), new Color(0.012f, 0.02f, 0.035f, 0.97f));
            _tabletText = MakeText("TabletContent", _tabletPanel.transform, new Vector2(1, 1), new Vector2(0, 1), new Vector2(28, -28), new Vector2(704, 444), 19, new Color(0.82f, 0.92f, 1f), TextAlignmentOptions.TopLeft);
            _tabletText.text = "UNKNOWN DEVICE\n\nSCANNING SHIP SYSTEMS...";
            _tabletPanel.SetActive(false);

            var arrowPanel = MakePanel("NavigationArrow", _root.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(92, 92), new Color(0.02f, 0.04f, 0.06f, 0.55f));
            _arrowText = MakeText("ArrowGlyph", arrowPanel.transform, new Vector2(1, 1), new Vector2(0, 0), Vector2.zero, new Vector2(92, 92), 68, new Color(1f, 0.28f, 0.18f), TextAlignmentOptions.Center);
            _arrowText.text = "▲";
            arrowPanel.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -190);
            _arrowText.rectTransform.localRotation = Quaternion.identity;

            _lastStatus = "Tablet initialized";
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
        bool pressed = false;
        if (Input.GetMouseButtonDown(0))
        {
            point = Input.mousePosition;
            pressed = true;
        }
        else if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
        {
            point = Input.GetTouch(0).position;
            pressed = true;
        }
        else return;

        // Touch target for the UNKNOWN DEVICE button, positioned at the top-right.
        bool onTabletButton = point.x >= Screen.width - 260f &&
                              point.y >= Screen.height - 120f;
        if (onTabletButton) ToggleTablet();
    }

    private static void ToggleTablet()
    {
        _open = !_open;
        if (_tabletPanel != null) _tabletPanel.SetActive(_open);
    }

    private static void RefreshMissionAndNavigation()
    {
        if (_missionIndex >= Missions.Count) _missionIndex = Missions.Count - 1;
        Mission mission = Missions[_missionIndex];
        string destination;
        Vector3 target;
        bool hasTarget = TryFindDestination(mission, out destination, out target);

        string progress = mission.Title == "ROUTINE INSPECTION"
            ? (_inspectionIndex + 1).ToString() + "/3"
            : mission.Visits.ToString() + "/" + mission.RequiredVisits;

        string destinationText = hasTarget ? destination : "NOT AVAILABLE ON THIS MAP";
        string hud = "UNKNOWN DEVICE  /  PROTOCOL UNKNOWN\n" +
                     "MISSION: " + mission.Title + "\n" +
                     mission.Instruction + "\n" +
                     "DESTINATION: " + destinationText + "     " + progress;
        if (_missionHud != null) _missionHud.text = hud;

        if (_tabletText != null)
        {
            _tabletText.text =
                "UNKNOWN DEVICE\n" +
                "━━━━━━━━━━━━━━━━━━━━━━━━━━━━\n" +
                "ACTIVE MISSION\n" + mission.Title + "\n\n" +
                mission.Instruction + "\n\n" +
                "DESTINATION: " + destinationText + "\n" +
                "PROGRESS: " + progress + "\n\n" +
                "CAMPAIGN\n" + BuildCampaignList() + "\n" +
                "SHIP RECORDS\n" + BuildRecords();
        }

        UpdateArrow(hasTarget, target);
        if (hasTarget) TryCompleteByRoom(destination, target);
    }

    private static string BuildCampaignList()
    {
        string result = "";
        for (int i = 0; i < Missions.Count; i++)
        {
            string mark = i < _missionIndex ? "[✓] " : (i == _missionIndex ? "[>] " : "[LOCKED] ");
            result += mark + Missions[i].Title + "\n";
        }
        return result.TrimEnd();
    }

    private static string BuildRecords()
    {
        if (_missionIndex < 1) return "[NO RECORDS]";
        string result = "POWER EVENT: SOURCE UNKNOWN\n";
        if (_missionIndex >= 2) result += "PLAYER COUNT: 1 / MOVEMENT SIGNATURES: 2\n";
        if (_missionIndex >= 3) result += "VISUAL MATCH: 100%\n";
        if (_missionIndex >= 4) result += "UNREGISTERED ACTIVITY\nPATTERN MATCH: IN PROGRESS\nSUBJECT COPIED\n";
        if (_missionIndex >= 6) result += "ENTITY DESIGNATION: THE IMITATOR\n";
        return result.TrimEnd();
    }

    private static bool TryFindDestination(Mission mission, out string roomName, out Vector3 position)
    {
        roomName = "";
        position = Vector3.zero;
        if (mission.RoomAliases == null || mission.RoomAliases.Length == 0) return false;

        object ship = GetStaticMember(AccessTools.TypeByName("ShipStatus"), "Instance");
        object rooms = GetMember(ship, "AllRooms");
        if (rooms == null) return false;

        int preferredAlias = mission.Title == "ROUTINE INSPECTION" ? _inspectionIndex : 0;
        if (preferredAlias >= mission.RoomAliases.Length) return false;
        string wanted = mission.RoomAliases[preferredAlias];
        foreach (object room in Enumerate(rooms))
        {
            if (room == null) continue;
            object id = GetMember(room, "RoomId");
            string name = id == null ? room.GetType().Name : id.ToString();
            if (name.IndexOf(wanted, StringComparison.OrdinalIgnoreCase) < 0) continue;
            object area = GetMember(room, "roomArea") ?? GetMember(room, "RoomArea");
            object bounds = GetMember(area, "bounds") ?? GetMember(area, "Bounds");
            object center = GetMember(bounds, "center") ?? GetMember(bounds, "Center");
            if (TryVector3(center, out position))
            {
                roomName = name;
                return true;
            }
        }
        return false;
    }

    private static void UpdateArrow(bool visible, Vector3 worldTarget)
    {
        if (_arrowText == null) return;
        var arrowRoot = _arrowText.transform.parent as RectTransform;
        if (!visible || Camera.main == null)
        {
            if (arrowRoot != null) arrowRoot.gameObject.SetActive(false);
            return;
        }

        Vector3 screen = Camera.main.WorldToScreenPoint(worldTarget);
        if (screen.z < 0f) screen *= -1f;
        Vector2 center = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        Vector2 direction = new Vector2(screen.x, screen.y) - center;
        if (direction.sqrMagnitude < 0.01f) direction = Vector2.up;
        direction.Normalize();

        Vector2 edge = center + direction * Mathf.Min(Screen.width, Screen.height) * 0.34f;
        Vector2 local;
        if (_rootRect != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(_rootRect, edge, null, out local))
        {
            if (arrowRoot != null)
            {
                arrowRoot.gameObject.SetActive(true);
                arrowRoot.anchoredPosition = local;
                float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
                arrowRoot.localRotation = Quaternion.Euler(0, 0, angle);
            }
        }
    }

    private static void TryCompleteByRoom(string destination, Vector3 target)
    {
        object localPlayer = GetStaticMember(AccessTools.TypeByName("PlayerControl"), "LocalPlayer");
        object transform = GetMember(localPlayer, "transform");
        object playerPosition = GetMember(transform, "position");
        if (!TryVector3(playerPosition, out Vector3 current)) return;

        float distance = Vector2.Distance(new Vector2(current.x, current.y), new Vector2(target.x, target.y));
        if (distance > 2.4f || destination == _lastRoom) return;
        _lastRoom = destination;

        Mission mission = Missions[_missionIndex];
        mission.Visits++;
        if (mission.Title == "ROUTINE INSPECTION")
        {
            _inspectionIndex++;
            if (_inspectionIndex < 3)
            {
                mission.Visits = _inspectionIndex;
                _lastRoom = "";
                return;
            }
        }

        if (mission.Visits >= mission.RequiredVisits)
        {
            TheUnknownPlugin.LogExternal("[PROTOCOL UNKNOWN] Completed: " + mission.Title);
            _missionIndex = Math.Min(_missionIndex + 1, Missions.Count - 1);
            _lastRoom = "";
            _nextRefresh = 0f;
        }
    }

    private static IEnumerable<object> Enumerate(object value)
    {
        if (value is IEnumerable enumerable)
        {
            foreach (object item in enumerable) yield return item;
            yield break;
        }

        object enumerator = Invoke(value, "GetEnumerator");
        if (enumerator == null) yield break;
        while (Convert.ToBoolean(Invoke(enumerator, "MoveNext")))
            yield return GetMember(enumerator, "Current");
    }

    private static object GetStaticMember(Type type, string name)
    {
        if (type == null) return null;
        try
        {
            var property = AccessTools.Property(type, name);
            if (property != null) return property.GetValue(null);
            return AccessTools.Field(type, name)?.GetValue(null);
        }
        catch { return null; }
    }

    private static object GetMember(object target, string name)
    {
        if (target == null) return null;
        try
        {
            var property = AccessTools.Property(target.GetType(), name);
            if (property != null) return property.GetValue(target);
            return AccessTools.Field(target.GetType(), name)?.GetValue(target);
        }
        catch { return null; }
    }

    private static object Invoke(object target, string name)
    {
        if (target == null) return null;
        try { return AccessTools.Method(target.GetType(), name)?.Invoke(target, null); }
        catch { return null; }
    }

    private static bool TryVector3(object value, out Vector3 vector)
    {
        vector = Vector3.zero;
        if (value == null) return false;
        try
        {
            if (value is Vector3 v3) { vector = v3; return true; }
            if (value is Vector2 v2) { vector = new Vector3(v2.x, v2.y, 0); return true; }
            object x = GetMember(value, "x");
            object y = GetMember(value, "y");
            object z = GetMember(value, "z");
            if (x == null || y == null) return false;
            vector = new Vector3(Convert.ToSingle(x), Convert.ToSingle(y), z == null ? 0f : Convert.ToSingle(z));
            return true;
        }
        catch { return false; }
    }

    public static void Reset()
    {
        _active = false;
        _open = false;
        _missionIndex = 0;
        _inspectionIndex = 0;
        _lastRoom = "";
        _nextRefresh = 0f;
        if (_root != null) UnityEngine.Object.Destroy(_root);
        _root = null;
        _rootRect = null;
        _missionHud = null;
        _tabletText = null;
        _arrowText = null;
        _tabletPanel = null;
    }
}
