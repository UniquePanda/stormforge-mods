using System;
using System.Collections.Generic;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using RobotoGames.Parity;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using BVector3 = BulletSharp.Math.Vector3;

namespace MinimapDistances;

/// <summary>
/// Shows the distance to the player next to minimap icons (by default only waypoints and pings).
/// Hooked into WorldMapIconHelper.RefreshAvatarIconAndCameraCone, which runs every frame and receives the player
/// position. Labels are children of the icon GameObjects, so they follow the icon when the game reparents it to the
/// minimap edge. Read-only: never touches game state.
/// </summary>
[HarmonyPatch(typeof(WorldMapIconHelper))]
internal static class DistanceLabels
{
    private const string LabelName = "MinimapDistancesLabel";
    private const int MaxErrorLogs = 10;
    private const float LabelGap = 3f;               // icon <-> label, in label (text) units
    private const float InsideBuffer = 2f;           // margin to the minimap border before the label switches to edge placement, in label units
    private const float PlacementHysteresis = 1.25f; // edge placement switches between horizontal/vertical only past ~51°/39°
    private const float FallbackClampFactor = 0.84f; // edge icon distance / reported radius, observed in game

    private sealed class Label
    {
        public GameObject GameObject;
        public RectTransform RectTransform;
        public TextMeshProUGUI Text;
        public int ShownValue = int.MinValue;
        public Vector2 HalfSize;
        public Placement Placement;
        // Largest visible icon extent seen so far (world units), per parent: the icon sprite pulses, and the edge
        // parent may scale icons differently.
        public Vector2 MaxIconHalfInside;
        public Vector2 MaxIconHalfEdge;
    }

    private enum Placement
    {
        None,
        Inside,    // icon fully inside the minimap: label above the icon
        Left,      // icon at/near the right border
        Right,     // icon at/near the left border
        Above,     // icon at/near the bottom border
        EdgeBelow, // icon at/near the top border
    }

    private static readonly Dictionary<IntPtr, Label> Labels = new();
    private static readonly List<IntPtr> StaleLabels = new();
    private static readonly Il2CppStructArray<Vector3> Corners = new(4);
    private static TMP_FontAsset _font;
    private static Material _labelMaterial;
    private static Vector2 _edgeCenter;
    private static float _edgeRadius;
    private static bool _hasEdgeCenter;
    private static float _clampRadiusWorld; // fallback only: measured distance of edge icons to the reported center
    private static int _errorCount;

