using System;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Il2CppInterop.Runtime;

// A host-local visual encounter. It creates a separate sprite object rather than
// cloning PlayerControl, so it cannot become a networked player or affect others.
internal static class TheImitatorEntity
{
    private enum Phase { Inactive, Disguise, Reveal, Chase, Jumpscare, Cooldown }
    private static Phase _phase = Phase.Inactive;
    private static GameObject _entity;
    private static SpriteRenderer _entityRenderer;
    private static GameObject _overlay;
    private static TMP_Text _overlayText;
    private static GameObject _cameraCopy;
    private static float _cameraCopyUntil;
    private static float _phaseUntil;
    private static float _chaseStarted;
    private static int _encounter;
    private static bool _enabled;

    internal static void BeginEncounter()
    {
        _enabled = true;
        if (_phase == Phase.Inactive || _phase == Phase.Cooldown)
            SpawnDisguise();
    }

    internal static void Tick(bool soloMatch)
    {
        if (!soloMatch || !ProtocolCampaign.Active)
        {
            Reset();
            return;
        }

        if (_cameraCopy != null && Time.unscaledTime >= _cameraCopyUntil)
        {
            UnityEngine.Object.Destroy(_cameraCopy);
            _cameraCopy = null;
        }

        if (!ProtocolCampaign.IsRevealOrPursuit || !_enabled) return;
        if (_phase == Phase.Inactive) SpawnDisguise();

        object player = GetStatic(AccessTools.TypeByName("PlayerControl"), "LocalPlayer");
        object transformObject = Get(player, "transform");
        object positionObject = Get(transformObject, "position");
        if (!TryVector(positionObject, out Vector3 playerPosition)) return;

        switch (_phase)
        {
            case Phase.Disguise:
                if (_entity != null)
                {
                    _entity.transform.position = new Vector3(_entity.transform.position.x, _entity.transform.position.y, playerPosition.z + 0.05f);
                    if (Time.unscaledTime >= _phaseUntil)
                    {
                        _phase = Phase.Reveal;
                        _phaseUntil = Time.unscaledTime + 2.8f;
                        ProtocolCampaign.ShowAlert("VISUAL MATCH: 100% — SUBJECT CHANGING", 3f);
                        TheUnknownPlugin.LogExternal("[THE IMITATOR] Disguise is breaking.");
                    }
                }
                break;

            case Phase.Reveal:
                ApplyTrueForm();
                if (Time.unscaledTime >= _phaseUntil)
                {
                    _phase = Phase.Chase;
                    _chaseStarted = Time.unscaledTime;
                    ProtocolCampaign.OnRevealComplete();
                    ProtocolCampaign.ShowAlert("RUN. THE IMITATOR IS MOVING.", 3f);
                    TheUnknownPlugin.LogExternal("[THE IMITATOR] Chase started.");
                }
                break;

            case Phase.Chase:
                if (_entity == null) { SpawnDisguise(); return; }
                Vector3 target = new Vector3(playerPosition.x, playerPosition.y, playerPosition.z + 0.05f);
                _entity.transform.position = Vector3.MoveTowards(
                    _entity.transform.position, target, 2.35f * Time.deltaTime);
                FacePlayer(playerPosition);
                if (Vector2.Distance(
                    new Vector2(_entity.transform.position.x, _entity.transform.position.y),
                    new Vector2(playerPosition.x, playerPosition.y)) <= 0.82f ||
                    Time.unscaledTime - _chaseStarted >= 24f)
                {
                    StartJumpscare();
                }
                break;

            case Phase.Jumpscare:
                if (Time.unscaledTime >= _phaseUntil)
                {
                    if (_overlay != null) _overlay.SetActive(false);
                    DestroyEntity();
                    _phase = Phase.Cooldown;
                    _phaseUntil = Time.unscaledTime + 9f;
                    ProtocolCampaign.OnJumpscare();
                    TheUnknownPlugin.LogExternal("[THE IMITATOR] Local jumpscare completed; encounter cooldown.");
                }
                break;

            case Phase.Cooldown:
                if (Time.unscaledTime >= _phaseUntil)
                {
                    _encounter++;
                    SpawnDisguise();
                    ProtocolCampaign.ShowAlert("SESSION STILL ACTIVE. SOMETHING IS NEARBY.", 3f);
                }
                break;
        }
    }

