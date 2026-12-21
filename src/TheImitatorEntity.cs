using System;
using System.Collections.Generic;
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
    private static Image _overlayBackground;
    private static TextMeshPro _entityName;
    private static readonly List<SpriteRenderer> _sourceSprites = new List<SpriteRenderer>();
    private static readonly List<SpriteRenderer> _copySprites = new List<SpriteRenderer>();
    private static AudioSource _audioSource;
    private static AudioClip _sting;
    private static GameObject _cameraCopy;
    private static GameObject _cameraUi;
    private static float _cameraCopyUntil;
    private static float _cameraUiUntil;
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
        if (_cameraUi != null && Time.unscaledTime >= _cameraUiUntil)
        {
            UnityEngine.Object.Destroy(_cameraUi);
            _cameraUi = null;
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
                    _entity.transform.position = playerPosition + new Vector3(-4.2f, 2.8f, 0.05f);
                    SyncDisguise(playerPosition);
                    if (Time.unscaledTime >= _phaseUntil)
                    {
                        _phase = Phase.Reveal;
                        _phaseUntil = Time.unscaledTime + 2.8f;
                        BuildTrueForm();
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
                MoveAlongClearStep(playerPosition);
                FacePlayer(playerPosition);
                if (Vector2.Distance(
                    new Vector2(_entity.transform.position.x, _entity.transform.position.y),
                    new Vector2(playerPosition.x, playerPosition.y)) <= 0.82f)
                {
                    StartJumpscare();
                }
                break;

            case Phase.Jumpscare:
                UpdateScareOverlay();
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
            Component playerComponent = player as Component;
            if (playerComponent == null) return;
            SpriteRenderer[] sprites = playerComponent.GetComponentsInChildren<SpriteRenderer>(true);
            _cameraCopy = new GameObject("TheUnknown_CameraDuplicate");
            _cameraCopy.transform.position = position + new Vector3(1.2f, 0.4f, 0.08f);
            int copied = 0;
            foreach (SpriteRenderer source in sprites)
            {
                if (source == null || source.sprite == null || !source.enabled) continue;
                GameObject part = new GameObject("CameraCopy_" + source.gameObject.name);
                part.transform.SetParent(_cameraCopy.transform, false);
                part.transform.localPosition = source.transform.position - playerComponent.transform.position;
                part.transform.localScale = source.transform.lossyScale;
                SpriteRenderer renderer = part.AddComponent<SpriteRenderer>();
                CopySpriteState(source, renderer);
                renderer.sortingOrder = source.sortingOrder + 2;
                renderer.flipX = !source.flipX;
                copied++;
            }
            if (copied == 0)
            {
                UnityEngine.Object.Destroy(_cameraCopy);
                _cameraCopy = null;
                return;
            }
            _cameraCopyUntil = Time.unscaledTime + 2.7f;
            ShowCameraFeedOverlay();
            TheUnknownPlugin.LogExternal("[THE IMITATOR] A local host-appearance duplicate appeared during the camera anomaly.");
        }
        catch (Exception ex)
        {
            TheUnknownPlugin.LogExternal("[THE IMITATOR] Camera anomaly visual unavailable: " + ex.GetType().Name);
        }
    }

    private static void ShowCameraFeedOverlay()
    {
        try
        {
            if (_cameraUi != null) UnityEngine.Object.Destroy(_cameraUi);
            _cameraUi = new GameObject("TheUnknown_CameraFeedUI", Il2CppType.Of<RectTransform>());
            UnityEngine.Object.DontDestroyOnLoad(_cameraUi);
            Canvas canvas = _cameraUi.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32600;
            CanvasScaler scaler = _cameraUi.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);

            GameObject panel = new GameObject("CameraFeedPanel", Il2CppType.Of<RectTransform>(), Il2CppType.Of<CanvasRenderer>(), Il2CppType.Of<Image>());
            panel.transform.SetParent(_cameraUi.transform, false);
            RectTransform panelRect = panel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(1f, 0f);
            panelRect.anchorMax = new Vector2(1f, 0f);
            panelRect.pivot = new Vector2(1f, 0f);
            panelRect.anchoredPosition = new Vector2(-28f, 28f);
            panelRect.sizeDelta = new Vector2(600f, 190f);
            panel.GetComponent<Image>().color = new Color(0.015f, 0.035f, 0.04f, 0.94f);

            GameObject label = new GameObject("CameraFeedText", Il2CppType.Of<RectTransform>(), Il2CppType.Of<CanvasRenderer>());
            label.transform.SetParent(panel.transform, false);
            RectTransform labelRect = label.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(20f, 14f);
            labelRect.offsetMax = new Vector2(-20f, -14f);
            TextMeshProUGUI text = label.AddComponent<TextMeshProUGUI>();
            text.text = "SECURITY FEED  /  CAM 03\nSIGNAL DETECTED\nSUBJECT MATCH: 100%\nSECOND CREWMATE DETECTED";
            text.fontSize = 29f;
            text.color = new Color(0.65f, 1f, 0.78f, 1f);
            text.alignment = TextAlignmentOptions.Center;
            text.enableWordWrapping = true;
            _cameraUiUntil = Time.unscaledTime + 2.7f;
        }
        catch (Exception ex)
        {
            TheUnknownPlugin.LogExternal("[THE IMITATOR] Camera feed overlay unavailable: " + ex.GetType().Name);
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
        _sourceSprites.Clear();
        _copySprites.Clear();
        Component playerComponent = player as Component;
        SpriteRenderer[] allSprites = playerComponent == null ? new SpriteRenderer[0] : playerComponent.GetComponentsInChildren<SpriteRenderer>(true);
        float largestBodyArea = -1f;
        foreach (SpriteRenderer sourcePart in allSprites)
        {
            if (sourcePart == null || sourcePart.sprite == null || !sourcePart.enabled) continue;
            GameObject part = new GameObject("Imitated_" + sourcePart.gameObject.name);
            part.transform.SetParent(_entity.transform, false);
            part.transform.localPosition = sourcePart.transform.position - playerPosition;
            part.transform.localScale = sourcePart.transform.lossyScale;
            var copy = part.AddComponent<SpriteRenderer>();
            CopySpriteState(sourcePart, copy);
            _sourceSprites.Add(sourcePart);
            _copySprites.Add(copy);
            float area = sourcePart.bounds.size.x * sourcePart.bounds.size.y;
            if (area > largestBodyArea)
            {
                largestBodyArea = area;
                _entityRenderer = copy;
            }
        }
        if (_copySprites.Count == 0)
        {
            UnityEngine.Object.Destroy(_entity);
            _entity = null;
            _phase = Phase.Cooldown;
            _phaseUntil = Time.unscaledTime + 5f;
            return;
        }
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

    private static void BuildTrueForm()
    {
        if (_entity == null) return;
        SpriteRenderer body = null;
        float largestArea = -1f;
        foreach (SpriteRenderer source in _sourceSprites)
        {
            if (source == null || source.sprite == null) continue;
            float area = source.bounds.size.x * source.bounds.size.y;
            if (area > largestArea) { largestArea = area; body = source; }
        }
        for (int i = _entity.transform.childCount - 1; i >= 0; i--)
            UnityEngine.Object.Destroy(_entity.transform.GetChild(i).gameObject);
        _copySprites.Clear();
        _entityRenderer = null;
        if (body != null)
        {
            GameObject bodyObject = new GameObject("TheImitator_TrueBody");
            bodyObject.transform.SetParent(_entity.transform, false);
            _entityRenderer = bodyObject.AddComponent<SpriteRenderer>();
            CopySpriteState(body, _entityRenderer);
            _entityRenderer.color = new Color(0.16f, 0.62f, 0.31f, 1f);
            _entityRenderer.sortingOrder = body.sortingOrder + 4;
        }
        GameObject nameObject = new GameObject("TheImitator_Name");
        nameObject.transform.SetParent(_entity.transform, false);
        nameObject.transform.localPosition = new Vector3(0f, 0.85f, -0.02f);
        _entityName = nameObject.AddComponent<TextMeshPro>();
        _entityName.text = "???";
        _entityName.fontSize = 2.2f;
        _entityName.alignment = TextAlignmentOptions.Center;
        _entityName.color = new Color(0.82f, 1f, 0.86f, 1f);
        _entityName.outlineWidth = 0.18f;
        _entityName.outlineColor = new Color(0.04f, 0.12f, 0.05f, 1f);
        _entityName.transform.localScale = Vector3.one * 0.45f;
    }

    private static void ApplyTrueForm()
    {
        if (_entityRenderer == null || _entity == null) return;
        float pulse = 1f + Mathf.Sin(Time.unscaledTime * 24f) * 0.045f;
        _entityRenderer.transform.localScale = new Vector3(pulse, 1f / pulse, 1f);
        float flicker = Mathf.Sin(Time.unscaledTime * 17f) > 0.93f ? 0.55f : 1f;
        _entityRenderer.color = new Color(0.16f, 0.62f, 0.31f, flicker);
        if (_entityName != null)
            _entityName.transform.localPosition = new Vector3(0f, 0.85f + Mathf.Sin(Time.unscaledTime * 5f) * 0.035f, -0.02f);
    }

    private static void CopySpriteState(SpriteRenderer source, SpriteRenderer copy)
    {
        copy.sprite = source.sprite;
        copy.sharedMaterial = source.sharedMaterial;
        copy.color = source.color;
        copy.flipX = source.flipX;
        copy.flipY = source.flipY;
        copy.sortingLayerID = source.sortingLayerID;
        copy.sortingOrder = source.sortingOrder;
        copy.maskInteraction = source.maskInteraction;
        copy.drawMode = source.drawMode;
        copy.size = source.size;
    }

    private static void SyncDisguise(Vector3 playerPosition)
    {
        int count = Mathf.Min(_sourceSprites.Count, _copySprites.Count);
        for (int i = 0; i < count; i++)
        {
            SpriteRenderer source = _sourceSprites[i];
            SpriteRenderer copy = _copySprites[i];
            if (source == null || copy == null) continue;
            copy.transform.localPosition = source.transform.position - playerPosition;
            copy.transform.localScale = source.transform.lossyScale;
            CopySpriteState(source, copy);
        }
    }

    private static void MoveAlongClearStep(Vector3 playerPosition)
    {
        if (_entity == null) return;
        Vector2 current = _entity.transform.position;
        Vector2 target = playerPosition;
        float step = Mathf.Clamp(TheUnknownPlugin.ChaseSpeed, 0.8f, 4.5f) * Time.deltaTime;
        Vector2 direct = Vector2.MoveTowards(current, target, step);
        if (IsClearStep(current, direct))
        {
            _entity.transform.position = new Vector3(direct.x, direct.y, playerPosition.z + 0.05f);
            return;
        }
        Vector2 best = current;
        float bestDistance = Vector2.Distance(current, target);
        for (int i = 0; i < 16; i++)
        {
            float angle = i * 22.5f * Mathf.Deg2Rad;
            Vector2 candidate = current + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * step;
            if (!IsClearStep(current, candidate)) continue;
            float distance = Vector2.Distance(candidate, target);
            if (distance < bestDistance) { bestDistance = distance; best = candidate; }
        }
        if (best != current)
            _entity.transform.position = new Vector3(best.x, best.y, playerPosition.z + 0.05f);
    }

    private static bool IsClearStep(Vector2 from, Vector2 to)
    {
        try
        {
            foreach (RaycastHit2D hit in Physics2D.LinecastAll(from, to))
            {
                Collider2D collider = hit.collider;
                if (collider == null || collider.isTrigger) continue;
                Transform hitTransform = collider.transform;
                if (_entity != null && (hitTransform == _entity.transform || hitTransform.IsChildOf(_entity.transform))) continue;
                object player = GetStatic(AccessTools.TypeByName("PlayerControl"), "LocalPlayer");
                Component playerComponent = player as Component;
                if (playerComponent != null && (hitTransform == playerComponent.transform || hitTransform.IsChildOf(playerComponent.transform))) continue;
                return false;
            }
        }
        catch { return true; }
        return true;
    }

    private static void FacePlayer(Vector3 playerPosition)
    {
        if (_entityRenderer == null || _entity == null) return;
        _entityRenderer.flipX = playerPosition.x < _entity.transform.position.x;
    }

    private static void StartJumpscare()
    {
        _phase = Phase.Jumpscare;
        _phaseUntil = Time.unscaledTime + Mathf.Clamp(TheUnknownPlugin.ScareDuration, 0.6f, 3f);
        if (_entity != null) _entity.SetActive(false);
        if (TheUnknownPlugin.EnableJumpscare) ShowJumpscareOverlay();
        PlaySting();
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
                _overlayBackground = background.GetComponent<Image>();
                _overlayBackground.color = new Color(0.28f, 0.015f, 0.035f, TheUnknownPlugin.VisualIntensity);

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

    private static void UpdateScareOverlay()
    {
        if (_overlayBackground == null) return;
        float pulse = 0.78f + Mathf.Abs(Mathf.Sin(Time.unscaledTime * 16f)) * 0.22f;
        _overlayBackground.color = new Color(0.28f, 0.015f, 0.035f, Mathf.Clamp(TheUnknownPlugin.VisualIntensity, 0.08f, 0.65f) * pulse);
    }

    private static void PlaySting()
    {
        if (!TheUnknownPlugin.EnableAudio) return;
        try
        {
            if (_audioSource == null)
            {
                GameObject audioObject = new GameObject("TheUnknown_LocalAudio");
                UnityEngine.Object.DontDestroyOnLoad(audioObject);
                _audioSource = audioObject.AddComponent<AudioSource>();
                _audioSource.playOnAwake = false;
                _audioSource.spatialBlend = 0f;
                _audioSource.volume = 0.28f;
            }
            if (_sting == null)
            {
                const int sampleRate = 22050;
                const int sampleCount = 11025;
                float[] samples = new float[sampleCount];
                for (int i = 0; i < sampleCount; i++)
                {
                    float t = (float)i / sampleRate;
                    float envelope = Mathf.Clamp01(1f - t / 0.5f);
                    float frequency = 92f - 48f * (t / 0.5f);
                    samples[i] = Mathf.Sin(2f * Mathf.PI * frequency * t) * envelope * 0.16f;
                }
                _sting = AudioClip.Create("TheUnknown_OriginalSting", sampleCount, 1, sampleRate, false);
                _sting.SetData(samples, 0);
            }
            _audioSource.PlayOneShot(_sting);
        }
        catch (Exception ex) { TheUnknownPlugin.LogExternal("[THE IMITATOR] Audio cue unavailable: " + ex.GetType().Name); }
    }

    private static void DestroyEntity()
    {
        if (_entity != null) UnityEngine.Object.Destroy(_entity);
        _entity = null;
        _entityRenderer = null;
        _entityName = null;
        _sourceSprites.Clear();
        _copySprites.Clear();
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
        if (_cameraCopy != null) UnityEngine.Object.Destroy(_cameraCopy);
        _cameraCopy = null;
        _cameraCopyUntil = 0f;
        if (_cameraUi != null) UnityEngine.Object.Destroy(_cameraUi);
        _cameraUi = null;
        _cameraUiUntil = 0f;
        if (_overlay != null) UnityEngine.Object.Destroy(_overlay);
        _overlay = null;
        _overlayBackground = null;
        _overlayText = null;
        if (_audioSource != null) UnityEngine.Object.Destroy(_audioSource.gameObject);
        _audioSource = null;
        if (_sting != null) UnityEngine.Object.Destroy(_sting);
        _sting = null;
    }
}
