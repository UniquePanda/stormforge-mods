using System;
using System.Collections.Generic;
using RobotoGames.Maps;
using RobotoGames.Parity.Engine;

namespace WaypointDistance;

/// <summary>
/// Looks up world positions of map objects (markers, waypoints, pings, POIs).
/// Map objects have no transform component; their position lives in SharedMapObjectPositionComponent
/// (position = XZ as Vector2Float, positionY = height, 0 for waypoints/pings placed on the map).
/// The generic ParityGameObject.GetComponent&lt;T&gt; returns null under Il2CppInterop,
/// so the component list is scanned and the result cached per map object.
/// </summary>
internal static class MapObjectPositions
{
    private const int MaxCacheSize = 512;

    private static readonly Dictionary<IntPtr, SharedMapObjectPositionComponent> Cache = new();

    public static SharedMapObjectPositionComponent Find(ClientMapObjectComponent mapObject)
    {
        if (mapObject == null)
            return null;

        if (Cache.TryGetValue(mapObject.Pointer, out var cached) && cached != null && !cached.WasCollected)
            return cached;

        var found = Scan(mapObject.gameObject);
        if (found != null)
        {
            if (Cache.Count >= MaxCacheSize)
                Cache.Clear();
            Cache[mapObject.Pointer] = found;
        }
        return found;
    }

    /// <summary>
    /// World XZ position and height. Returns false if unknown; a persisted waypoint reports (0, 0)
    /// for a short time after loading a world.
    /// </summary>
    public static bool TryGet(ClientMapObjectComponent mapObject, out float x, out float y, out float z)
    {
        x = y = z = 0f;
        var component = Find(mapObject);
        var xz = component?.position;
        if (xz == null)
            return false;
        x = xz.x;
        z = xz.y;
        y = component.positionY;
        return x != 0f || z != 0f;
    }

    private static SharedMapObjectPositionComponent Scan(ParityGameObject pgo)
    {
        var components = pgo?._components;
        if (components == null)
            return null;
        for (int i = 0; i < components.Count; i++)
        {
            var component = components[i]?.TryCast<SharedMapObjectPositionComponent>();
            if (component != null)
                return component;
        }
        return null;
    }
}
