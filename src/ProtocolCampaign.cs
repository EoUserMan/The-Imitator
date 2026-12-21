using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

// Authoritative mandatory campaign state. Tablet UI only displays and submits inspections.
internal static class ProtocolCampaign
{
    internal enum Chapter { RoutineInspection, RestorePower, CheckExtraSignal, ReviewCameraFeed, RecoverCorruptedRecord, TraceSignal, Reveal, Pursuit }

    private sealed class Objective
    {
        public string Title;
        public string Instruction;
        public string[] Aliases;
    }

    private static readonly Objective[] Objectives =
    {
        new Objective { Title = "INSPEÇÃO DE ROTINA", Instruction = "Visite os três pontos indicados e confirme cada inspeção no dispositivo.", Aliases = new[] { "Cafeteria", "Storage", "Admin" } },
        new Objective { Title = "RESTAURAR A ENERGIA", Instruction = "Vá até a Elétrica e inspecione o painel de energia.", Aliases = new[] { "Electrical" } },
        new Objective { Title = "VERIFICAR O SINAL EXTRA", Instruction = "Vá até a Administração e verifique a leitura de movimento.", Aliases = new[] { "Admin" } },
        new Objective { Title = "REVISAR AS CÂMERAS", Instruction = "Vá até a Segurança e investigue a anomalia nas câmeras.", Aliases = new[] { "Security" } },
        new Objective { Title = "RECUPERAR O REGISTRO CORROMPIDO", Instruction = "Vá até a Comunicação e recupere o registro danificado.", Aliases = new[] { "Communications" } },
        new Objective { Title = "RASTREAR O SINAL", Instruction = "Vá até o Reator e investigue a última origem conhecida do sinal.", Aliases = new[] { "Reactor" } }
    };

    private static bool _active;
    private static int _index;
    private static int _inspectionPoint;
    private static bool _targetAvailable;
    private static string _targetName = "";
    private static Vector3 _targetPosition;
    private static float _nextResolve;
    private static float _lastReminder;
    private static float _alertUntil;
    private static string _alert = "";
    private static string _story = "";
    private static readonly List<string> Records = new List<string>();

    internal static bool Active => _active;
    internal static bool IsRevealOrPursuit => _index >= (int)Chapter.Reveal;
    internal static string Alert => Time.unscaledTime < _alertUntil ? _alert : "";
    internal static string StoryText => _story;
    internal static string RecordsText => Records.Count == 0 ? "[NO RECORDS]" : string.Join("\n", Records.ToArray());
    internal static string TargetName => _targetAvailable ? _targetName : "DESTINO NÃO LOCALIZADO";
    internal static Vector3 TargetPosition => _targetPosition;
    internal static bool HasTarget => _targetAvailable;
    internal static int CurrentIndex => _index;
    internal static string CurrentTitle => _index < Objectives.Length ? Objectives[_index].Title : (_index == 6 ? "THE FACE BENEATH THE DISGUISE" : "THE PURSUIT");
    internal static string CurrentInstruction => _index < Objectives.Length ? Objectives[_index].Instruction : (_index == 6 ? "The duplicate is changing. Stay alert." : "Keep moving. The Imitator is following you.");
    internal static string Progress => _index == 0 ? _inspectionPoint + "/3" : (_index < 6 ? "0/1" : (_index == 6 ? "REVEAL" : "ACTIVE"));

    internal static void Begin()
    {
        if (_active) return;
        _active = true;
        _index = 0;
        _inspectionPoint = 0;
        _targetAvailable = false;
        Records.Clear();
        _story = "The ship is quiet. Every system reports a normal solo session. Complete the inspection points to begin.";
        ShowAlert("PROTOCOLO DESCONHECIDO INICIADO", 4f);
        TheUnknownPlugin.LogExternal("[PROTOCOL UNKNOWN] Campaign started.");
        ResolveTarget(true);
    }

    internal static void Tick()
    {
        if (!_active) return;
        if (Time.unscaledTime >= _nextResolve) ResolveTarget(false);
        if (!_targetAvailable && Time.unscaledTime >= _lastReminder)
        {
            _lastReminder = Time.unscaledTime + 8f;
            ShowAlert("DESTINO NÃO LOCALIZADO — VERIFIQUE O DISPOSITIVO", 3f);
        }
    }

