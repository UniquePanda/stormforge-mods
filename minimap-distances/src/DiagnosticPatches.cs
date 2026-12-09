using System;
using System.Collections.Generic;
using HarmonyLib;
using RobotoGames.Parity.Engine;
using RobotoGames.Maps;
using RobotoGames.Parity;
using UnityEngine;
using BVector3 = BulletSharp.Math.Vector3;
using Il2CppGuid = Il2CppSystem.Guid;

namespace MinimapDistances;

/// <summary>
/// Optional logging of minimap internals (helper instances, call rates, map objects, edge icons), useful when a game
/// update breaks the mod. Read-only; enabled via config "Debug.DiagnosticLogging".
/// </summary>
[HarmonyPatch(typeof(WorldMapIconHelper))]
internal static class DiagnosticPatches
{
    private const float ReportIntervalSeconds = 5f;
    private const int MaxListedObjects = 15;
    private const int MaxListedOthers = 3;
    private const int MaxErrorLogs = 10;

    private sealed class HelperStats
    {
        public int RefreshAvatarCalls;
        public int RefreshEdgeIconsCalls;
        public int TryEdgeIconCalls;
        public int TryEdgeIconTrue;
        public readonly HashSet<string> EdgeSamples = new();
        public BVector3 LastPlayerPosition;
        public float LastRotationY;
        public float WindowStart = -1f;
    }

    private static readonly Dictionary<IntPtr, HelperStats> Stats = new();
    private static int _errorCount;

    private static HelperStats GetStats(WorldMapIconHelper helper)
    {
        if (!Stats.TryGetValue(helper.Pointer, out var stats))
        {
            stats = new HelperStats();
            Stats[helper.Pointer] = stats;
        }
        return stats;
    }

    private static void LogError(string where, Exception e)
    {
        if (_errorCount++ < MaxErrorLogs)
            Plugin.Logger.LogError($"[diag] {where}: {e}");
    }

