using UnityEngine;
using UnityEngine.AI;
using MetroS25.Core;
using MetroS25.Player;
using MetroS25.Stealth;
using MetroS25.Survival;

namespace MetroS25.AI
{
    /// <summary>
    /// Shared FSM base for enemies: Patrol, Suspicious, Combat, FleeFromLight.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public abstract class EnemyAIBase : MonoBehaviour, IDamageable
    {
        [Header("Health & Detection")]
        [SerializeField] protected float maxHealth = 100f;
        [SerializeField] protected float visionRange = 18f;
        [SerializeField] protected float visionHalfAngle = 55f;
        [SerializeField] protected float awarenessRiseRate = 0.8f;
        [SerializeField] protected float awarenessDecayRate = 0.25f;
        [SerializeField] protected float suspiciousThreshold = 0.35f;
        [SerializeField] protected float combatThreshold = 0.9f;
        [SerializeField] protected Transform[] patrolPoints;
        [SerializeField] protected LayerMask visionMask = ~0;

        [Header("Player Links")]
        [SerializeField] protected Transform playerTarget;
        [SerializeField] protected PlayerLightDetector playerLight;
        [SerializeField] protected FirstPersonController playerFps;
        [SerializeField] protected FlashlightAndDynamo playerFlashlight;

        public bool IsAlive => CurrentHealth > 0f;
        public AIState CurrentState { get; protected set; } = AIState.Patrol;

        protected float CurrentHealth;
        protected float Awareness;
        protected NavMeshAgent Agent;
        protected Vector3 LastKnownPlayerPos;
        private int _patrolIndex;

        protected virtual void Awake()
        {
            Agent = GetComponent<NavMeshAgent>();
            CurrentHealth = maxHealth;
        }

        public virtual void ApplyDamage(float amount, Vector3 hitPoint, Vector3 hitNormal, GameObject instigator)
        {
            if (!IsAlive)
            {
                return;
            }

            CurrentHealth -= amount;
            Awareness = 1f;
            if (playerTarget != null)
            {
                LastKnownPlayerPos = playerTarget.position;
            }

            if (CurrentHealth <= 0f)
            {
                OnDeath();
            }
            else if (CurrentState != AIState.FleeFromLight)
            {
                CurrentState = AIState.Combat;
            }
        }

        protected virtual void OnDeath()
        {
            if (Agent != null) Agent.enabled = false;
            gameObject.SetActive(false);
        }

        protected virtual void Update()
        {
            if (!IsAlive || playerTarget == null)
            {
                return;
            }

            UpdateAwareness(Time.deltaTime);
            TickStateBehavior(Time.deltaTime);
        }

        protected virtual void UpdateAwareness(float dt)
        {
            Vector3 toPlayer = playerTarget.position - transform.position;
            float dist = toPlayer.magnitude;
            float lightFactor = playerLight != null ? Mathf.Lerp(0.25f, 1.4f, playerLight.LightLevel) : 1f;
            float noiseFactor = playerFps != null ? playerFps.NoiseLevel : 0f;

            bool seesPlayer = false;
            if (dist < visionRange * lightFactor)
            {
                float angle = Vector3.Angle(transform.forward, toPlayer.normalized);
                if (angle < visionHalfAngle || dist < 3.2f)
                {
                    Vector3 eyePos = transform.position + Vector3.up * 1.45f;
                    Vector3 targetPos = playerTarget.position + Vector3.up * 1.15f;
                    if (!Physics.Linecast(eyePos, targetPos, visionMask, QueryTriggerInteraction.Ignore))
                    {
                        seesPlayer = true;
                    }
                }
            }

            if (seesPlayer)
            {
                float distFactor = 1f - Mathf.Clamp01(dist / Mathf.Max(1f, visionRange));
                Awareness = Mathf.Clamp01(Awareness + awarenessRiseRate * lightFactor * (0.4f + distFactor) * dt);
                LastKnownPlayerPos = playerTarget.position;
            }
            else if (noiseFactor > 0.6f && dist < 12f)
            {
                Awareness = Mathf.Clamp01(Awareness + awarenessRiseRate * 0.45f * dt);
                LastKnownPlayerPos = playerTarget.position;
            }
            else
            {
                Awareness = Mathf.Clamp01(Awareness - awarenessDecayRate * dt);
            }

            if (CurrentState == AIState.FleeFromLight)
            {
                return;
            }

            if (Awareness >= combatThreshold) CurrentState = AIState.Combat;
            else if (Awareness >= suspiciousThreshold) CurrentState = AIState.Suspicious;
            else CurrentState = AIState.Patrol;
        }

        protected void PatrolStep()
        {
            if (patrolPoints == null || patrolPoints.Length == 0 || !Agent.isOnNavMesh)
            {
                return;
            }

            if (!Agent.pathPending && Agent.remainingDistance < 0.8f)
            {
                Agent.SetDestination(patrolPoints[_patrolIndex].position);
                _patrolIndex = (_patrolIndex + 1) % patrolPoints.Length;
            }
        }

        protected abstract void TickStateBehavior(float dt);
    }
}