    internal static bool IsPlayerNearTarget()
    {
        if (!_active || !_targetAvailable || _index >= 6) return false;
        object player = GetStatic(AccessTools.TypeByName("PlayerControl"), "LocalPlayer");
        object position = Get(Get(player, "transform"), "position");
        if (!TryVector(position, out Vector3 p)) return false;
        return Vector2.Distance(new Vector2(p.x, p.y), new Vector2(_targetPosition.x, _targetPosition.y)) <= 2.8f;
    }

    internal static bool TryInspect()
    {
        if (!_active || !IsPlayerNearTarget()) return false;

        if (_index == 0)
        {
            _inspectionPoint++;
            ShowAlert("PONTO DE MISSÃO " + _inspectionPoint + "/3 CONFIRMADO", 2.5f);
            if (_inspectionPoint < 3)
            {
                _targetAvailable = false;
                _nextResolve = 0f;
                ResolveTarget(true);
                return true;
            }
            AddRecord("INSPEÇÃO CONCLUÍDA");
            Advance("INSPECTION COMPLETE");
            return true;
        }

        switch (_index)
        {
            case 1:
                AddRecord("EVENTO DE ENERGIA: ORIGEM DESCONHECIDA");
                Advance("POWER EVENT: SOURCE UNKNOWN");
                break;
            case 2:
                AddRecord("JOGADORES DETECTADOS: 1");
                AddRecord("ASSINATURAS DE MOVIMENTO: 2");
                Advance("MOVEMENT SIGNATURES: 2");
                break;
            case 3:
                AddRecord("CORRESPONDÊNCIA VISUAL: 100%");
                TheImitatorEntity.ShowCameraAnomaly(_targetPosition);
                Advance("VISUAL MATCH: 100%");
                break;
            case 4:
                AddRecord("ATIVIDADE NÃO REGISTRADA");
                AddRecord("PADRÃO EM ANÁLISE");
                AddRecord("ALVO COPIADO");
                Advance("SUBJECT COPIED");
                break;
            case 5:
                AddRecord("ORIGEM DO SINAL LOCALIZADA");
                _index = 6;
                _story = StoryForIndex(6);
                _targetAvailable = false;
                ShowAlert("TRIPULANTE DESCONHECIDO DETECTADO", 4f);
                TheUnknownPlugin.LogExternal("[PROTOCOL UNKNOWN] Investigation complete. Starting reveal.");
                TheImitatorEntity.BeginEncounter();
                break;
        }
        return true;
    }

    internal static void OnRevealComplete()
    {
        if (!_active || _index != 6) return;
        AddRecord("IDENTIFICAÇÃO: THE IMITATOR");
        _index = 7;
        _story = StoryForIndex(7);
        ShowAlert("ENTITY DESIGNATION: THE IMITATOR", 4f);
    }

    internal static void OnJumpscare()
    {
        if (!_active) return;
        _story = "The Imitator reached you. The screen recovered, but the session did not end. The ship still reports one player. A new signal is already active. IT REMEMBERS YOUR SHAPE.";
        AddRecord("IT REMEMBERS YOUR SHAPE");
        ShowAlert("ELE LEMBRA A SUA FORMA.", 4f);
    }

    private static void Advance(string alert)
    {
        _index++;
        _story = StoryForIndex(_index);
        _targetAvailable = false;
        _nextResolve = 0f;
        ShowAlert(alert, 3.5f);
        TheUnknownPlugin.LogExternal("[PROTOCOL UNKNOWN] Objective completed: " + alert);
        ResolveTarget(true);
    }

    private static string StoryForIndex(int index)
    {
        switch (index)
        {
            case 1: return "The first inspection is complete. Electrical reports a power fluctuation with no source. The event appears in the ship records before it can be explained.";
            case 2: return "Admin confirms one active player. The movement monitor records two distinct signatures. No second crewmate appears on the roster.";
            case 3: return "Security shows a second crewmate. It matches your color and visible accessories. The recording freezes when you look closer.";
            case 4: return "The communications record is damaged. UNREGISTERED ACTIVITY. PATTERN MATCH: IN PROGRESS. SUBJECT COPIED. The system claims the entries were written by your own profile.";
            case 5: return "The signal moves to a final location. It follows your route but never appears on the player list. Something is waiting at the end.";
            case 6: return "The copy stops pretending. Its accessories disappear and its body turns a corrupted Fortegreen. The name field contains only three question marks.";
            case 7: return "The Imitator no longer hides. It is moving toward you. Every corridor seems to lead back to the same signal.";
            default: return "The ship is quiet. Your inspection begins as usual.";
        }
    }

    private static void AddRecord(string value)
    {
        if (!Records.Contains(value)) Records.Add(value);
    }

