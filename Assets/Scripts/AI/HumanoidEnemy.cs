using UnityEngine;
using MetroS25.Core;

namespace MetroS25.AI
{
    /// <summary>
    /// Armed humanoid bandit/guard archetype with burst fire and tactical strafing.
    /// </summary>
    public sealed class HumanoidEnemy : EnemyAIBase
    {
        [Header("Rifle Combat")]
        [SerializeField] private Transform muzzlePoint;
        [SerializeField] private float preferredCombatDistance = 10f;
        [SerializeField] private float damagePerShot = 11f;
        [SerializeField] private float burstIntervalSeconds = 1.6f;
        [SerializeField] private int shotsPerBurst = 3;
        [SerializeField] private float shotCooldownSeconds = 0.14f;
        [SerializeField] private float accuracySpreadDegrees = 3.8f;

        // Layers the enemy bullet can actually hit: geometry + Player. Must EXCLUDE the Enemy layer
        // so a shot never detonates on the shooter itself.
        [SerializeField] private LayerMask attackMask = ~0;

        private float _nextBurstTime;
        private float _nextShotTime;
        private int _shotsRemainingInBurst;
        private float _strafeSide = 1f;
        private float _nextStrafeFlipTime;

        protected override void TickStateBehavior(float dt)
        {
            switch (CurrentState)
            {
                case AIState.Patrol:
                    Agent.speed = 2.0f;
                    PatrolStep();
                    break;

                case AIState.Suspicious:
                    Agent.speed = 2.6f;
                    if (Agent.isOnNavMesh)
                    {
                        Agent.SetDestination(LastKnownPlayerPos);
                    }
                    break;

                case AIState.Combat:
                    HandleCombat(dt);
                    break;

                case AIState.FleeFromLight:
                    CurrentState = AIState.Combat;
                    break;
            }
        }

        private void HandleCombat(float dt)
        {
            Vector3 toPlayer = playerTarget.position - transform.position;
            toPlayer.y = 0f;
            float dist = toPlayer.magnitude;

            if (toPlayer.sqrMagnitude > 0.01f)
            {
                Quaternion targetRot = Quaternion.LookRotation(toPlayer.normalized);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 1f - Mathf.Exp(-8f * dt));
            }

            if (Time.time >= _nextStrafeFlipTime)
            {
                _strafeSide = -_strafeSide;
                _nextStrafeFlipTime = Time.time + Random.Range(2.2f, 4.0f);
            }

            Agent.speed = 3.2f;
            if (Agent.isOnNavMesh)
            {
                Vector3 strafeDir = Vector3.Cross(Vector3.up, toPlayer.normalized) * _strafeSide;
                if (dist > preferredCombatDistance + 2.5f)
                {
                    Agent.SetDestination(playerTarget.position + strafeDir * 1.5f);
                }
                else if (dist < preferredCombatDistance - 2.5f)
                {
                    Agent.SetDestination(transform.position - toPlayer.normalized * 2.5f + strafeDir * 2f);
                }
                else
                {
                    Agent.SetDestination(transform.position + strafeDir * 2.4f);
                }
            }

            if (_shotsRemainingInBurst <= 0 && Time.time >= _nextBurstTime)
            {
                _shotsRemainingInBurst = shotsPerBurst;
                _nextBurstTime = Time.time + burstIntervalSeconds;
            }

            if (_shotsRemainingInBurst > 0 && Time.time >= _nextShotTime)
            {
                FireShotAtPlayer();
                _shotsRemainingInBurst--;
                _nextShotTime = Time.time + shotCooldownSeconds;
            }
        }

        private void FireShotAtPlayer()
        {
            Vector3 origin = muzzlePoint != null ? muzzlePoint.position : (transform.position + Vector3.up * 1.4f);
            Vector3 target = playerTarget.position + Vector3.up * 1.2f;
            Vector3 dir = (target - origin).normalized;

            float spreadRad = accuracySpreadDegrees * Mathf.Deg2Rad;
            Vector2 offset = Random.insideUnitCircle * Mathf.Tan(spreadRad);
            dir = (dir + transform.right * offset.x + transform.up * offset.y).normalized;

            if (Physics.Raycast(origin, dir, out RaycastHit hit, visionRange + 8f, attackMask, QueryTriggerInteraction.Ignore))
            {
                IDamageable damageable = hit.collider.GetComponentInParent<IDamageable>();
                if (damageable != null && hit.collider.transform.root == playerTarget.root)
                {
                    damageable.ApplyDamage(damagePerShot, hit.point, hit.normal, gameObject);
                }
                else if (ObjectPoolManager.Instance != null)
                {
                    ObjectPoolManager.Instance.Spawn(PooledVfxType.Spark, hit.point, Quaternion.LookRotation(hit.normal), 0.4f);
                }
            }

            if (ObjectPoolManager.Instance != null && muzzlePoint != null)
            {
                ObjectPoolManager.Instance.Spawn(PooledVfxType.MuzzleFlash, muzzlePoint.position, muzzlePoint.rotation, 0.05f);
            }
        }
    }
}
