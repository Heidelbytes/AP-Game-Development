using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(Animator))]

public class EnemyAI : MonoBehaviour
{
    
    [Header("Health Stat")]
    [SerializeField] private int currentHealth = 100;

    //----
    [Header("Attack Settings")]
    [SerializeField] private int attackDamage = 50;
    [Tooltip("How close the enemy needs to be to hit the building.")]
    [SerializeField] private float attackRange = 2f;
    [Tooltip("Time between consecutive attacks (not after one has finished) in seconds.")]
    [SerializeField] private float attackCooldown = 1.5f;

    //----
    [Header("Animation Timings (No Events Needed)")]
    [Tooltip("The total duration of the attack animation clip in seconds. The enemy will stand still for this long.")]
    [SerializeField] private float totalAttackAnimationTime = 1.2f;
    [Tooltip("How many seconds into the animation until the hit actually connects and deals damage.")]
    [SerializeField] private float timeTillHit = 0.5f;

    [Header("Animation Parameters")]
    [Tooltip("The name of the float parameter in your Animator controlling movement speed.")]
    [SerializeField] private string speedParamName = "Speed";
    [Tooltip("The name of the trigger parameter in your Animator for attacking.")]
    [SerializeField] private string attackTriggerName = "Attack";

    //----
    private NavMeshAgent agent;
    private Animator animator;
    private GameObject currentTarget;

    public enum EnemyState { LocatingTarget, Moving, Attacking }
    private EnemyState currentState = EnemyState.LocatingTarget;
    private const float STOPPING_DISTANCE_MARGIN = 0.2f;
    private bool isAttacking = false;
    private float attackStartTime = 0f;
    private bool damageDealtThisCycle = false;

    void Awake()
    {
        // 0 < TIME_TILL_HIT <= TOTAL_ATTACK_ANIMATION_TIME
        Debug.Assert(
            timeTillHit > 0f && timeTillHit <= totalAttackAnimationTime,
            $"Invalid attack timing on '{name}': expected 0 < timeTillHit ({timeTillHit}) <= totalAttackAnimationTime ({totalAttackAnimationTime}).",
            this
        );

        agent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();

        agent.stoppingDistance = attackRange - STOPPING_DISTANCE_MARGIN;
    }

    void Update()
    {
        UpdateAnimatorSpeed();

        switch (currentState)
        {
            case EnemyState.LocatingTarget:
                FindNextTarget();
                break;

            case EnemyState.Moving:
                MoveToTarget();
                break;

            case EnemyState.Attacking:
                AttackTarget();
                break;
        }
    }

    private void LateUpdate()
    {
        if (transform.position.y != 0f)
        {
            Vector3 p = transform.position;
            p.y = 0f;
            transform.position = p;
        }
    }

    private void FindNextTarget()
    {
        var defensiveTowers = GameObject.FindGameObjectsWithTag("DefensiveTower");
        var generators = GameObject.FindGameObjectsWithTag("Generator");
        
        var buildings = new List<GameObject>(defensiveTowers.Length + generators.Length);
        buildings.AddRange(defensiveTowers);
        buildings.AddRange(generators);

        GameObject core = GameObject.FindWithTag("CoreBeacon");

        var buildingTransforms = new List<Transform>(buildings.Count);
        foreach (GameObject building in buildings)
        {
            if (building != null)
                buildingTransforms.Add(building.transform);
        }

        Transform closestTarget = SelectClosestTarget(
            transform.position, buildingTransforms, core != null ? core.transform : null);

        if (closestTarget != null)
        {
            currentTarget = closestTarget.gameObject;
            SetDestinationToTargetEdge();
            currentState = EnemyState.Moving;
        }
    }

    public static Transform SelectClosestTarget(Vector3 position, IReadOnlyList<Transform> buildings, Transform core)
    {
        Transform bestTarget = null;
        float closestDistanceSqr = Mathf.Infinity;

        if (buildings != null)
        {
            foreach (Transform building in buildings)
            {
                if (building == null) continue;
                float dSqr = (building.position - position).sqrMagnitude;
                if (dSqr < closestDistanceSqr)
                {
                    closestDistanceSqr = dSqr;
                    bestTarget = building;
                }
            }
        }

        if (core != null)
        {
            float dSqrToCore = (core.position - position).sqrMagnitude;
            if (dSqrToCore < closestDistanceSqr)
            {
                bestTarget = core;
            }
        }

        return bestTarget;
    }

