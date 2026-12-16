using System;
using LastStand.Core.Math;
using LastStand.Core.Random;

namespace LastStand.Core.Combat
{
    /// <summary>Slot index: 0 and 1 are primaries, 2 is the secondary (REQ-CMB-03).</summary>
    public static class LoadoutSlots
    {
        public const int Primary1 = 0;
        public const int Primary2 = 1;
        public const int Secondary = 2;
        public const int Count = 3;
    }

    /// <summary>
    /// Two primary slots and one secondary slot, the active weapon and the switch delay.
    /// Switching cancels a reload in progress (its progress is lost).
    /// </summary>
    public sealed class Loadout
    {
        private readonly WeaponState[] _slots = new WeaponState[LoadoutSlots.Count];

        public float SwitchDuration { get; set; }
        public int ActiveSlot { get; private set; } = -1;
        public float SwitchRemaining { get; private set; }
        public bool IsSwitching => SwitchRemaining > 0f;
        public WeaponState Active => ActiveSlot >= 0 ? _slots[ActiveSlot] : null;

        /// <summary>(fromSlot, toSlot). fromSlot is -1 when nothing was held.</summary>
        public event Action<int, int> Switched;

        public Loadout(float switchDuration = 0.25f)
        {
            SwitchDuration = switchDuration;
        }

        public WeaponState Get(int slot) => _slots[slot];

        /// <summary>
        /// Puts a weapon into a slot, replacing what was there. Primaries only go into primary slots and
        /// the secondary only into the secondary slot. Returns the replaced weapon (or null).
        /// </summary>
        public WeaponState Equip(int slot, WeaponDefinition definition)
        {
            if (slot < 0 || slot >= LoadoutSlots.Count) throw new ArgumentOutOfRangeException(nameof(slot));
            if (definition == null) throw new ArgumentNullException(nameof(definition));
            bool slotIsSecondary = slot == LoadoutSlots.Secondary;
            if (slotIsSecondary != (definition.SlotType == WeaponSlotType.Secondary))
                throw new ArgumentException($"{definition.Id} ({definition.SlotType}) cannot go in slot {slot}");

            WeaponState old = _slots[slot];
            _slots[slot] = new WeaponState(definition);
            if (ActiveSlot < 0)
            {
                ActiveSlot = slot;
                Switched?.Invoke(-1, slot);
            }
            else if (ActiveSlot == slot)
            {
                // Replacing the held weapon counts as drawing the new one.
                SwitchRemaining = SwitchDuration;
                Switched?.Invoke(slot, slot);
            }
            return old;
        }

        public void Tick(float dt)
        {
            if (SwitchRemaining > 0f) SwitchRemaining = MathF.Max(0f, SwitchRemaining - dt);
            for (int i = 0; i < _slots.Length; i++)
            {
                // Only the held weapon reloads or cools down; holstered weapons keep their state.
                if (i == ActiveSlot) _slots[i]?.Tick(dt);
            }
        }

        public bool SwitchTo(int slot)
        {
            if (slot < 0 || slot >= LoadoutSlots.Count) return false;
            if (_slots[slot] == null || slot == ActiveSlot) return false;
            int from = ActiveSlot;
            Active?.CancelReload();
            ActiveSlot = slot;
            SwitchRemaining = SwitchDuration;
            Switched?.Invoke(from, slot);
            return true;
        }

        /// <summary>Cycles to the next (direction 1) or previous (-1) occupied slot.</summary>
        public bool Cycle(int direction)
        {
            if (ActiveSlot < 0) return false;
            int step = direction >= 0 ? 1 : -1;
            for (int i = 1; i < LoadoutSlots.Count; i++)
            {
                int candidate = ((ActiveSlot + step * i) % LoadoutSlots.Count + LoadoutSlots.Count) % LoadoutSlots.Count;
                if (_slots[candidate] != null) return SwitchTo(candidate);
            }
            return false;
        }

        /// <summary>Fires the held weapon, unless nothing is held or a switch is still in progress.</summary>
        public FireResult TryFire(bool triggerHeld, bool triggerPressedThisFrame, Float2 aim, Rng rng, Float2[] pelletDirections, out int pelletCount)
        {
            pelletCount = 0;
            if (Active == null) return FireResult.Empty;
            if (IsSwitching) return (triggerHeld || triggerPressedThisFrame) ? FireResult.Switching : FireResult.NotTriggered;
            return Active.TryFire(triggerHeld, triggerPressedThisFrame, aim, rng, pelletDirections, out pelletCount);
        }

        public bool TryReload() => !IsSwitching && Active != null && Active.TryStartReload();

        public void RefillAll()
        {
            foreach (WeaponState w in _slots) w?.RefillAll();
        }
    }
}
