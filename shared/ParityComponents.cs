using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime.InteropTypes;
using RobotoGames.Parity.Engine;

namespace StormforgeMods.Shared;

/// <summary>
/// Component lookup on Parity entities. The generic ParityGameObject.GetComponent{T} returns null under Il2CppInterop,
/// so the component list is scanned and each entry cast to the wanted type.
/// </summary>
internal static class ParityComponents
{
    /// <summary>The first component of type T (or a subclass), null if there is none.</summary>
    internal static T Find<T>(ParityGameObject pgo) where T : Il2CppObjectBase => Find<T>(pgo, null);

    /// <summary>The first component of type T (or a subclass) that matches, null if there is none.</summary>
    internal static T Find<T>(ParityGameObject pgo, Func<T, bool> match) where T : Il2CppObjectBase
    {
        var components = pgo?._components;
        if (components == null)
            return null;

        for (int i = 0; i < components.Count; i++)
        {
            var component = components[i]?.TryCast<T>();
            if (component != null && (match == null || match(component)))
                return component;
        }

        return null;
    }

    /// <summary>Comma-separated full type names of all components, for diagnostic logs.</summary>
    internal static string Describe(ParityGameObject pgo)
    {
        var components = pgo?._components;
        if (components == null)
            return "(no list)";

        var names = new List<string>();
        for (int i = 0; i < components.Count; i++)
            names.Add(components[i] != null ? components[i].GetIl2CppType().FullName : "null");

        return string.Join(", ", names);
    }
}
