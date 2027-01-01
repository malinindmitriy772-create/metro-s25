using UnityEngine;
using UnityEngine.AI;
using MetroS25.Core;

namespace MetroS25.AI
{
    /// <summary>
    /// Fast mutant archetype (Nosalis/Spider) that attacks in melee
    /// and panics/flees when struck by the player's focused flashlight beam.
    /// </summary>
    public sealed class MutantNosalis : EnemyAIBase
    {
        [Header("Mutant Behavior")]
        [SerializeField] private float meleeRange = 1.9f;
        [SerializeField] private float meleeDamage = 18f;
        [SerializeField] private float attackCooldown = 1.15f;
        [SerializeField] private float lightExposureToFlee = 0.75f;
        [SerializeField] private float fleeDurationSeconds = 3.2f;
        [SerializeField] private float fleeDistance = 12f;

        private float _nextAttackTime;
        private float _lightExposureTimer;
        private float _fleeEndTime;
        private Vector3 _fleeTarget;

        protected override void TickStateBehavior(float dt)
        {
            bool inFlashlight = playerFlashlight != null &&
                                playerFlashlight.IsPointIlluminatedByBeam(transform.position + Vector3.up * 0.9f);

            if (inFlashlight)
            {
                _lightExposureTimer += dt;
                if (_lightExposureTimer >= lightExposureToFlee && CurrentState != AIState.FleeFromLight)
                {
                    EnterFleeState();
                }
            }
            else
            {
                _lightExposureTimer = Mathf.Max(0f, _lightExposureTimer - dt * 0.6f);
            }

            switch (CurrentState)
            {
                case AIState.Patrol:
                    Agent.speed = 2.4f;
                    PatrolStep();
                    break;

                case AIState.Suspicious:
                    Agent.speed = 3.4f;
                    if (Agent.isOnNavMesh)
                    {
                        Agent.SetDestination(LastKnownPlayerPos);
                    }
                    break;

                case AIState.Combat:
                    HandleMeleeCharge();
                    break;

                case AIState.FleeFromLight:
                    HandleFlee();
                    break;
            }
        }

        private void EnterFleeState()
        {
            CurrentState = AIState.FleeFromLight;
            _fleeEndTime = Time.time + fleeDurationSeconds;

            Vector3 away = (transform.position - playerTarget.position).normalized;
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f) away = -transform.forward;
            _fleeTarget = ProjectToNavMesh(transform.position + away * fleeDistance);

            if (Agent.isOnNavMesh)
            {
                Agent.speed = 6.2f;
                Agent.SetDestination(_fleeTarget);
            }
        }

        private void HandleFlee()
        {
            if (Time.time >= _fleeEndTime)
            {
                _lightExposureTimer = 0f;
                CurrentState = Awareness >= suspiciousThreshold ? AIState.Suspicious : AIState.Patrol;
                return;
            }

            if (Agent.isOnNavMesh && !Agent.pathPending && Agent.remainingDistance < 1.2f)
            {
                Vector3 away = (transform.position - playerTarget.position).normalized;
                away.y = 0f;
                Agent.SetDestination(ProjectToNavMesh(transform.position + away * fleeDistance * 0.5f));
            }
        }

        /// <summary>
        /// Snaps a desired flee point onto the baked NavMesh. Without this, a target behind a tunnel wall
        /// makes SetDestination fail silently and the mutant freezes for the whole flee duration.
        /// </summary>
        private Vector3 ProjectToNavMesh(Vector3 desired)
        {
            if (NavMesh.SamplePosition(desired, out NavMeshHit hit, fleeDistance, NavMesh.AllAreas))
            {
                return hit.position;
            }

            return transform.position;
        }

        private void HandleMeleeCharge()
        {
            Agent.speed = 5.4f;
            if (Agent.isOnNavMesh)
            {
                Agent.SetDestination(playerTarget.position);
            }

            float dist = Vector3.Distance(transform.position, playerTarget.position);
            if (dist <= meleeRange && Time.time >= _nextAttackTime)
            {
                _nextAttackTime = Time.time + attackCooldown;
                IDamageable damageable = playerTarget.GetComponentInParent<IDamageable>();
                if (damageable != null)
                {
                    damageable.ApplyDamage(meleeDamage, playerTarget.position, -transform.forward, gameObject);
                }
            }
        }
    }
}
