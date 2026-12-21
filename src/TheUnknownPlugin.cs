using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using BepInEx;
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

    internal static void LogExternal(string message)
    {
        _plugin?.Log.LogInfo(message);
    }

    public override void Load()
    {
        _plugin = this;
        _harmony = new Harmony(PluginGuid);

        int patchedLobby = PatchLobbyMinimum();
        int patchedEndChecks = PatchEndCriteriaMethods();
        int patchedPlayerUpdate = PatchPlayerUpdate();
        int patchedHudUpdate = PatchHudUpdate();

        Log.LogInfo(
            $"{PluginName} {PluginVersion} loaded. " +
            $"OnePlayer patches: lobby={patchedLobby}, end-checks={patchedEndChecks}; " +
            $"horror update hook={patchedPlayerUpdate}; tablet HUD hook={patchedHudUpdate}.");

        if (patchedEndChecks == 0)
            Log.LogWarning("No CheckEndCriteria method was patched; solo end-prevention may not work on this game version.");

        if (patchedPlayerUpdate == 0)
            Log.LogWarning("PlayerControl.FixedUpdate was not found; the horror state prototype will not tick.");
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

    private int PatchPlayerUpdate()
    {
        var playerType = AccessTools.TypeByName("PlayerControl");
        var update = playerType == null ? null : AccessTools.Method(playerType, "FixedUpdate");
        if (update == null) return 0;

        try
        {
            var postfix = AccessTools.Method(typeof(TheUnknownPlugin), nameof(PlayerFixedUpdatePostfix));
            _harmony.Patch(update, postfix: new HarmonyMethod(postfix));
            return 1;
        }
        catch (Exception ex)
        {
            Log.LogWarning($"Could not install horror update hook: {ex.GetType().Name}: {ex.Message}");
            return 0;
        }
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

    private static void PlayerFixedUpdatePostfix()
    {
        try
        {
            HorrorLoop.Tick(IsHostInStartedSoloMatch());
        }
        catch (Exception ex) { _plugin?.Log.LogWarning($"Horror loop tick failed: {ex.GetType().Name}: {ex.Message}"); }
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
        return count.HasValue && count.Value == 1;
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
        HorrorLoop.Reset();
        UnknownTablet.Reset();
        _harmony?.UnpatchSelf();
        Log.LogInfo($"{PluginName} unloaded.");
        return true;
    }

    // This is the first integration scaffold. It currently tracks the encounter
    // sequence in logs; the in-game character renderer, pathfinding, audio and
    // jumpscare assets are intentionally separate follow-up implementation steps.
    private static class HorrorLoop
    {
        private enum Phase { Waiting, Disguise, Reveal, Chase, Jumpscare, Cooldown }
        private static Phase _phase = Phase.Waiting;
        private static DateTime _nextTransition = DateTime.MinValue;
        private static bool _wasSolo;
        private static int _encounter;

        public static void Tick(bool soloMatch)
        {
            if (!soloMatch)
            {
                if (_wasSolo) Reset();
                _wasSolo = false;
                return;
            }

            if (!_wasSolo)
            {
                _wasSolo = true;
                _phase = Phase.Waiting;
                _nextTransition = DateTime.UtcNow.AddSeconds(12);
                _plugin?.Log.LogInfo("[THE UNKNOWN] Solo session detected. The ship is quiet.");
                return;
            }

            if (DateTime.UtcNow < _nextTransition) return;

            switch (_phase)
            {
                case Phase.Waiting:
                    _encounter++;
                    _phase = Phase.Disguise;
                    _nextTransition = DateTime.UtcNow.AddSeconds(4);
                    _plugin?.Log.LogInfo($"[THE UNKNOWN] Encounter {_encounter}: disguised copy event queued.");
                    break;
                case Phase.Disguise:
                    _phase = Phase.Reveal;
                    _nextTransition = DateTime.UtcNow.AddSeconds(3);
                    _plugin?.Log.LogInfo("[THE UNKNOWN] True-form reveal queued: distorted Fortegreen, name ???.");
                    break;
                case Phase.Reveal:
                    _phase = Phase.Chase;
                    _nextTransition = DateTime.UtcNow.AddSeconds(12);
                    _plugin?.Log.LogInfo("[THE UNKNOWN] Chase phase queued.");
                    break;
                case Phase.Chase:
                    _phase = Phase.Jumpscare;
                    _nextTransition = DateTime.UtcNow.AddMilliseconds(900);
                    _plugin?.Log.LogInfo("[THE UNKNOWN] Contact event: local jumpscare phase queued.");
                    break;
                case Phase.Jumpscare:
                    _phase = Phase.Cooldown;
                    _nextTransition = DateTime.UtcNow.AddSeconds(10);
                    _plugin?.Log.LogInfo("[THE UNKNOWN] Jumpscare phase complete; cooldown started.");
                    break;
                case Phase.Cooldown:
                    _phase = Phase.Waiting;
                    _nextTransition = DateTime.UtcNow.AddSeconds(18);
                    _plugin?.Log.LogInfo("[THE UNKNOWN] Cooldown complete. The next encounter is pending.");
                    break;
            }
        }

        public static void Reset()
        {
            _phase = Phase.Waiting;
            _nextTransition = DateTime.MinValue;
            _wasSolo = false;
            _encounter = 0;
        }
    }
}