    internal static void ShowCameraAnomaly(Vector3 position)
    {
        try
        {
            if (_cameraCopy != null) UnityEngine.Object.Destroy(_cameraCopy);
            object player = GetStatic(AccessTools.TypeByName("PlayerControl"), "LocalPlayer");
            SpriteRenderer source = FindPlayerSprite(player);
            if (source == null || source.sprite == null) return;

            _cameraCopy = new GameObject("TheUnknown_CameraDuplicate");
            _cameraCopy.transform.position = position + new Vector3(1.2f, 0.4f, 0.08f);
            _cameraCopy.transform.localScale = source.transform.lossyScale;
            var renderer = _cameraCopy.AddComponent<SpriteRenderer>();
            renderer.sprite = source.sprite;
            renderer.sharedMaterial = source.sharedMaterial;
            renderer.color = source.color;
            renderer.flipX = !source.flipX;
            renderer.sortingLayerID = source.sortingLayerID;
            renderer.sortingOrder = source.sortingOrder + 2;
            _cameraCopyUntil = Time.unscaledTime + 2.7f;
            TheUnknownPlugin.LogExternal("[THE IMITATOR] A local host-sprite duplicate appeared during the camera anomaly.");
        }
        catch (Exception ex)
        {
            TheUnknownPlugin.LogExternal("[THE IMITATOR] Camera anomaly visual unavailable: " + ex.GetType().Name);
        }
    }

    private static void SpawnDisguise()
    {
        DestroyEntity();
        object player = GetStatic(AccessTools.TypeByName("PlayerControl"), "LocalPlayer");
        object transformObject = Get(player, "transform");
        object positionObject = Get(transformObject, "position");
        if (!TryVector(positionObject, out Vector3 playerPosition)) return;

        SpriteRenderer source = FindPlayerSprite(player);
        if (source == null || source.sprite == null)
        {
            TheUnknownPlugin.LogExternal("[THE IMITATOR] No player sprite renderer found; visual duplicate skipped.");
            _phase = Phase.Cooldown;
            _phaseUntil = Time.unscaledTime + 5f;
            return;
        }

        _entity = new GameObject("TheUnknown_LocalImitator");
        _entity.transform.position = playerPosition + new Vector3(-4.2f, 2.8f, 0.05f);
        _entity.transform.localScale = source.transform.lossyScale;
        _entityRenderer = _entity.AddComponent<SpriteRenderer>();
        _entityRenderer.sprite = source.sprite;
        _entityRenderer.sharedMaterial = source.sharedMaterial;
        _entityRenderer.color = source.color;
        _entityRenderer.flipX = source.flipX;
        _entityRenderer.sortingLayerID = source.sortingLayerID;
        _entityRenderer.sortingOrder = source.sortingOrder + 1;
        _phase = Phase.Disguise;
        _phaseUntil = Time.unscaledTime + 5.5f;
        TheUnknownPlugin.LogExternal("[THE IMITATOR] Host-sprite silhouette appeared locally (cosmetics are not cloned).");
    }

    private static SpriteRenderer FindPlayerSprite(object player)
    {
        try
        {
            var component = player as Component;
            if (component == null) return null;
            SpriteRenderer[] renderers = component.GetComponentsInChildren<SpriteRenderer>(true);
            SpriteRenderer best = null;
            foreach (var renderer in renderers)
            {
                if (renderer == null || renderer.sprite == null || !renderer.enabled) continue;
                if (best == null || renderer.sortingOrder > best.sortingOrder) best = renderer;
            }
            return best;
        }
        catch { return null; }
    }

    private static void ApplyTrueForm()
    {
        if (_entityRenderer == null) return;
        // Fortegreen-inspired corrupted tint. This remains a local sprite effect.
        _entityRenderer.color = new Color(0.16f, 0.62f, 0.31f, 1f);
        float pulse = 1f + Mathf.Sin(Time.unscaledTime * 31f) * 0.035f;
        _entity.transform.localScale = new Vector3(pulse, 1f / pulse, 1f);
        if (Time.unscaledTime % 0.22f < 0.08f)
            _entityRenderer.color = new Color(0.55f, 0.12f, 0.2f, 1f);
    }

