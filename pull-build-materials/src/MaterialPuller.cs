using System.Collections.Generic;
using Il2CppInterop.Runtime.InteropTypes;
using RobotoGames.BuildingMode;
using RobotoGames.Generated.Serialization;
using RobotoGames.Parity;
using StormforgeMods.Shared;
using UnityEngine;

namespace PullBuildMaterials;

/// <summary>
/// Moves the materials of the selected building piece from the storage the game builds from (the non-inventory
/// containers of ClientTPPBuildingModeManager.ItemContainerToDebit) into the player inventory.
/// Every move is a normal SplitStackAmountMessage to the server, the same request the game sends when a split stack is
/// dropped into another container, so the server validates it as usual. Moves are sent one at a time: the next one is
/// planned only after the inventory or the source stack changed, so slot choices never rest on stale client state.
/// </summary>
internal static class MaterialPuller
{
    private const float ReplyTimeoutSeconds = 2f;
    private const int MaxTransfers = 200;

    private sealed class Target
    {
        public Ingredient Ingredient;
        public uint Wanted;
        public uint StartCount;
        public bool NoSource;
    }

    private sealed class Job
    {
        public ClientTPPBuildingModeManager Manager;
        public MultiItemContainer Storage;
        public SingleItemContainer Inventory;
        public List<Target> Targets;
        public int Transfers;

        // Pending transfer
        public bool Waiting;
        public float Deadline;
        public Target PendingTarget;
        public uint PendingInventoryCount;
        public SingleItemContainer PendingSource;
        public uint PendingSourceSlot;
        public uint PendingSourceCount;
    }

    private static Job _job;

    public static void Start(ClientTPPBuildingModeManager manager, Il2CppSystem.Guid prefabID, int multiplier)
    {
        if (_job != null)
        {
            Diag("Pull already running, request ignored");
            return;
        }

        if (IsEmpty(prefabID))
        {
            Toast(manager, Localization.Current.NoPieceSelected);
            return;
        }

        if (!manager._prefabDataManager.TryGetExpandedPrefabData(prefabID, out var prefabData) || prefabData == null
            || !manager._recipeManager.TryGetBuildableBuildRequirementInfo(prefabData, out _, out var costs, out _)
            || costs == null || costs.Count == 0)
        {
            Diag($"No build costs for prefab {prefabID}");
            Toast(manager, Localization.Current.NoMaterialsNeeded);
            return;
        }

        var storage = manager.ItemContainerToDebit?.TryCast<MultiItemContainer>();
        var inventory = FindPlayerInventory(manager, storage);
        if (inventory == null)
        {
            Plugin.Logger.LogWarning("Player inventory not found");
            return;
        }

        if (storage == null)
        {
            Diag($"ItemContainerToDebit is not a MultiItemContainer: {manager.ItemContainerToDebit?.GetType().Name ?? "null"}");
            Toast(manager, Localization.Current.NoStorage);
            return;
        }

        var targets = new List<Target>();
        for (int i = 0; i < costs.Count; i++)
        {
            var ingredient = costs[i];
            if (ingredient == null || ingredient.count == 0)
                continue;

            // Every pull adds a full set on top of what the inventory already holds, so pulling again pulls again.
            uint have = inventory.GetItemCount(ingredient);
            uint add = (uint)(ingredient.count * multiplier);
            targets.Add(new Target { Ingredient = ingredient, Wanted = have + add, StartCount = have });
            Diag($"Cost: {ingredient.itemPrefabID} x{ingredient.count}, pull {add}, have {have}");
        }

        Diag($"Pull for prefab {prefabID} x{multiplier}: {storage._itemContainers.Count} containers in storage");
        _job = new Job { Manager = manager, Storage = storage, Inventory = inventory, Targets = targets };
    }

    public static void Abort() => _job = null;

