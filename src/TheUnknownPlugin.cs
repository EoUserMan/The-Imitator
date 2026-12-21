using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
public sealed class TheUnknownPlugin : BasePlugin
{
    public const string PluginGuid = "com.eouser.theunknown";
    public const string PluginName = "Among Us: The Unknown";
    public const string PluginVersion = "0.1.0-dev";

    private Harmony _harmony;
    private static TheUnknownPlugin _plugin;
    private static bool _loggedSoloSuppression;
    private static ConfigEntry<bool> _enableJumpscare;
    private static ConfigEntry<bool> _enableAudio;
    private static ConfigEntry<float> _chaseSpeed;
    private static ConfigEntry<float> _scareDuration;
    private static ConfigEntry<float> _visualIntensity;

    internal static bool EnableJumpscare => _enableJumpscare == null || _enableJumpscare.Value;
    internal static bool EnableAudio => _enableAudio == null || _enableAudio.Value;
    internal static float ChaseSpeed => _chaseSpeed == null ? 2.35f : _chaseSpeed.Value;
    internal static float ScareDuration => _scareDuration == null ? 1.15f : _scareDuration.Value;
    internal static float VisualIntensity => _visualIntensity == null ? 0.32f : _visualIntensity.Value;

    internal static void LogExternal(string message)
    {
        _plugin?.Log.LogInfo(message);
    }

    public override void Load()
    {
        _plugin = this;
        _harmony = new Harmony(PluginGuid);
        _enableJumpscare = Config.Bind("Horror", "EnableJumpscare", true, "Show the local jumpscare overlay when The Imitator reaches the host.");
        _enableAudio = Config.Bind("Horror", "EnableAudio", true, "Play the original low-volume local horror cue.");
        _chaseSpeed = Config.Bind("Horror", "ChaseSpeed", 2.35f, "Local entity movement speed. Recommended range: 1.0 to 4.0.");
        _scareDuration = Config.Bind("Horror", "ScareDuration", 1.15f, "Jumpscare overlay duration in seconds.");
        _visualIntensity = Config.Bind("Horror", "VisualIntensity", 0.32f, "Jumpscare tint opacity. Lower values are less intense.");

        int patchedLobby = PatchLobbyMinimum();
        int patchedEndChecks = PatchEndCriteriaMethods();
        int patchedHudUpdate = PatchHudUpdate();

        Log.LogInfo(
            $"{PluginName} {PluginVersion} loaded. " +
            $"OnePlayer patches: lobby={patchedLobby}, end-checks={patchedEndChecks}; " +
            $"tablet HUD hook={patchedHudUpdate}.");

        if (patchedEndChecks == 0)
            Log.LogWarning("No CheckEndCriteria method was patched; solo end-prevention may not work on this game version.");

    }

    private int PatchLobbyMinimum()
    {
        var startManager = AccessTools.TypeByName("GameStartManager");
        var update = startManager == null ? null : AccessTools.Method(startManager, "Update");
        if (update == null)
        {
            Log.LogWarning("GameStartManager.Update not found; solo lobby minimum was not changed.");
            return 0;
        }

        try
        {
            var prefix = AccessTools.Method(typeof(TheUnknownPlugin), nameof(LobbyUpdatePrefix));
            _harmony.Patch(update, prefix: new HarmonyMethod(prefix));
            return 1;
        }
        catch (Exception ex)
        {
            Log.LogError($"Could not patch GameStartManager.Update: {ex}");
            return 0;
        }
    }

    private int PatchEndCriteriaMethods()
    {
        int count = 0;
        var gameManager = AccessTools.TypeByName("GameManager");
        var prefix = AccessTools.Method(typeof(TheUnknownPlugin), nameof(CheckEndCriteriaPrefix));

        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (!string.Equals(assembly.GetName().Name, "Assembly-CSharp", StringComparison.Ordinal))
                continue;

            Type[] types;
            try { types = assembly.GetTypes(); }
            catch (ReflectionTypeLoadException ex) { types = ex.Types.Where(t => t != null).ToArray(); }
            catch (Exception ex)
            {
                Log.LogWarning($"Could not enumerate Assembly-CSharp: {ex.GetType().Name}");
                continue;
            }

            foreach (var type in types)
            {
                if (type == null) continue;
                MethodInfo[] methods;
                try
                {
                    methods = type.GetMethods(
                        BindingFlags.Instance | BindingFlags.Static |
                        BindingFlags.Public | BindingFlags.NonPublic |
                        BindingFlags.DeclaredOnly);
                }
                catch { continue; }

                foreach (var method in methods)
                {
                    if (method.Name != "CheckEndCriteria" || method.IsAbstract || method.ContainsGenericParameters)
                        continue;

                    bool relevant =
                        (gameManager != null && gameManager.IsAssignableFrom(type)) ||
                        type.Name.IndexOf("GameFlow", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        type.Name.IndexOf("GameManager", StringComparison.OrdinalIgnoreCase) >= 0;

                    if (!relevant) continue;
                    try
                    {
                        _harmony.Patch(method, prefix: new HarmonyMethod(prefix));
                        count++;
                        Log.LogInfo($"Patched solo end check: {type.FullName}.{method.Name}");
                    }
                    catch (Exception ex)
                    {
                        Log.LogWarning($"Could not patch {type.FullName}.{method.Name}: {ex.GetType().Name}: {ex.Message}");
                    }
                }
            }
        }
        return count;
    }

