using System;
using LastStand.Core.Math;
using LastStand.Core.Random;

namespace LastStand.Core.Combat
{
    public enum FireResult
    {
        Fired,
        NotTriggered,       // semi-auto trigger held but not newly pressed
        Cooldown,
        Reloading,
        Switching,
        EmptyStartedReload, // magazine empty, reload began automatically
        Empty,              // magazine and reserve both empty (dry fire)
    }

    /// <summary>
    /// One weapon in the player's hands: magazine, reserve, cooldown and reload timer (AC-M1-03).
    /// Stats are read from the definition every time, so a live data change applies at once.
    /// </summary>
    public sealed class WeaponState
    {
        public WeaponDefinition Definition { get; }
        public WeaponStats Stats => Definition.Stats;
        public int AmmoInMagazine { get; private set; }
        public int Reserve { get; private set; }
        public bool IsReloading { get; private set; }
        public float ReloadRemaining { get; private set; }
        public float CooldownRemaining { get; private set; }

        public bool HasUnlimitedReserve => Stats.UnlimitedReserve;
        public bool IsCompletelyEmpty => AmmoInMagazine == 0 && !HasUnlimitedReserve && Reserve == 0;
        public float ReloadProgress => IsReloading && Stats.ReloadTime > 0f ? 1f - ReloadRemaining / Stats.ReloadTime : 0f;

        public event Action ReloadStarted;
        public event Action ReloadFinished;

        public WeaponState(WeaponDefinition definition)
        {
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));
            AmmoInMagazine = Stats.MagazineSize;
            Reserve = Stats.UnlimitedReserve ? 0 : Stats.ReserveMax;
        }

        public void Tick(float dt)
        {
            if (CooldownRemaining > 0f) CooldownRemaining = MathF.Max(0f, CooldownRemaining - dt);
            if (IsReloading)
            {
                ReloadRemaining -= dt;
                if (ReloadRemaining <= 0f) CompleteReload();
            }
        }

        public bool CanReload =>
            !IsReloading &&
            AmmoInMagazine < Stats.MagazineSize &&
            (HasUnlimitedReserve || Reserve > 0);

        public bool TryStartReload()
        {
            if (!CanReload) return false;
            IsReloading = true;
            ReloadRemaining = Stats.ReloadTime;
            ReloadStarted?.Invoke();
            if (ReloadRemaining <= 0f) CompleteReload();
            return true;
        }

        /// <summary>Cancels a reload in progress. Progress is lost; the magazine is unchanged.</summary>
        public void CancelReload()
        {
            IsReloading = false;
            ReloadRemaining = 0f;
        }

        private void CompleteReload()
        {
            int needed = Stats.MagazineSize - AmmoInMagazine;
            int moved = HasUnlimitedReserve ? needed : System.Math.Min(needed, Reserve);
            AmmoInMagazine += moved;
            if (!HasUnlimitedReserve) Reserve -= moved;
            IsReloading = false;
            ReloadRemaining = 0f;
            ReloadFinished?.Invoke();
        }

        /// <summary>
        /// Attempts one trigger action. On success fills <paramref name="pelletDirections"/> (length >= Pellets)
        /// with unit directions and returns <see cref="FireResult.Fired"/>.
        /// </summary>
        public FireResult TryFire(bool triggerHeld, bool triggerPressedThisFrame, Float2 aim, Rng rng, Float2[] pelletDirections, out int pelletCount)
        {
            pelletCount = 0;
            if (!triggerHeld && !triggerPressedThisFrame) return FireResult.NotTriggered;
            if (Stats.FireMode == FireMode.SemiAuto && !triggerPressedThisFrame) return FireResult.NotTriggered;
            if (IsReloading) return FireResult.Reloading;
            if (CooldownRemaining > 0f) return FireResult.Cooldown;
            if (AmmoInMagazine <= 0)
            {
                return TryStartReload() ? FireResult.EmptyStartedReload : FireResult.Empty;
            }
            if (pelletDirections == null || pelletDirections.Length < Stats.Pellets)
                throw new ArgumentException("pelletDirections buffer too small", nameof(pelletDirections));

            AmmoInMagazine--;
            CooldownRemaining = Stats.FireInterval;

            Float2 baseDir = aim.Normalized;
            if (baseDir.SqrMagnitude == 0f) baseDir = Float2.Right;
            float half = Stats.SpreadDegrees * 0.5f * (MathF.PI / 180f);
            for (int i = 0; i < Stats.Pellets; i++)
            {
                float angle = half > 0f ? rng.Range(-half, half) : 0f;
                pelletDirections[i] = baseDir.Rotate(angle);
            }
            pelletCount = Stats.Pellets;
            return FireResult.Fired;
        }

        /// <summary>Adds reserve ammo up to ReserveMax (stations, pickups, debug). Returns amount added.</summary>
        public int AddReserve(int amount)
        {
            if (HasUnlimitedReserve || amount <= 0) return 0;
            int added = System.Math.Min(amount, Stats.ReserveMax - Reserve);
            if (added < 0) added = 0;
            Reserve += added;
            return added;
        }

        public void RefillAll()
        {
            CancelReload();
            AmmoInMagazine = Stats.MagazineSize;
            if (!HasUnlimitedReserve) Reserve = Stats.ReserveMax;
        }
    }
}
