using UnityEngine;
using MetroS25.Core;
using MetroS25.Player;

namespace MetroS25.Weapons
{
    /// <summary>
    /// Coordinates weapon switching and close-quarters stealth melee takedowns.
    /// </summary>
    public sealed class WeaponManager : MonoBehaviour
    {
        [SerializeField] private MobileInputRouter input;
        [SerializeField] private WeaponBase[] weapons;
        [SerializeField] private Camera playerCamera;
        [SerializeField] private float meleeRange = 2.1f;
        [SerializeField] private float meleeDamage = 85f;
        [SerializeField] private LayerMask enemyMask = ~0;

        public WeaponBase ActiveWeapon => (weapons != null && weapons.Length > 0) ? weapons[_activeIndex] : null;

        private int _activeIndex;

        private void Start()
        {
            EquipIndex(0);
        }

        private void Update()
        {
            if (input == null)
            {
                return;
            }

            if (input.SwitchWeaponPressedThisFrame && weapons != null && weapons.Length > 1)
            {
                EquipIndex((_activeIndex + 1) % weapons.Length);
            }

            if (input.StealthMeleePressedThisFrame)
            {
                PerformStealthMelee();
            }

            WeaponBase active = ActiveWeapon;
            if (active != null)
            {
                active.TickWeapon(input);
            }
        }

        public void EquipIndex(int index)
        {
            if (weapons == null || weapons.Length == 0)
            {
                return;
            }

            _activeIndex = Mathf.Clamp(index, 0, weapons.Length - 1);
            for (int i = 0; i < weapons.Length; i++)
            {
                if (weapons[i] == null) continue;
                if (i == _activeIndex) weapons[i].OnEquip();
                else weapons[i].OnUnequip();
            }
        }

        private void PerformStealthMelee()
        {
            if (playerCamera == null)
            {
                return;
            }

            if (Physics.Raycast(playerCamera.transform.position, playerCamera.transform.forward, out RaycastHit hit, meleeRange, enemyMask, QueryTriggerInteraction.Ignore))
            {
                IDamageable target = hit.collider.GetComponentInParent<IDamageable>();
                if (target != null && target.IsAlive)
                {
                    target.ApplyDamage(meleeDamage, hit.point, hit.normal, gameObject);
                }
            }
        }
    }
}