    private int PatchHudUpdate()
    {
        var hudType = AccessTools.TypeByName("HudManager");
        var update = hudType == null ? null : AccessTools.Method(hudType, "Update");
        if (update == null)
        {
            Log.LogWarning("HudManager.Update not found; tablet touch input may not refresh.");
            return 0;
        }

        try
        {
            var postfix = AccessTools.Method(typeof(TheUnknownPlugin), nameof(HudUpdatePostfix));
            _harmony.Patch(update, postfix: new HarmonyMethod(postfix));
            return 1;
        }
        catch (Exception ex)
        {
            Log.LogWarning($"Could not install tablet HUD hook: {ex.GetType().Name}: {ex.Message}");
            return 0;
        }
    }

    private static void HudUpdatePostfix()
    {
        try { UnknownTablet.Tick(IsHostInStartedSoloMatch()); }
        catch (Exception ex) { _plugin?.Log.LogWarning($"Tablet update failed: {ex.GetType().Name}: {ex.Message}"); }
    }

    private static void LobbyUpdatePrefix(object __instance)
    {
        try
        {
            // The OnePlayer minimum-player override is only enabled for The Skeld.
            if (!IsSkeldMap()) return;

            var property = AccessTools.Property(__instance.GetType(), "MinPlayers");
            if (property != null && property.CanWrite)
            {
                property.SetValue(__instance, 1);
                return;
            }

            var field = AccessTools.Field(__instance.GetType(), "MinPlayers");
            field?.SetValue(__instance, 1);
        }
        catch (Exception ex)
        {
            _plugin?.Log.LogWarning($"Could not set lobby MinPlayers: {ex.GetType().Name}");
        }
    }

    private static bool CheckEndCriteriaPrefix(MethodBase __originalMethod)
    {
        try
        {
            if (!IsHostInStartedSoloMatch()) return true;

            if (!_loggedSoloSuppression)
            {
                _loggedSoloSuppression = true;
                _plugin?.Log.LogInfo(
                    $"OnePlayer solo end check suppressed at " +
                    $"{__originalMethod?.DeclaringType?.FullName}.{__originalMethod?.Name}.");
            }
            return false;
        }
        catch (Exception ex)
        {
            _plugin?.Log.LogWarning($"Solo end check failed open: {ex.GetType().Name}: {ex.Message}");
            return true;
        }
    }

    private static bool IsHostInStartedSoloMatch()
    {
        var clientType = AccessTools.TypeByName("AmongUsClient");
        var playerType = AccessTools.TypeByName("PlayerControl");
        if (clientType == null || playerType == null) return false;

        object client = ReadStaticMember(clientType, "Instance");
        if (client == null || !ReadBool(client, "AmHost") || !ReadBool(client, "IsGameStarted"))
            return false;

        object players = ReadStaticMember(playerType, "AllPlayerControls");
        int? count = players == null ? null : ReadCollectionCount(players);
        return count.HasValue && count.Value == 1 && IsSkeldMap();
    }

    // Among Us map id 0 is The Skeld. If the current map cannot be read,
    // fail closed so the mod remains inactive rather than running elsewhere.
    private static bool IsSkeldMap()
    {
        try
        {
            Type optionsManagerType = AccessTools.TypeByName("GameOptionsManager");
            object manager = ReadStaticMember(optionsManagerType, "Instance");
            object options = manager == null ? null : ReadMember(manager, "CurrentGameOptions");
            object mapId = options == null ? null : ReadMember(options, "MapId");
            if (mapId == null) return false;

            string mapName = mapId.ToString();
            if (mapName.IndexOf("Skeld", StringComparison.OrdinalIgnoreCase) >= 0)
                return true;

            return Convert.ToInt32(mapId) == 0;
        }
        catch
        {
            return false;
        }
    }

    private static object ReadMember(object target, string name)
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

    private static object ReadStaticMember(Type type, string name)
    {
        try
        {
            var property = AccessTools.Property(type, name);
            if (property != null) return property.GetValue(null);
            return AccessTools.Field(type, name)?.GetValue(null);
        }
        catch { return null; }
    }

    private static bool ReadBool(object target, string name)
    {
        try
        {
            var property = AccessTools.Property(target.GetType(), name);
            object value = property != null
                ? property.GetValue(target)
                : AccessTools.Field(target.GetType(), name)?.GetValue(target);
            return value != null && Convert.ToBoolean(value);
        }
        catch { return false; }
    }

    private static int? ReadCollectionCount(object collection)
    {
        try
        {
            Type type = collection.GetType();
            var countProperty = AccessTools.Property(type, "Count");
            if (countProperty != null) return Convert.ToInt32(countProperty.GetValue(collection));

            var countField = AccessTools.Field(type, "Count");
            if (countField != null) return Convert.ToInt32(countField.GetValue(collection));

            var lengthProperty = AccessTools.Property(type, "Length");
            if (lengthProperty != null) return Convert.ToInt32(lengthProperty.GetValue(collection));

            var lengthField = AccessTools.Field(type, "Length");
            if (lengthField != null) return Convert.ToInt32(lengthField.GetValue(collection));

            if (collection is ICollection systemCollection) return systemCollection.Count;
            if (collection is IEnumerable enumerable)
            {
                int count = 0;
                foreach (object ignored in enumerable) count++;
                return count;
            }
        }
        catch { }
        return null;
    }

    public override bool Unload()
    {
        UnknownTablet.Reset();
        _harmony?.UnpatchSelf();
        Log.LogInfo($"{PluginName} unloaded.");
        return true;
    }

}