    private void SetDestinationToTargetEdge()
    {
        if (currentTarget == null) return;

        Vector3 destination = currentTarget.transform.position; // Fallback default destination coordinate set to the exact center pivot of the target object

        if (currentTarget.TryGetComponent<Collider>(out Collider targetCollider)) // Checks if the target has a physical Collider component attached, caching it as targetCollider
        {
            destination = targetCollider.ClosestPointOnBounds(transform.position); // Uses the collider geometry to find the mathematical nearest point to our enemy's body
        }

        agent.SetDestination(destination); // Commands the underlying NavMesh routing engine to compute and execute a path to that point
    }

    private void MoveToTarget()
    {
        if (currentTarget == null)
        {
            currentState = EnemyState.LocatingTarget;
            return;
        }

        if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance)
        {
            currentState = EnemyState.Attacking;
        }
    }

    private void AttackTarget()
    {
        if (!isAttacking)
        {
            if (currentTarget == null)
            {
                ResetAttackState();
                currentState = EnemyState.LocatingTarget;
                return;
            }

            isAttacking = true;
            damageDealtThisCycle = false;
            attackStartTime = Time.time;

            agent.isStopped = true;
            agent.velocity = Vector3.zero;

            animator.SetTrigger(attackTriggerName);
        }

        // Facing Target in case model has an angle towards it
        if (currentTarget != null)
        {
            FaceTarget(currentTarget.transform.position);
        }

        // Dealing damage
        if (isAttacking && !damageDealtThisCycle && Time.time - attackStartTime >= timeTillHit)
        {
            if (currentTarget != null)
            {
                DamageBuilding(currentTarget);
            }

            damageDealtThisCycle = true;
        }

        // Waiting for animation to finish
        float totalRequiredWaitTime = Mathf.Max(totalAttackAnimationTime, attackCooldown);

        if (isAttacking && Time.time - attackStartTime >= totalRequiredWaitTime)
        {
            isAttacking = false;
            agent.isStopped = false;

            if (currentTarget == null)
            {
                currentState = EnemyState.LocatingTarget;
            }
        }
    }

    private void DamageBuilding(GameObject target)
    {
        if (target.TryGetComponent<DefensiveTower>(out DefensiveTower tower))
        {
            tower.TakeDamage(this);
        }
        else if (target.TryGetComponent<Generator>(out Generator generator))
        {
            generator.TakeDamage(this);
        }
        else if (target.TryGetComponent<CoreBeacon>(out CoreBeacon core))
        {
            core.TakeDamage(this);
        }
    }

    public void TakeDamage(DefensiveTower tower)
    {
        TakeDamage(tower.AttackDamage);
    }
    
    public void TakeDamage(int damage)
    {   

        currentHealth -= damage;

        if(currentHealth > 0)
            return;
 
        
        // remove Enemy from scene when health reaches 0
        Destroy(gameObject);
    }
    
    private void ResetAttackState()
    {
        isAttacking = false;
        damageDealtThisCycle = false;
        agent.isStopped = false;
    }

    // Lets Animator decide which animation should be played (e.g. Speed >= 0.1 --> Walking)
    private void UpdateAnimatorSpeed()
    {
        float currentSpeed = agent.velocity.magnitude;
        animator.SetFloat(speedParamName, currentSpeed);
    }

    private void FaceTarget(Vector3 targetPosition)
    {
        Vector3 direction = (targetPosition - transform.position).normalized;
        direction.y = 0;
        if (direction != Vector3.zero)
        {
            Quaternion lookRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(transform.rotation, lookRotation, Time.deltaTime * 10f);
        }
    }

    // getter
    public int AttackDamage => attackDamage;
    public EnemyState CurrentState => currentState;

    public int CurrentHealth => currentHealth;

    // setter (for testing purposes)
    public void SetAttackDamage(int damage)
    {
        attackDamage = damage;
    }

    public void SetCurrentState(EnemyState state)
    {
        currentState = state;
    }

    public void SetTimeTillHit(float time)
    {
        timeTillHit = time;
    }

    public void SetTotalAttackAnimationTime(float time)
    {
        totalAttackAnimationTime = time;
    }

    public void SetAttackRange(float range)
    {
        Debug.Assert(range > STOPPING_DISTANCE_MARGIN,
            $"attackRange ({range}) must be greater than {STOPPING_DISTANCE_MARGIN}.", this);

        attackRange = range;

        if (agent != null)
            agent.stoppingDistance = attackRange - STOPPING_DISTANCE_MARGIN;
    }
    
    public void SetAttackCooldown(float cooldown)
    {
        attackCooldown = cooldown;
    }

    public void SetCurrentHealth(int health)
    {
        currentHealth = health;
    }

}