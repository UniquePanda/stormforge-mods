using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace StormforgeMods.Shared;

/// <summary>Helpers for adding own UI elements that copy the look of existing game UI.</summary>
internal static class UiClone
{
    /// <summary>
    /// Instantiates source below an inactive holder, so no script of the clone runs (no Awake/OnEnable), removes every
    /// component that is not from Unity or TextMeshPro, then moves the clone next to the original (same parent, added
    /// as the last sibling). The clone keeps the look (images, texts, layout) but none of the game's behaviour.
    /// </summary>
    internal static GameObject CloneWithoutGameScripts(GameObject source, string name)
    {
        var holder = new GameObject(name + "Holder");
        holder.SetActive(false);

        try
        {
            var clone = UnityEngine.Object.Instantiate(source, holder.transform);
            clone.name = name;

            foreach (var component in clone.GetComponentsInChildren<Component>(true))
            {
                if (component == null)
                    continue;

                var ns = component.GetIl2CppType().Namespace ?? string.Empty;
                if (!ns.StartsWith("UnityEngine", StringComparison.Ordinal) && !ns.StartsWith("TMPro", StringComparison.Ordinal))
                    UnityEngine.Object.DestroyImmediate(component);
            }

            clone.transform.SetParent(source.transform.parent, false);
            return clone;
        }
        finally
        {
            UnityEngine.Object.Destroy(holder);
        }
    }

    /// <summary>Path of target below root for Transform.Find ("" for root itself), null if target is not inside root.</summary>
    internal static string GetRelativePath(Transform root, Transform target)
    {
        var parts = new List<string>();
        for (var t = target; t != null; t = t.parent)
        {
            if (t == root)
            {
                parts.Reverse();
                return string.Join("/", parts);
            }

            parts.Add(t.name);
        }

        return null;
    }

    /// <summary>The object at path below root (see GetRelativePath), null if not found.</summary>
    internal static GameObject Find(GameObject root, string path)
    {
        if (root == null || path == null)
            return null;

        return path.Length == 0 ? root : root.transform.Find(path)?.gameObject;
    }

    /// <summary>
    /// Multi-line dump of a UI hierarchy for diagnostic logs: name, active state, rect size, anchored position, pivot
    /// and component types, down to maxDepth levels below t.
    /// </summary>
    internal static string DescribeHierarchy(Transform t, int maxDepth = int.MaxValue) => DescribeHierarchy(t, 1, maxDepth);

    private static string DescribeHierarchy(Transform t, int depth, int maxDepth)
    {
        var sb = new StringBuilder();
        var rect = t.TryCast<RectTransform>();
        sb.Append(new string(' ', depth * 2)).Append(t.name).Append(t.gameObject.activeSelf ? "" : " (inactive)");
        if (rect != null)
            sb.Append($" rect={rect.rect.width:F0}x{rect.rect.height:F0} pos={rect.anchoredPosition} pivot={rect.pivot}");

        sb.Append(" [");
        foreach (var component in t.GetComponents<Component>())
        {
            if (component != null)
                sb.Append(component.GetIl2CppType().Name).Append(' ');
        }

        sb.Append(']');

        if (depth <= maxDepth)
        {
            for (var i = 0; i < t.childCount; i++)
                sb.Append('\n').Append(DescribeHierarchy(t.GetChild(i), depth + 1, maxDepth));
        }

        return sb.ToString();
    }
}