    [HarmonyPostfix]
    [HarmonyPatch(nameof(WorldMapIconHelper.RefreshEdgeIcons))]
    private static void RefreshEdgeIconsPostfix(WorldMapIconHelper __instance, Vector2 center, float radius)
    {
        // Minimap center and radius in the local space of _edgeParent (edge icons are clamped to this circle).
        if (__instance._mapType == WorldMapIconHelper.MapType.Minimap)
        {
            _edgeCenter = center;
            _edgeRadius = radius;
            _hasEdgeCenter = true;
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(nameof(WorldMapIconHelper.RefreshAvatarIconAndCameraCone))]
    private static void Postfix(WorldMapIconHelper __instance, BVector3 playerPosition)
    {
        try
        {
            if (__instance._mapType != WorldMapIconHelper.MapType.Minimap)
                return;
            Update(__instance, playerPosition);
        }
        catch (Exception e)
        {
            if (_errorCount++ < MaxErrorLogs)
                Plugin.Logger.LogError($"{nameof(DistanceLabels)}: {e}");
        }
    }

    private static void Update(WorldMapIconHelper helper, BVector3 player)
    {
        var icons = helper._objectIDToMapIconGameObject;
        var mapObjects = helper._objectIDToMapObjectComponent;
        if (icons == null || mapObjects == null)
            return;

        bool enabled = Plugin.Enabled.Value;
        bool targetsOnly = Plugin.OnlyPingsAndWaypoints.Value;
        bool horizontal = Plugin.HorizontalOnly.Value;

        foreach (var entry in icons)
        {
            var icon = entry.Value;
            if (icon == null)
                continue;

            var id = entry.Key;
            bool show = enabled
                        && icon.activeInHierarchy
                        && (!targetsOnly || helper.IsPingOrWaypointTarget(id))
                        && mapObjects.ContainsKey(id)
                        && MapObjectPositions.TryGet(mapObjects[id], out float x, out float y, out float z)
                        && SetDistance(GetOrCreateLabel(icon, helper), icon, helper, Distance(player, x, y, z, horizontal));

            if (!show && Labels.TryGetValue(icon.Pointer, out var hidden) && hidden.GameObject != null)
                hidden.GameObject.SetActive(false);
        }

        RemoveDestroyedLabels();
    }

    private static float Distance(BVector3 player, float x, float y, float z, bool horizontal)
    {
        float dx = x - player.X;
        float dz = z - player.Z;
        // Waypoints and pings placed on the map have height 0; a 3D distance would never reach 0 there.
        float dy = horizontal || y == 0f ? 0f : y - player.Y;
        return MathF.Sqrt(dx * dx + dy * dy + dz * dz);
    }

    /// <summary>Updates text (only when the shown value changes) and placement. Always returns true.</summary>
    private static bool SetDistance(Label label, GameObject icon, WorldMapIconHelper helper, float meters)
    {
        if (!label.GameObject.activeSelf)
            label.GameObject.SetActive(true);

        // Below 1 km: whole meters; above: 100 m steps shown as km with one decimal.
        int value = meters < 1000f ? (int)MathF.Round(meters) : 1000 + (int)MathF.Round(meters / 100f);
        if (value != label.ShownValue)
        {
            label.ShownValue = value;
            label.Text.text = meters < 1000f ? $"{value} m" : $"{meters / 1000f:0.0} km";
            label.HalfSize = new Vector2(label.Text.preferredWidth, label.Text.preferredHeight) * 0.5f;
            label.RectTransform.sizeDelta = label.HalfSize * 2f;
        }

        // Keep the label upright in case the icon is rotated.
        if (label.RectTransform.rotation != Quaternion.identity)
            label.RectTransform.rotation = Quaternion.identity;

        Place(label, icon, helper);
        return true;
    }

    /// <summary>
    /// Above the icon if icon and label fit completely inside the visible minimap circle; otherwise (icon at or near
    /// the border) directly next to the icon on the side facing the center: left/right at the side borders,
    /// below/above at the top/bottom border.
    /// Everything is computed in world (= screen) space, so rotated or mirrored parents don't matter.
    /// </summary>
    private static void Place(Label label, GameObject icon, WorldMapIconHelper helper)
    {
        var iconRT = icon.transform.TryCast<RectTransform>();
        if (iconRT == null)
            return;

        float unit = Mathf.Abs(label.RectTransform.lossyScale.x); // world units per label unit
        Vector2 labelHalf = label.HalfSize * unit;
        float gap = LabelGap * unit;

        // Stable icon center: the icon's own rect, not the pulsing sprite.
        Vector2 iconCenter = iconRT.TransformPoint(iconRT.rect.center);

        var edgeParent = helper._edgeParent;
        bool onEdge = edgeParent != null && iconRT.parent != null && iconRT.parent.Pointer == edgeParent.Pointer;
        Vector2 iconHalf = GetIconHalf(label, iconRT, onEdge);

        Vector2 above = iconCenter + new Vector2(0f, iconHalf.y + gap + labelHalf.y);
        if (!TryGetMinimapCircle(helper, edgeParent, onEdge, iconCenter, out Vector2 center, out float radius))
        {
            label.RectTransform.position = above;
            return;
        }
        float buffer = InsideBuffer * unit;

        // Inside: above the icon (the game shows POI counters below icons).
        Placement placement;
        if (!onEdge && IsInside(iconCenter, iconHalf, center, radius - buffer) && IsInside(above, labelHalf, center, radius - buffer))
            placement = Placement.Inside;
        else
            placement = EdgePlacement(label.Placement, center - iconCenter);
        label.Placement = placement;

        label.RectTransform.position = placement switch
        {
            Placement.Left => iconCenter + new Vector2(-(iconHalf.x + gap + labelHalf.x), 0f),
            Placement.Right => iconCenter + new Vector2(iconHalf.x + gap + labelHalf.x, 0f),
            Placement.EdgeBelow => iconCenter + new Vector2(0f, -(iconHalf.y + gap + labelHalf.y)),
            _ => above,
        };
    }

    /// <summary>
    /// Visible minimap circle in world space: the minimap mask image. The center passed to RefreshEdgeIcons is not the
    /// visual center (the player isn't always centered), so it is only a fallback.
    /// </summary>
    private static bool TryGetMinimapCircle(WorldMapIconHelper helper, RectTransform edgeParent,
        bool onEdge, Vector2 iconCenter, out Vector2 center, out float radius)
    {
        var mask = GetMaskRect(helper);
        if (mask != null)
        {
            center = mask.TransformPoint(mask.rect.center);
            // Edge icons sit exactly on this circle (verified in game).
            radius = Mathf.Min(mask.rect.width, mask.rect.height) * 0.5f * Mathf.Abs(mask.lossyScale.x);
            return radius > 0f;
        }

        center = default;
        radius = 0f;
        if (!_hasEdgeCenter || edgeParent == null)
            return false;
        center = edgeParent.TransformPoint(new Vector3(_edgeCenter.x, _edgeCenter.y, 0f));
        if (onEdge)
            _clampRadiusWorld = (iconCenter - center).magnitude;
        radius = _clampRadiusWorld > 0f
            ? _clampRadiusWorld
            : _edgeRadius * Mathf.Abs(edgeParent.lossyScale.x) * FallbackClampFactor;
        return radius > 0f;
    }

    private static RectTransform _maskRect;
    private static bool _maskSearched;
    private static bool _maskMissingLogged;

    private static RectTransform GetMaskRect(WorldMapIconHelper helper)
    {
        if (_maskRect != null)
            return _maskRect;
        if (_maskSearched && Time.frameCount % 300 != 0) // retry rarely if not found
            return null;
        _maskSearched = true;

        var controller = helper.GetComponent<MinimapUIController>() ?? helper.GetComponentInParent<MinimapUIController>();
        var image = controller != null ? controller._maskImage : null;
        _maskRect = image != null ? image.rectTransform : null;
        if (_maskRect != null)
            Plugin.Logger.LogInfo($"Minimap mask: '{_maskRect.name}' size={_maskRect.rect.size} scale={_maskRect.lossyScale.x:F2}");
        else if (!_maskMissingLogged)
        {
            _maskMissingLogged = true;
            Plugin.Logger.LogWarning("Minimap mask not found, falling back to the edge icon circle");
        }
        return _maskRect;
    }

    /// <summary>
    /// Side of an icon at the minimap border that faces the center: left/right for icons on the left/right part of the
    /// circle, below/above for icons at the top/bottom. Hysteresis keeps the previous placement near the 45° boundaries
    /// so the label doesn't flicker.
    /// </summary>
    private static Placement EdgePlacement(Placement previous, Vector2 toCenter)
    {
        float ax = Mathf.Abs(toCenter.x), ay = Mathf.Abs(toCenter.y);
        bool wasVertical = previous is Placement.Above or Placement.EdgeBelow;
        bool wasHorizontal = previous is Placement.Left or Placement.Right;

        bool vertical;
        if (wasVertical)
            vertical = ax <= ay * PlacementHysteresis;
        else if (wasHorizontal)
            vertical = ay > ax * PlacementHysteresis;
        else
            vertical = ay > ax;

        if (vertical)
            return toCenter.y < 0f ? Placement.EdgeBelow : Placement.Above;
        return toCenter.x < 0f ? Placement.Left : Placement.Right;
    }

    /// <summary>True if the rectangle (center, half extents) lies completely inside the circle.</summary>
    private static bool IsInside(Vector2 rectCenter, Vector2 half, Vector2 circleCenter, float radius)
    {
        Vector2 d = rectCenter - circleCenter;
        float fx = Mathf.Abs(d.x) + half.x, fy = Mathf.Abs(d.y) + half.y; // farthest corner
        return radius > 0f && fx * fx + fy * fy <= radius * radius;
    }

    /// <summary>
    /// Half extents (world units) of the visible icon images, as the maximum seen so far, so the pulsing sprite
    /// animation doesn't move the label. The icon RectTransform can be much larger than the sprite.
    /// </summary>
    private static Vector2 GetIconHalf(Label label, RectTransform iconRT, bool onEdge)
    {
        var min = new Vector2(float.MaxValue, float.MaxValue);
        var max = new Vector2(float.MinValue, float.MinValue);
        bool any = false;
        foreach (var image in iconRT.GetComponentsInChildren<Image>(false))
        {
            if (image == null || !image.enabled || image.sprite == null || image.color.a <= 0.01f)
                continue;
            AddWorldCorners(image.rectTransform, ref min, ref max);
            any = true;
        }
        if (!any)
            AddWorldCorners(iconRT, ref min, ref max);

        Vector2 half = (max - min) * 0.5f;
        ref Vector2 stored = ref onEdge ? ref label.MaxIconHalfEdge : ref label.MaxIconHalfInside;
        stored = Vector2.Max(stored, half);
        return stored;
    }

    private static void AddWorldCorners(RectTransform rt, ref Vector2 min, ref Vector2 max)
    {
        rt.GetWorldCorners(Corners);
        for (int i = 0; i < 4; i++)
        {
            Vector2 p = Corners[i];
            min = Vector2.Min(min, p);
            max = Vector2.Max(max, p);
        }
    }

    private static Label GetOrCreateLabel(GameObject icon, WorldMapIconHelper helper)
    {
        if (Labels.TryGetValue(icon.Pointer, out var label) && label.GameObject != null)
            return label;

        var go = new GameObject(LabelName);
        go.layer = icon.layer;
        var rt = go.AddComponent<RectTransform>();
        rt.SetParent(icon.transform, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(80f, 24f);

        var text = go.AddComponent<TextMeshProUGUI>();
        var font = GetFont(helper);
        if (font != null)
            text.font = font;
        var material = GetLabelMaterial(text);
        if (material != null)
            text.fontSharedMaterial = material;
        text.fontSize = Plugin.FontSize.Value;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.enableWordWrapping = false;
        text.overflowMode = TextOverflowModes.Overflow;
        text.raycastTarget = false;
        text.color = Color.white;

        label = new Label { GameObject = go, RectTransform = rt, Text = text };
        Labels[icon.Pointer] = label;
        return label;
    }

    /// <summary>
    /// One material shared by all labels (outline + face dilate) to keep memory usage low.
    /// </summary>
    private static Material GetLabelMaterial(TextMeshProUGUI text)
    {
        if (_labelMaterial != null)
            return _labelMaterial;
        var source = text.fontSharedMaterial;
        if (source == null)
            return null;

        _labelMaterial = new Material(source) { name = LabelName + "Material" };
        _labelMaterial.hideFlags = HideFlags.DontUnloadUnusedAsset;
        // TMP outlines grow into the glyph; dilate the face so the white stays readable.
        _labelMaterial.SetFloat(Shader.PropertyToID("_OutlineWidth"), 0.15f);
        _labelMaterial.SetColor(Shader.PropertyToID("_OutlineColor"), new Color32(0, 0, 0, 220));
        _labelMaterial.SetFloat(Shader.PropertyToID("_FaceDilate"), 0.2f);
        return _labelMaterial;
    }

    /// <summary>Uses the font of an existing text in the minimap UI so the label matches the game's look.</summary>
    private static TMP_FontAsset GetFont(WorldMapIconHelper helper)
    {
        if (_font != null)
            return _font;
        var existing = helper.GetComponentInChildren<TextMeshProUGUI>(true);
        _font = existing != null ? existing.font : TMP_Settings.defaultFontAsset;
        Plugin.Logger.LogInfo($"Label font: {(_font != null ? _font.name : "none")}");
        return _font;
    }

    private static void RemoveDestroyedLabels()
    {
        foreach (var pair in Labels)
        {
            if (pair.Value.GameObject == null)
                StaleLabels.Add(pair.Key);
        }
        foreach (var key in StaleLabels)
            Labels.Remove(key);
        StaleLabels.Clear();
    }
}
