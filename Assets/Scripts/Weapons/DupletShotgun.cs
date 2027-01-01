using UnityEngine;
using MetroS25.Core;

namespace MetroS25.Weapons
{
    /// <summary>
    /// Double-barrel shotgun ("Duplet" / "Дуплет") with Single-Barrel and Double-Barrel volley modes.
    /// </summary>
    public sealed class DupletShotgun : WeaponBase
    {
        [Header("Duplet Settings")]
        [SerializeField] private int startingShellReserve = 24;
        [SerializeField] private int pelletsPerShell = 7;
        [SerializeField] private float pelletDamage = 14f;
        [SerializeField] private float doubleBarrelSpreadMultiplier = 1.35f;

        private WeaponFireMode _fireMode = WeaponFireMode.SingleBarrel;
        public override WeaponFireMode FireMode => _fireMode;

        protected override void Awake()
        {
            magazineSize = 2;
            base.Awake();
            ReserveAmmo = startingShellReserve;
        }

        protected override bool WantsAutoFire() => false;

        public override void ToggleFireMode()
        {
            _fireMode = _fireMode == WeaponFireMode.SingleBarrel
                ? WeaponFireMode.DoubleBarrel
                : WeaponFireMode.SingleBarrel;
        }

        protected override void TryFire(bool isAiming)
        {
            if (CurrentInMag <= 0)
            {
                NotifyDryFire();
                return;
            }

            int barrelsToFire = (_fireMode == WeaponFireMode.DoubleBarrel && CurrentInMag >= 2) ? 2 : 1;
            CurrentInMag -= barrelsToFire;
            NextFireTime = Time.time + (barrelsToFire == 2 ? 0.55f : 0.28f);

            float spread = spreadDegrees * (isAiming ? adsSpreadMultiplier : 1f) *
                           (barrelsToFire == 2 ? doubleBarrelSpreadMultiplier : 1f);

            int totalPellets = pelletsPerShell * barrelsToFire;
            for (int i = 0; i < totalPellets; i++)
            {
                // Only the first pellet spawns the per-shot VFX (flash / tracer / casing).
                PerformHitscanShot(pelletDamage, spread, barrelsToFire == 2, i == 0);
            }

            ApplyRecoilAndHaptics(barrelsToFire == 2 ? 2.4f : 1.55f);
        }
    }
}
