using System;
using System.Text;
using HarmonyLib;
using RobotoGames.Generated.Serialization;
using RobotoGames.Parity;
using RobotoGames.Parity.RefiningMachine;
using TMPro;
using UnityEngine;

namespace AdvancedStationTimers;

/// <summary>
/// Appends total remaining times to the refining station dialog (e.g. smelter):
/// - processing: time of the current item plus all queued input items,
/// - fuel: burn time of the fuel currently burning plus all loaded fuel items.
/// Hooked into RefiningMachineUIDialogController.Update, which refreshes the game's remaining time texts.
/// The totals are shown in their own rows below the game's time displays (see TotalRows).
/// Read-only: never touches game state.
/// </summary>
[HarmonyPatch(typeof(RefiningMachineUIDialogController), nameof(RefiningMachineUIDialogController.Update))]
internal static class RefineryTotals
{
    private const int MaxErrorLogs = 10;
    private const float DiagnosticInterval = 2f;

    private static int _errorCount;
    private static float _nextDiagnosticTime;

    [HarmonyPostfix]
    private static void Postfix(RefiningMachineUIDialogController __instance)
    {
        try
        {
            Apply(__instance);
        }
        catch (Exception e)
        {
            _errorCount++;

            if (_errorCount < MaxErrorLogs)
                Plugin.Logger.LogError($"Failed to update refining station totals: {e}");
            else if (_errorCount == MaxErrorLogs)
                Plugin.Logger.LogError($"Failed to update refining station totals: {e} (further errors will be suppressed)");
        }
    }

    private static void Apply(RefiningMachineUIDialogController dialog)
    {
        var machine = dialog._refiningMachineComponent;
        if (machine == null)
            return;

        var data = machine.data?.refiningMachineComponent;
        var processingTotalMS = GetProcessingTotalMS(machine, data);
        var fuelTotalMS = GetFuelTotalMS(machine, data);

        if (Plugin.DiagnosticLogging.Value && Time.unscaledTime >= _nextDiagnosticTime)
        {
            _nextDiagnosticTime = Time.unscaledTime + DiagnosticInterval;
            LogDiagnostics(dialog, machine, data, processingTotalMS, fuelTotalMS);
        }

        var enabled = Plugin.Enabled.Value;
        var processingMS = enabled && Plugin.ShowProcessingTotal.Value ? processingTotalMS : 0L;

        foreach (var panel in new[] { dialog.withFuelPanel, dialog.withoutFuelPanel })
        {
            if (panel != null)
                TotalRows.Set(panel.currentTaskTimeRemainingContainer, panel.currentTaskTimeRemainingText, processingMS, null);
        }

        var requiresFuel = data != null && data.requiresFuel;
        var fuelMS = enabled && Plugin.ShowFuelTotal.Value && requiresFuel ? fuelTotalMS : 0L;
        var lowFuel = Plugin.WarnLowFuel.Value && fuelTotalMS < processingTotalMS;

        TotalRows.Set(dialog.fuelTimeRemainingContainer, dialog.fuelTimeRemainingText, fuelMS,
            lowFuel ? Plugin.LowFuelColor.Value : null);
    }

    /// <summary>
    /// Remaining time of the current item plus the time of all complete jobs that the queued input items allow.
    /// The input of the current job stays in the input container until the job is finished (verified in game),
    /// so it is subtracted from its stack here. (Fuel is different: the burning item is already taken out.)
    /// </summary>
    private static long GetProcessingTotalMS(SharedRefiningMachineComponent machine, RefiningMachineComponentData data)
    {
        var totalMS = Math.Max(0L, machine.CraftingTimeLeftMS);
        var inputs = machine.Inputs;
        var recipeManager = machine._recipeManager;

        if (data == null || inputs == null || recipeManager == null)
            return totalMS;

        var timeFactor = GetTimeFactor(machine, data);
        var currentJob = machine.CraftingTimeLeftMS > 0 ? machine.CurrentJobData?.input : null;
        var currentJobInputLeft = currentJob != null ? currentJob.count : 0u;

        foreach (var entry in inputs.ItemSlotsLookup)
        {
            var item = entry.Value;
            if (item == null || item.Count == 0)
                continue;

            if (!recipeManager.TryGetRefiningRecipe(data.capability, item.PrefabID, out _, out var recipe) || recipe == null)
                continue;

            var count = item.Count;
            if (currentJobInputLeft > 0 && item.PrefabID == currentJob.itemPrefabID)
            {
                var taken = Math.Min(count, currentJobInputLeft);
                count -= taken;
                currentJobInputLeft -= taken;
            }

            var perJob = Math.Max(1u, recipe.input?.count ?? 1u);
            var jobs = count / perJob;
            totalMS += (long)(jobs * recipe.craftingTimeMS * timeFactor);
        }

        return totalMS;
    }

