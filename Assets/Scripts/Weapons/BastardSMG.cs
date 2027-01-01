using UnityEngine;
using MetroS25.Core;

namespace MetroS25.Weapons
{
    /// <summary>
    /// Improvised SMG ("Bastard" / "Ублюдок") supporting Dirty rounds and
    /// Military-Grade pre-war rounds (MGR: x1.6 damage, brighter muzzle flash, acts as currency).
    /// </summary>
    public sealed class BastardSMG : WeaponBase
    {
        [Header("Bastard SMG Ammo Economy")]
        [SerializeField] private int startingDirtyReserve = 120;
        [SerializeField] private int startingMgrReserve = 40;
        [SerializeField] private float mgrDamageMultiplier = 1.6f;

        private int _dirtyReserve;
        private int _mgrReserve;
        private int _dirtyInMag;
        private int _mgrInMag;

        public int DirtyReserve => _dirtyReserve;
        public int MgrCurrencyReserve => _mgrReserve;

        protected override void Awake()
        {
            base.Awake();
            _dirtyReserve = startingDirtyReserve;
            _mgrReserve = startingMgrReserve;
            _dirtyInMag = magazineSize;
            _mgrInMag = 0;
            SyncDisplayedCounts();
        }

        public void AddMgrCurrency(int amount)
        {
            _mgrReserve = Mathf.Max(0, _mgrReserve + amount);
            if (ActiveAmmoType == AmmoType.MilitaryGrade) SyncDisplayedCounts();
        }

        public bool TrySpendMgrCurrency(int cost)
        {
            if (_mgrReserve < cost)
            {
                return false;
            }

            _mgrReserve -= cost;
            if (ActiveAmmoType == AmmoType.MilitaryGrade) SyncDisplayedCounts();
            return true;
        }

        public override void SwitchAmmoType()
        {
            ActiveAmmoType = ActiveAmmoType == AmmoType.Dirty ? AmmoType.MilitaryGrade : AmmoType.Dirty;
            SyncDisplayedCounts();
            StartReload();
        }

        protected override void FinishReload()
        {
            if (ActiveAmmoType == AmmoType.Dirty)
            {
                int need = magazineSize - _dirtyInMag;
                int take = Mathf.Min(need, _dirtyReserve);
                _dirtyInMag += take;
                _dirtyReserve -= take;
            }
            else
            {
                int need = magazineSize - _mgrInMag;
                int take = Mathf.Min(need, _mgrReserve);
                _mgrInMag += take;
                _mgrReserve -= take;
            }

            IsReloading = false;
            SyncDisplayedCounts();
        }

        public override void StartReload()
        {
            int cur = ActiveAmmoType == AmmoType.Dirty ? _dirtyInMag : _mgrInMag;
            int res = ActiveAmmoType == AmmoType.Dirty ? _dirtyReserve : _mgrReserve;
            if (IsReloading || cur >= magazineSize || res <= 0)
            {
                return;
            }

            IsReloading = true;
            ReloadEndTime = Time.time + reloadDuration;
        }

        protected override void TryFire(bool isAiming)
        {
            NextFireTime = Time.time + (60f / Mathf.Max(1f, fireRateRpm));

            if (ActiveAmmoType == AmmoType.Dirty)
            {
                if (_dirtyInMag <= 0) { NotifyDryFire(); return; }
                _dirtyInMag--;
                float spread = spreadDegrees * (isAiming ? adsSpreadMultiplier : 1f);
                PerformHitscanShot(baseDamage, spread, false);
                ApplyRecoilAndHaptics(1f);
            }
            else
            {
                if (_mgrInMag <= 0) { NotifyDryFire(); return; }
                _mgrInMag--;
                float spread = spreadDegrees * 0.85f * (isAiming ? adsSpreadMultiplier : 1f);
                PerformHitscanShot(baseDamage * mgrDamageMultiplier, spread, true);
                ApplyRecoilAndHaptics(1.2f);
            }

            SyncDisplayedCounts();
        }

        private void SyncDisplayedCounts()
        {
            if (ActiveAmmoType == AmmoType.Dirty)
            {
                CurrentInMag = _dirtyInMag;
                ReserveAmmo = _dirtyReserve;
            }
            else
            {
                CurrentInMag = _mgrInMag;
                ReserveAmmo = _mgrReserve;
            }
        }
    }
}