    private static void FacePlayer(Vector3 playerPosition)
    {
        if (_entityRenderer == null || _entity == null) return;
        _entityRenderer.flipX = playerPosition.x < _entity.transform.position.x;
    }

    private static void StartJumpscare()
    {
        _phase = Phase.Jumpscare;
        _phaseUntil = Time.unscaledTime + 1.15f;
        if (_entity != null) _entity.SetActive(false);
        ShowJumpscareOverlay();
        TheUnknownPlugin.LogExternal("[THE IMITATOR] Contact reached. Local scare only; host remains alive.");
    }

    private static void ShowJumpscareOverlay()
    {
        try
        {
            if (_overlay == null)
            {
                _overlay = new GameObject("TheUnknown_LocalScareCanvas", Il2CppType.Of<RectTransform>());
                UnityEngine.Object.DontDestroyOnLoad(_overlay);
                var canvas = _overlay.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 32760;
                _overlay.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                _overlay.GetComponent<CanvasScaler>().referenceResolution = new Vector2(1920, 1080);
                var background = new GameObject("ScareTint", Il2CppType.Of<RectTransform>(), Il2CppType.Of<CanvasRenderer>(), Il2CppType.Of<Image>());
                background.transform.SetParent(_overlay.transform, false);
                var rect = background.GetComponent<RectTransform>();
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
                background.GetComponent<Image>().color = new Color(0.28f, 0.015f, 0.035f, 0.94f);

                var label = new GameObject("ScareText", Il2CppType.Of<RectTransform>(), Il2CppType.Of<CanvasRenderer>());
                label.transform.SetParent(_overlay.transform, false);
                var labelRect = label.GetComponent<RectTransform>();
                labelRect.anchorMin = Vector2.zero;
                labelRect.anchorMax = Vector2.one;
                labelRect.offsetMin = new Vector2(40, 40);
                labelRect.offsetMax = new Vector2(-40, -40);
                _overlayText = label.AddComponent<TextMeshProUGUI>();
                _overlayText.alignment = TextAlignmentOptions.Center;
                _overlayText.fontSize = 74;
                _overlayText.color = Color.white;
                _overlayText.enableWordWrapping = true;
            }
            _overlayText.text = "???\n\nIT REMEMBERS YOUR SHAPE.";
            _overlay.SetActive(true);
        }
        catch (Exception ex)
        {
            TheUnknownPlugin.LogExternal("[THE IMITATOR] Scare overlay unavailable: " + ex.GetType().Name);
        }
    }

    private static void DestroyEntity()
    {
        if (_entity != null) UnityEngine.Object.Destroy(_entity);
        _entity = null;
        _entityRenderer = null;
    }

    private static object GetStatic(Type type, string name)
    {
        if (type == null) return null;
        try { return AccessTools.Property(type, name)?.GetValue(null) ?? AccessTools.Field(type, name)?.GetValue(null); }
        catch { return null; }
    }

    private static object Get(object target, string name)
    {
        if (target == null) return null;
        try { return AccessTools.Property(target.GetType(), name)?.GetValue(target) ?? AccessTools.Field(target.GetType(), name)?.GetValue(target); }
        catch { return null; }
    }

    private static bool TryVector(object value, out Vector3 vector)
    {
        vector = Vector3.zero;
        if (value == null) return false;
        try
        {
            if (value is Vector3 v3) { vector = v3; return true; }
            if (value is Vector2 v2) { vector = new Vector3(v2.x, v2.y, 0f); return true; }
            object x = Get(value, "x");
            object y = Get(value, "y");
            object z = Get(value, "z");
            if (x == null || y == null) return false;
            vector = new Vector3(Convert.ToSingle(x), Convert.ToSingle(y), z == null ? 0f : Convert.ToSingle(z));
            return true;
        }
        catch { return false; }
    }

    internal static void Reset()
    {
        _enabled = false;
        _phase = Phase.Inactive;
        _phaseUntil = 0f;
        _chaseStarted = 0f;
        _encounter = 0;
        DestroyEntity();
        if (_overlay != null) UnityEngine.Object.Destroy(_overlay);
        _overlay = null;
        _overlayText = null;
    }
}