    /// <summary>
    /// Factor from recipe time to actual time. Derived from the current job when possible, so every speed bonus the
    /// game applies is included; otherwise the station's speed multiplier.
    /// </summary>
    private static double GetTimeFactor(SharedRefiningMachineComponent machine, RefiningMachineComponentData data)
    {
        var current = machine.CurrentJobData;
        if (current != null && current.craftingTimeMS > 0 && machine.CurrentJobCraftingTimeMS > 0)
            return (double)machine.CurrentJobCraftingTimeMS / current.craftingTimeMS;

        return data.speedMult > 0f ? 1.0 / data.speedMult : 1.0;
    }

    /// <summary>Burn time of the fuel currently burning plus the burn time of all loaded fuel items.</summary>
    private static long GetFuelTotalMS(SharedRefiningMachineComponent machine, RefiningMachineComponentData data)
    {
        var totalMS = Math.Max(0L, machine.FuelTimeLeftMS);
        var fuel = machine.Fuel;
        if (fuel == null)
            return totalMS;

        var usesBattery = data != null && data.usesBatteryFuel;
        foreach (var entry in fuel.ItemSlotsLookup)
        {
            var item = entry.Value;
            if (item == null || item.Count == 0)
                continue;

            if (usesBattery)
                totalMS += Math.Max(0L, machine.GetFuelTimeLeft(item));
            else
                totalMS += (long)item.Count * (item.ItemData?.fuelData?.fuelTimeMS ?? 0u);
        }

        return totalMS;
    }

    private static void LogDiagnostics(RefiningMachineUIDialogController dialog, ClientRefiningMachineComponent machine,
        RefiningMachineComponentData data, long processingTotalMS, long fuelTotalMS)
    {
        var sb = new StringBuilder();
        sb.Append($"[Diag] craftingLeft={machine.CraftingTimeLeftMS} currentJobTime={machine.CurrentJobCraftingTimeMS}");
        sb.Append($" progress={machine.CurrentJobProgress:F3} currentRecipeTime={machine.CurrentJobData?.craftingTimeMS}");
        sb.Append($" currentRecipeInput={machine.CurrentJobData?.input?.count} fuelLeft={machine.FuelTimeLeftMS}");
        sb.Append($" maxFuel={machine.LocalMaxFuelTimeMS} lastUpdate={machine._lastUpdateTimeMS}");

        if (data != null)
        {
            sb.Append($" speedMult={data.speedMult} capability={data.capability} requiresFuel={data.requiresFuel}");
            sb.Append($" battery={data.usesBatteryFuel} batteryDraw={data.batteryFuelDrawMS}");
        }

        sb.Append($" totals: processing={processingTotalMS} fuel={fuelTotalMS}");

        if (machine.Inputs != null)
        {
            foreach (var entry in machine.Inputs.ItemSlotsLookup)
            {
                var item = entry.Value;
                if (item == null)
                    continue;

                sb.Append($"\n  input slot {entry.Key}: {item.PrefabID} x{item.Count}");
                if (data != null && machine._recipeManager != null &&
                    machine._recipeManager.TryGetRefiningRecipe(data.capability, item.PrefabID, out _, out var recipe) &&
                    recipe != null)
                    sb.Append($" recipe: {recipe.input?.count} in -> {recipe.output?.count} out, {recipe.craftingTimeMS} ms");
                else
                    sb.Append(" (no recipe)");
            }
        }

        if (machine.Fuel != null)
        {
            foreach (var entry in machine.Fuel.ItemSlotsLookup)
            {
                var item = entry.Value;
                if (item == null)
                    continue;

                sb.Append($"\n  fuel slot {entry.Key}: {item.PrefabID} x{item.Count} fuelTime={item.ItemData?.fuelData?.fuelTimeMS}");
                sb.Append($" getFuelTimeLeft={machine.GetFuelTimeLeft(item)}");
            }
        }

        sb.Append($"\n  texts: withFuel=\"{dialog.withFuelPanel?.currentTaskTimeRemainingText?.text}\"");
        sb.Append($" (active={dialog.withFuelPanel?.gameObject.activeInHierarchy})");
        sb.Append($" withoutFuel=\"{dialog.withoutFuelPanel?.currentTaskTimeRemainingText?.text}\"");
        sb.Append($" (active={dialog.withoutFuelPanel?.gameObject.activeInHierarchy})");
        sb.Append($" fuel=\"{dialog.fuelTimeRemainingText?.text}\"");

        Plugin.Logger.LogInfo(sb.ToString());
    }
}