    public static void Tick()
    {
        var job = _job;
        if (job == null)
            return;

        if (IsDead(job.Manager) || IsDead(job.Inventory) || IsDead(job.Storage))
        {
            _job = null;
            return;
        }

        if (job.Waiting)
        {
            if (!PendingTransferApplied(job))
            {
                if (Time.realtimeSinceStartup > job.Deadline)
                {
                    Plugin.Logger.LogWarning("Transfer not confirmed by the server in time, pull stopped");
                    Finish(job, Localization.Current.TransferRejected);
                }
                return;
            }
            job.Waiting = false;
        }

        if (job.Transfers >= MaxTransfers)
        {
            Plugin.Logger.LogWarning($"Stopped after {MaxTransfers} transfers");
            Finish(job, null);
            return;
        }

        foreach (var target in job.Targets)
        {
            if (target.NoSource)
                continue;

            uint have = job.Inventory.GetItemCount(target.Ingredient);
            if (have >= target.Wanted)
                continue;

            switch (TrySendTransfer(job, target, target.Wanted - have))
            {
                case TransferResult.Sent:
                    return;
                case TransferResult.NoSource:
                    target.NoSource = true;
                    continue;
                case TransferResult.InventoryFull:
                    Finish(job, Localization.Current.InventoryFull);
                    return;
            }
        }

        Finish(job, null);
    }

    private enum TransferResult { Sent, NoSource, InventoryFull }

    private static TransferResult TrySendTransfer(Job job, Target target, uint missing)
    {
        var containers = job.Storage._itemContainers;
        bool anySource = false;
        for (int c = 0; c < containers.Count; c++)
        {
            var source = containers[c];
            if (source == null || source.Pointer == job.Inventory.Pointer || source.objectID.Equals(job.Inventory.objectID))
                continue;

            uint size = source.Size;
            for (uint slot = 0; slot < size; slot++)
            {
                var item = source.GetItemAtSlot(slot);
                if (item == null || item.Count == 0 || !source.ItemMatchesIngredient(item, target.Ingredient))
                    continue;

                anySource = true;
                uint amount = System.Math.Min(missing, item.Count);
                if (!TryFindDestinationSlot(job.Inventory, source, slot, item, ref amount, out uint destinationSlot))
                    continue;

                var message = new SplitStackAmountMessage
                {
                    objectID = job.Inventory.objectID,
                    sourceObjectID = source.objectID,
                    sourceSlot = slot,
                    splitCount = amount,
                    destinationSlot = destinationSlot,
                    expectedPrefabID = item.PrefabID,
                    expectedSourceCount = item.Count,
                };
                job.Manager._networkMessageManager.SendReliableMessage(message);
                Diag($"Sent: {amount}x {item.PrefabID} from {source.objectID} slot {slot} (stack {item.Count}) "
                    + $"to inventory slot {destinationSlot}");

                job.Transfers++;
                job.Waiting = true;
                job.Deadline = Time.realtimeSinceStartup + ReplyTimeoutSeconds;
                job.PendingTarget = target;
                job.PendingInventoryCount = job.Inventory.GetItemCount(target.Ingredient);
                job.PendingSource = source;
                job.PendingSourceSlot = slot;
                job.PendingSourceCount = item.Count;
                return TransferResult.Sent;
            }
        }

        if (anySource)
            return TransferResult.InventoryFull;

        Diag($"No source left for {target.Ingredient.itemPrefabID}");
        return TransferResult.NoSource;
    }

