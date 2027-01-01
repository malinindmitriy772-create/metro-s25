using System;
using UnityEngine;
using MetroS25.Core;
using MetroS25.Player;
using MetroS25.Survival;

namespace MetroS25.Weapons
{
    /// <summary>
    /// Abstract weapon base with Zero-GC object pooling hooks for muzzle flashes, tracers,
    /// shell casings, sparks, and wall decals.
    /// </summary>
    public abstract class WeaponBase : MonoBehaviour
    {
        [Header("Core References")]
        [SerializeField] protected Camera aimCamera;
        [SerializeField] protected Transform muzzlePoint;
        [SerializeField] protected Transform shellEjectPoint;
        [SerializeField] protected FirstPersonController fpsController;
        [SerializeField] protected DiegeticHealthSystem haptics;

        [Header("Ballistics")]
        [SerializeField] protected float baseDamage = 24f;
        [SerializeField] protected float fireRateRpm = 480f;
        [SerializeField] protected float range = 65f;
        [SerializeField] protected int magazineSize = 20;
        [SerializeField] protected float reloadDuration = 1.9f;
        [SerializeField] protected float spreadDegrees = 2.0f;
        [SerializeField] protected float adsSpreadMultiplier = 0.42f;
        [SerializeField] protected float recoilPitch = 1.4f;
        [SerializeField] protected float recoilYaw = 0.5f;
        [SerializeField] protected LayerMask hitMask = ~0;

        public int CurrentInMag { get; protected set; }
        public int ReserveAmmo { get; protected set; }
        public bool IsReloading { get; protected set; }
        public AmmoType ActiveAmmoType { get; protected set; } = AmmoType.Dirty;
        public virtual WeaponFireMode FireMode => WeaponFireMode.FullAuto;

        public event Action OnFired;
        public event Action OnReloadStarted;
        public event Action OnDryFire;

        protected float NextFireTime;
        protected float ReloadEndTime;

        private readonly RaycastHit[] _hitBuffer = new RaycastHit[4];

        protected virtual void Awake()
        {
            CurrentInMag = magazineSize;
        }

        public virtual void OnEquip()
        {
            gameObject.SetActive(true);
        }

        public virtual void OnUnequip()
        {
            IsReloading = false;
            gameObject.SetActive(false);
        }

        public virtual void TickWeapon(MobileInputRouter input)
        {
            if (IsReloading && Time.time >= ReloadEndTime)
            {
                FinishReload();
            }

            if (input == null || IsReloading)
            {
                return;
            }

            if (input.ReloadPressedThisFrame)
            {
                StartReload();
                return;
            }

            if (input.SwitchAmmoPressedThisFrame)
            {
                SwitchAmmoType();
            }

            if (input.ToggleFireModePressedThisFrame)
            {
                ToggleFireMode();
            }

            bool wantsFire = WantsAutoFire() ? input.FireHeld : input.FirePressedThisFrame;
            if (wantsFire && Time.time >= NextFireTime)
            {
                TryFire(input.AimHeld);
            }
        }

        protected virtual bool WantsAutoFire() => true;

        public virtual void SwitchAmmoType() { }

        public virtual void ToggleFireMode() { }

        public virtual void StartReload()
        {
            if (IsReloading || CurrentInMag >= magazineSize || ReserveAmmo <= 0)
            {
                return;
            }

            IsReloading = true;
            ReloadEndTime = Time.time + reloadDuration;
            OnReloadStarted?.Invoke();
        }

        protected virtual void FinishReload()
        {
            int needed = magazineSize - CurrentInMag;
            int loaded = Mathf.Min(needed, ReserveAmmo);
            CurrentInMag += loaded;
            ReserveAmmo -= loaded;
            IsReloading = false;
        }

        protected abstract void TryFire(bool isAiming);

        protected void PerformHitscanShot(float damage, float spreadDeg, bool brightFlash, bool spawnVfx = true)
        {
            if (aimCamera == null)
            {
                return;
            }

            Vector3 origin = aimCamera.transform.position;
            Vector3 forward = aimCamera.transform.forward;
            float spreadRad = spreadDeg * Mathf.Deg2Rad;
            Vector2 randomCircle = UnityEngine.Random.insideUnitCircle * Mathf.Tan(spreadRad);
            Vector3 shotDir = (forward + aimCamera.transform.right * randomCircle.x + aimCamera.transform.up * randomCircle.y).normalized;

            Vector3 hitPoint = origin + shotDir * range;
            int hitCount = Physics.RaycastNonAlloc(origin, shotDir, _hitBuffer, range, hitMask, QueryTriggerInteraction.Ignore);

            if (hitCount > 0)
            {
                int closestIdx = 0;
                float closestDist = _hitBuffer[0].distance;
                for (int i = 1; i < hitCount; i++)
                {
                    if (_hitBuffer[i].distance < closestDist)
                    {
                        closestDist = _hitBuffer[i].distance;
                        closestIdx = i;
                    }
                }

                RaycastHit hit = _hitBuffer[closestIdx];
                hitPoint = hit.point;

                IDamageable damageable = hit.collider.GetComponentInParent<IDamageable>();
                if (damageable != null)
                {
                    damageable.ApplyDamage(damage, hit.point, hit.normal, gameObject);
                }
                else
                {
                    SpawnPooled(PooledVfxType.WallDecal, hit.point + hit.normal * 0.01f, Quaternion.LookRotation(-hit.normal), 18f);
                    SpawnPooled(PooledVfxType.Spark, hit.point, Quaternion.LookRotation(hit.normal), 0.45f);
                }
            }

            // Per-shot effects (flash, tracer, casing). Multi-pellet weapons pass spawnVfx:false for
            // every pellet after the first, so one trigger pull spawns one muzzle flash - not one per pellet.
            if (spawnVfx)
            {
                if (muzzlePoint != null)
                {
                    GameObject flash = SpawnPooled(PooledVfxType.MuzzleFlash, muzzlePoint.position, muzzlePoint.rotation, 0.05f);
                    if (flash != null)
                    {
                        flash.transform.localScale = Vector3.one * (brightFlash ? 1.45f : 0.95f);
                    }

                    Quaternion tracerRot = Quaternion.LookRotation((hitPoint - muzzlePoint.position).normalized);
                    SpawnPooled(PooledVfxType.Tracer, muzzlePoint.position, tracerRot, 0.08f);
                }

                if (shellEjectPoint != null)
                {
                    SpawnPooled(PooledVfxType.ShellCasing, shellEjectPoint.position, shellEjectPoint.rotation, 3.5f);
                }

                OnFired?.Invoke();
            }
        }

        protected void NotifyDryFire()
        {
            OnDryFire?.Invoke();
        }

        protected void ApplyRecoilAndHaptics(float multiplier = 1f)
        {
            if (fpsController != null)
            {
                float yaw = UnityEngine.Random.Range(-recoilYaw, recoilYaw) * multiplier;
                fpsController.AddRecoil(recoilPitch * multiplier, yaw);
            }

            if (haptics != null)
            {
                haptics.TriggerHaptic(Mathf.RoundToInt(18f * multiplier), Mathf.Clamp(Mathf.RoundToInt(100f * multiplier), 40, 255));
            }
        }

        private static GameObject SpawnPooled(PooledVfxType type, Vector3 pos, Quaternion rot, float ttl)
        {
            return ObjectPoolManager.Instance != null
                ? ObjectPoolManager.Instance.Spawn(type, pos, rot, ttl)
                : null;
        }
    }
}