    internal static void ShowAlert(string value, float duration)
    {
        _alert = value;
        _alertUntil = Time.unscaledTime + duration;
    }

    private static void ResolveTarget(bool force)
    {
        if (!_active || _index >= 6) return;
        if (!force && Time.unscaledTime < _nextResolve) return;
        _nextResolve = Time.unscaledTime + 2f;
        _targetAvailable = false;

        object ship = GetStatic(AccessTools.TypeByName("ShipStatus"), "Instance");
        object rooms = Get(ship, "AllRooms");
        if (rooms == null) return;

        var targetRooms = new List<Tuple<string, Bounds>>();
        foreach (object room in Enumerate(rooms))
        {
            if (room == null) continue;
            object roomId = Get(room, "RoomId");
            string name = roomId == null ? room.GetType().Name : roomId.ToString();
            object area = Get(room, "roomArea") ?? Get(room, "RoomArea");
            object boundsValue = Get(area, "bounds") ?? Get(area, "Bounds");
            object centerValue = Get(boundsValue, "center") ?? Get(boundsValue, "Center");
            object sizeValue = Get(boundsValue, "size") ?? Get(boundsValue, "Size");
            if (!TryVector(centerValue, out Vector3 center) || !TryVector(sizeValue, out Vector3 size)) continue;
            targetRooms.Add(Tuple.Create(name, new Bounds(center, size)));
        }
        if (targetRooms.Count == 0) return;

        string[] aliases = _index == 0
            ? new[] { Objectives[0].Aliases[Math.Min(_inspectionPoint, 2)] }
            : Objectives[_index].Aliases;
        Tuple<string, Bounds> selectedRoom = null;
        foreach (string alias in aliases)
        {
            selectedRoom = targetRooms.Find(room => room.Item1.IndexOf(alias, StringComparison.OrdinalIgnoreCase) >= 0);
            if (selectedRoom != null) break;
        }
        if (selectedRoom == null) return;

        // Aim at a real in-room Console component, not at the map or room center.
        // If no usable console exists in the requested room, keep navigation unavailable.
        try
        {
            var behaviours = UnityEngine.Object.FindObjectsOfType<MonoBehaviour>();
            float bestDistance = float.MaxValue;
            Vector3 bestPosition = Vector3.zero;
            foreach (var behaviour in behaviours)
            {
                if (behaviour == null) continue;
                string typeName = behaviour.GetType().Name;
                if (typeName.IndexOf("Console", StringComparison.OrdinalIgnoreCase) < 0) continue;
                Vector3 consolePosition = behaviour.transform.position;
                if (!selectedRoom.Item2.Contains(consolePosition)) continue;

                float distance = 0f;
                object usableDistance = Get(behaviour, "UsableDistance");
                if (usableDistance != null)
                {
                    try { distance = Convert.ToSingle(usableDistance); } catch { distance = 0f; }
                }

                object taskTypes = Get(behaviour, "TaskTypes") ?? Get(behaviour, "ValidTasks");
                bool hasTaskMetadata = taskTypes != null;
                if (!hasTaskMetadata && distance <= 0f) continue;

                object player = GetStatic(AccessTools.TypeByName("PlayerControl"), "LocalPlayer");
                object playerPosition = Get(Get(player, "transform"), "position");
                if (TryVector(playerPosition, out Vector3 playerPoint))
                    distance = Vector2.Distance(playerPoint, consolePosition);
                else
                    distance = Vector2.Distance(selectedRoom.Item2.center, consolePosition);

                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    bestPosition = consolePosition;
                }
            }

            if (bestDistance < float.MaxValue)
            {
                _targetName = selectedRoom.Item1 + " — PONTO DE INTERAÇÃO";
                _targetPosition = bestPosition;
                _targetAvailable = true;
            }
        }
        catch (Exception ex)
        {
            TheUnknownPlugin.LogExternal("[PROTOCOL UNKNOWN] Console waypoint lookup failed: " + ex.GetType().Name);
            _targetAvailable = false;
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
            yield return Get(enumerator, "Current");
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

    private static object Invoke(object target, string name)
    {
        if (target == null) return null;
        try { return AccessTools.Method(target.GetType(), name)?.Invoke(target, null); }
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
        _active = false;
        _index = 0;
        _inspectionPoint = 0;
        _targetAvailable = false;
        _targetName = "";
        _alert = "";
        _story = "";
        _alertUntil = 0f;
        _nextResolve = 0f;
        _lastReminder = 0f;
        Records.Clear();
    }
}