    /// <summary>
    /// Prefers a partial stack of the same item, then an empty slot outside the hotbar, then an empty hotbar slot.
    /// Lowers amount to what fits into the chosen slot. Every candidate is checked with the game's own CanSplitStackAmount.
    /// </summary>
    private static bool TryFindDestinationSlot(SingleItemContainer inventory, SingleItemContainer source, uint sourceSlot,
        Item item, ref uint amount, out uint destinationSlot)
    {
        uint size = inventory.Size;
        uint hotbar = inventory.HotbarSlotCount;
        uint firstEmpty = uint.MaxValue, firstEmptyHotbar = uint.MaxValue;

        for (uint slot = 0; slot < size; slot++)
        {
            var existing = inventory.GetItemAtSlot(slot);
            if (existing == null || existing.Count == 0)
            {
                if (slot >= hotbar && firstEmpty == uint.MaxValue)
                    firstEmpty = slot;
                else if (slot < hotbar && firstEmptyHotbar == uint.MaxValue)
                    firstEmptyHotbar = slot;
                continue;
            }

            if (!existing.PrefabID.Equals(item.PrefabID) || existing.Count >= existing.MaxStack)
                continue;

            uint fits = System.Math.Min(amount, existing.MaxStack - existing.Count);
            if (inventory.CanSplitStackAmount(source, sourceSlot, fits, slot, item.PrefabID, item.Count))
            {
                amount = fits;
                destinationSlot = slot;
                return true;
            }
        }

        foreach (uint slot in new[] { firstEmpty, firstEmptyHotbar })
        {
            if (slot == uint.MaxValue)
                continue;

            uint fits = item.MaxStack > 0 ? System.Math.Min(amount, item.MaxStack) : amount;
            if (inventory.CanSplitStackAmount(source, sourceSlot, fits, slot, item.PrefabID, item.Count))
            {
                amount = fits;
                destinationSlot = slot;
                return true;
            }
        }

        destinationSlot = 0;
        return false;
    }

    private static bool PendingTransferApplied(Job job)
    {
        if (job.Inventory.GetItemCount(job.PendingTarget.Ingredient) != job.PendingInventoryCount)
            return true;

        var item = IsDead(job.PendingSource) ? null : job.PendingSource.GetItemAtSlot(job.PendingSourceSlot);
        return (item?.Count ?? 0) != job.PendingSourceCount;
    }

    private static void Finish(Job job, string error)
    {
        _job = null;

        uint pulled = 0, short_ = 0;
        foreach (var target in job.Targets)
        {
            uint now = job.Inventory.GetItemCount(target.Ingredient);
            if (now > target.StartCount)
                pulled += now - target.StartCount;
            if (now < target.Wanted)
                short_ += target.Wanted - now;
        }

        Diag($"Pull finished: {pulled} pulled, {short_} missing, {job.Transfers} transfers, error: {error ?? "none"}");

        var texts = Localization.Current;
        string text = pulled > 0 ? string.Format(texts.Pulled, pulled) : texts.NothingPulled;
        if (error != null)
            text += $" ({error})";
        else if (short_ > 0)
            text += $" ({string.Format(texts.Missing, short_)})";
        Toast(job.Manager, text);
    }

    /// <summary>
    /// The inventory of the local avatar. ParityGameObject.GetComponent{T} returns null under Il2CppInterop, so the
    /// component list is scanned.
    /// </summary>
    private static SingleItemContainer FindPlayerInventory(ClientTPPBuildingModeManager manager, MultiItemContainer storage)
    {
        if (!manager._playerManager.TryGetLocalPlayerAvatar(out var avatar) || avatar == null)
            return null;

        var component = ParityComponents.Find<SharedItemContainerComponent>(avatar,
            c => c.IsPlayerInventory() && c.ItemContainer != null);
        if (component != null)
            return component.ItemContainer;

        // Fallback: the storage container that belongs to the avatar
        var containers = storage?._itemContainers;
        if (containers != null)
        {
            for (int i = 0; i < containers.Count; i++)
            {
                if (containers[i] != null && containers[i].objectID.Equals(avatar.objectID))
                    return containers[i];
            }
        }
        return null;
    }

    private static bool IsEmpty(Il2CppSystem.Guid id) => id.Equals(Il2CppSystem.Guid.Empty);

    private static bool IsDead(Il2CppObjectBase obj) => obj == null || obj.WasCollected;

    private static void Toast(ClientTPPBuildingModeManager manager, string text)
    {
        if (Plugin.ShowToasts.Value)
            Toasts.Show(manager._toastManager, text, Plugin.Logger);
    }

    private static void Diag(string message)
    {
        if (Plugin.DiagnosticLogging.Value)
            Plugin.Logger.LogInfo(message);
    }
}