    [HarmonyPostfix]
    [HarmonyPatch(nameof(WorldMapIconHelper.RefreshAvatarIconAndCameraCone))]
    private static void RefreshAvatarIconAndCameraConePostfix(WorldMapIconHelper __instance, BVector3 playerPosition, float rotationY)
    {
        try
        {
            var stats = GetStats(__instance);
            stats.RefreshAvatarCalls++;
            stats.LastPlayerPosition = playerPosition;
            stats.LastRotationY = rotationY;

            float now = Time.realtimeSinceStartup;
            if (stats.WindowStart < 0f)
            {
                stats.WindowStart = now;
                return;
            }
            if (now - stats.WindowStart >= ReportIntervalSeconds)
            {
                Report(__instance, stats, now - stats.WindowStart);
                stats.WindowStart = now;
                stats.RefreshAvatarCalls = 0;
                stats.RefreshEdgeIconsCalls = 0;
                stats.TryEdgeIconCalls = 0;
                stats.TryEdgeIconTrue = 0;
                stats.EdgeSamples.Clear();
            }
        }
        catch (Exception e)
        {
            LogError(nameof(RefreshAvatarIconAndCameraConePostfix), e);
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(nameof(WorldMapIconHelper.RefreshEdgeIcons))]
    private static void RefreshEdgeIconsPostfix(WorldMapIconHelper __instance)
    {
        try { GetStats(__instance).RefreshEdgeIconsCalls++; }
        catch (Exception e) { LogError(nameof(RefreshEdgeIconsPostfix), e); }
    }

    [HarmonyPostfix]
    [HarmonyPatch(nameof(WorldMapIconHelper.TryEdgeIcon))]
    private static void TryEdgeIconPostfix(WorldMapIconHelper __instance, GameObject mapIconGameObject, RectTransform edgeTransform, bool __result)
    {
        try
        {
            var stats = GetStats(__instance);
            stats.TryEdgeIconCalls++;
            if (!__result)
                return;
            stats.TryEdgeIconTrue++;
            if (stats.EdgeSamples.Count < MaxListedObjects)
            {
                string icon = mapIconGameObject != null ? mapIconGameObject.name : "null";
                string edge = edgeTransform != null
                    ? $"{edgeTransform.name} (parent={ParentName(edgeTransform)}, sameAsIcon={mapIconGameObject != null && edgeTransform.gameObject.Pointer == mapIconGameObject.Pointer})"
                    : "null";
                stats.EdgeSamples.Add($"{icon} -> {edge}");
            }
        }
        catch (Exception e)
        {
            LogError(nameof(TryEdgeIconPostfix), e);
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(nameof(WorldMapIconHelper.OnWayPointSet))]
    private static void OnWayPointSetPostfix(WorldMapIconHelper __instance, Il2CppGuid avatarID, Il2CppGuid waypointID)
        => LogEvent(__instance, "OnWayPointSet", avatarID, waypointID);

    [HarmonyPostfix]
    [HarmonyPatch(nameof(WorldMapIconHelper.OnWayPointCleared))]
    private static void OnWayPointClearedPostfix(WorldMapIconHelper __instance, Il2CppGuid avatarID, Il2CppGuid waypointID)
        => LogEvent(__instance, "OnWayPointCleared", avatarID, waypointID);

    [HarmonyPostfix]
    [HarmonyPatch(nameof(WorldMapIconHelper.OnPingSet))]
    private static void OnPingSetPostfix(WorldMapIconHelper __instance, Il2CppGuid avatarID, Il2CppGuid pingObjectID)
        => LogEvent(__instance, "OnPingSet", avatarID, pingObjectID);

    [HarmonyPostfix]
    [HarmonyPatch(nameof(WorldMapIconHelper.OnPingCleared))]
    private static void OnPingClearedPostfix(WorldMapIconHelper __instance, Il2CppGuid avatarID, Il2CppGuid pingID)
        => LogEvent(__instance, "OnPingCleared", avatarID, pingID);

    private static void LogEvent(WorldMapIconHelper helper, string name, Il2CppGuid avatarID, Il2CppGuid objectID)
    {
        try
        {
            Plugin.Logger.LogInfo($"[diag] {helper._mapType} {name} avatar={avatarID.ToString()} object={objectID.ToString()} " +
                                  $"isTarget={helper.IsPingOrWaypointTarget(objectID)}");
        }
        catch (Exception e)
        {
            LogError(name, e);
        }
    }

    private static void Report(WorldMapIconHelper helper, HelperStats stats, float window)
    {
        var icons = helper._objectIDToMapIconGameObject;
        var objects = helper._objectIDToMapObjectComponent;
        var edges = helper._edgeGameObjects;
        var minimapIcons = helper._minimapIcons;
        var p = stats.LastPlayerPosition;

        var log = Plugin.Logger;
        log.LogInfo($"[diag] ==== {helper._mapType} helper 0x{helper.Pointer.ToInt64():X} (GO '{helper.gameObject.name}', active={helper.isActiveAndEnabled}) ====");
        log.LogInfo($"[diag] calls/s: RefreshAvatarIconAndCameraCone={stats.RefreshAvatarCalls / window:F1} " +
                    $"RefreshEdgeIcons={stats.RefreshEdgeIconsCalls / window:F1} TryEdgeIcon={stats.TryEdgeIconCalls / window:F1} " +
                    $"(true={stats.TryEdgeIconTrue / window:F1}), frames/s={1f / Time.smoothDeltaTime:F0}");
        log.LogInfo($"[diag] player=({p.X:F1}, {p.Y:F1}, {p.Z:F1}) rotY={stats.LastRotationY:F1} mapScale={helper._mapScale}");
        log.LogInfo($"[diag] counts: mapIcons={icons?.Count} mapObjects={objects?.Count} edgeGameObjects={edges?.Count} " +
                    $"minimapIcons={minimapIcons?.Count} parents: icon='{NameOf(helper._iconParent)}' " +
                    $"marker='{NameOf(helper._markerParent)}' edge='{NameOf(helper._edgeParent)}'");

        if (edges != null && edges.Count > 0)
        {
            var names = new List<string>();
            foreach (var go in edges)
            {
                if (names.Count >= MaxListedObjects) break;
                names.Add(go != null ? $"{go.name}(parent={ParentName(go.transform)})" : "null");
            }
            log.LogInfo($"[diag] edgeGameObjects: {string.Join(", ", names)}");
        }
        foreach (var sample in stats.EdgeSamples)
            log.LogInfo($"[diag] TryEdgeIcon=true: {sample}");

        if (objects == null)
            return;

        var targets = new List<string>();
        var others = new List<(float dist, string text)>();
        foreach (var kv in objects)
        {
            var id = kv.Key;
            string text = DescribeMapObject(helper, id, kv.Value, p, out float dist);
            if (helper.IsPingOrWaypointTarget(id))
                targets.Add(text);
            else
                others.Add((dist, text));
        }

        log.LogInfo($"[diag] ping/waypoint targets ({targets.Count}):");
        foreach (var t in targets)
            log.LogInfo($"[diag]   * {t}");

        others.Sort((a, b) => a.dist.CompareTo(b.dist));
        log.LogInfo($"[diag] nearest other map objects ({Math.Min(others.Count, MaxListedOthers)} of {others.Count}):");
        for (int i = 0; i < others.Count && i < MaxListedOthers; i++)
            log.LogInfo($"[diag]   - {others[i].text}");
    }

    private static string DescribeMapObject(WorldMapIconHelper helper, Il2CppGuid id, ClientMapObjectComponent mapObject, BVector3 player, out float dist)
    {
        dist = float.MaxValue;
        string name = "?";
        string pos = "no game object";
        try
        {
            var pgo = mapObject?.gameObject;
            if (pgo != null)
            {
                name = pgo.name;
                if (helper.IsPingOrWaypointTarget(id))
                    DumpComponentsOnce(id, pgo);

                if (MapObjectPositions.TryGet(mapObject, out float x, out float y, out float z))
                {
                    float dx = x - player.X, dy = y - player.Y, dz = z - player.Z;
                    dist = MathF.Sqrt(dx * dx + dy * dy + dz * dz);
                    float distXZ = MathF.Sqrt(dx * dx + dz * dz);
                    pos = $"pos=({x:F0}, {y:F0}, {z:F0}) dist={dist:F0} distXZ={distXZ:F0}";
                }
                else
                {
                    pos = "position unknown";
                }
            }
        }
        catch (Exception e)
        {
            pos = $"error: {e.Message}";
        }

        string icon = "no icon";
        var icons = helper._objectIDToMapIconGameObject;
        if (icons != null && icons.ContainsKey(id))
        {
            var iconGO = icons[id];
            if (iconGO != null)
            {
                var rt = iconGO.GetComponent<RectTransform>();
                string anchored = rt != null ? $" anchored=({rt.anchoredPosition.x:F1}, {rt.anchoredPosition.y:F1})" : "";
                icon = $"icon='{iconGO.name}' active={iconGO.activeInHierarchy} parent={ParentName(iconGO.transform)}{anchored}";
            }
        }

        return $"{name} [{id.ToString()}] {pos} {icon}";
    }


    private static readonly HashSet<string> DumpedObjects = new();

    private static void DumpComponentsOnce(Il2CppGuid id, ParityGameObject pgo)
    {
        if (!DumpedObjects.Add(id.ToString()))
            return;
        Plugin.Logger.LogInfo($"[diag] components of '{pgo.name}' [{id.ToString()}]: {ComponentList(pgo)}");
        var parent = pgo.parentGameObject;
        Plugin.Logger.LogInfo($"[diag]   parent: {(parent != null ? $"'{parent.name}': {ComponentList(parent)}" : "none")}");
    }

    private static string ComponentList(ParityGameObject pgo)
    {
        var components = pgo._components;
        if (components == null)
            return "(no list)";
        var names = new List<string>();
        for (int i = 0; i < components.Count; i++)
            names.Add(components[i] != null ? components[i].GetIl2CppType().FullName : "null");
        return string.Join(", ", names);
    }

    private static string NameOf(UnityEngine.Object obj) => obj != null ? obj.name : "null";

    private static string ParentName(Transform t)
        => t != null && t.parent != null ? t.parent.name : "none";
}
