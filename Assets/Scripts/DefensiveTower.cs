using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.PlayerLoop;

public class DefensiveTower : MonoBehaviour, IBuilding
{
    [Header("General Stats")]
    [SerializeField] private int level = 0;
    [SerializeField] private int maxLevel = 2;
    [SerializeField] private int initialCost = 5;
    [SerializeField] private int [] upgradeCost = { 10, 20 };
    [SerializeField] private int [] refundValue = { 5, 10, 15 };
    
    [Header("Health Stats")]
    [SerializeField] private int[] totalHealth = { 100, 150, 200 };
    [SerializeField] private int currentHealth = 100;
    [SerializeField] private int [] healthRegenPerRound = { 50, 75, 100 };
    
    [Header("Combat Stats")]
    [SerializeField] private int [] attackDamage = { 25, 50, 75 };
    [SerializeField] private float attackCooldown = 0.5f;
    [SerializeField] private float attackRange = 10f;

    [Header("Visual Stats")]
    private Renderer towerRenderer;
    [SerializeField] private Texture[] upgradeTextures; // [0] = Level 1 and [1] = Level2

    //----
    private GameObject currentTarget;
    private bool isAttacking = false;
    private bool damageDealtThisCycle = false;
    private float attackStartTime = 0f;
    public enum TowerState { Idle, Attacking }
    private TowerState currentState = TowerState.Idle;
    
    //Grid variables
    private GridPlacementManager placementManager;
    private int gridX;
    private int gridZ;


    public void Initialize(
        GridPlacementManager placementManager,
        int x,
        int z)
    {
        this.placementManager = placementManager;

        gridX = x;
        gridZ = z;
    }

    private void Awake()
    {
        // DT-12: ATTACK_COOLDOWN > 0, ATTACK_RANGE > 0,
        // MAX_HEALTH_POINTS and ATTACK_DAMAGE have MAX_LEVEL + 1 entries, UPGRADE_COST has MAX_LEVEL entries
        Debug.Assert(
            attackCooldown > 0f && attackRange > 0f
                && totalHealth != null && attackDamage != null && upgradeCost != null
                && totalHealth.Length == maxLevel + 1
                && attackDamage.Length == maxLevel + 1
                && upgradeCost.Length == maxLevel,
            $"Invalid defensive tower configuration on '{name}': expected attackCooldown > 0, attackRange > 0, totalHealth.Length == attackDamage.Length == maxLevel + 1 and upgradeCost.Length == maxLevel (maxLevel = {maxLevel}).",
            this
        );

        // gets tower mesh for texture change
        if (towerRenderer == null)
        {
            towerRenderer = GetComponentInChildren<Renderer>();
        }

        // DT-8: start with full health of the current level
        currentHealth = totalHealth[level];
    }
    
    void Update()
    {
        switch (currentState)
        {
            case TowerState.Idle:
                FindNextTarget();
                break;
            case TowerState.Attacking:
                AttackTarget();
                break;
        }
    }
    
    private void FindNextTarget()
    {
        GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");

        var enemyTransforms = new List<Transform>(enemies.Length);
        foreach (GameObject enemy in enemies)
        {
            if (enemy != null)
            {
                enemyTransforms.Add(enemy.transform);
            }
        }

        Transform closestTarget = SelectClosestTarget(transform.position, enemyTransforms, attackRange);

        if (closestTarget != null)
        {
            currentTarget = closestTarget.gameObject;
            currentState = DefensiveTower.TowerState.Attacking;
        }
    }

    // DT-1 to DT-3: closest enemy within range (horizontal distance, Y is ignored)
    public static Transform SelectClosestTarget(Vector3 position, IReadOnlyList<Transform> enemies, float range)
    {
        Transform bestTarget = null;
        float closestDistanceSqr = Mathf.Infinity;

        if (enemies == null)
        {
            return null;
        }

        foreach (Transform potentialTarget in enemies)
        {
            if (potentialTarget == null)
            {
                continue;
            }

            if (!IsInRange(position, potentialTarget.position, range))
            {
                continue;
            }

            float dSqrToTarget = HorizontalSqrDistance(position, potentialTarget.position);

            if (dSqrToTarget < closestDistanceSqr)
            {
                closestDistanceSqr = dSqrToTarget;
                bestTarget = potentialTarget;
            }
        }

        return bestTarget;
    }

    public static bool IsInRange(Vector3 from, Vector3 to, float range)
    {
        return HorizontalSqrDistance(from, to) <= range * range;
    }

    private static float HorizontalSqrDistance(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x;
        float dz = a.z - b.z;
        return dx * dx + dz * dz;
    }

    private bool IsValidTarget(GameObject target)
    {
        return target != null && IsInRange(transform.position, target.transform.position, attackRange);
    }

    private void AttackTarget()
    {   
        if (!isAttacking)
        {
            if (currentTarget == null)
            {
                currentState = DefensiveTower.TowerState.Idle;
                return;
            }

            isAttacking = true;
            damageDealtThisCycle = false;
            attackStartTime = Time.time;
        }

        // Dealing damage (DT-5, DT-6: target must still exist and be in range)
        if (isAttacking && !damageDealtThisCycle && Time.time - attackStartTime >= attackCooldown)
        {
            if (IsValidTarget(currentTarget))
            {
                DamageEnemy(currentTarget);
            }

            damageDealtThisCycle = true;
        }

        // End of cycle (the hit lands at the end of the cycle)
        if (isAttacking && Time.time - attackStartTime >= attackCooldown)
        {
            isAttacking = false;

            // DT-6: target gone or out of range -> Idle, new target is selected
            // DT-7: otherwise the next cycle starts on the same target
            if (!IsValidTarget(currentTarget))
            {
                currentTarget = null;
                currentState = DefensiveTower.TowerState.Idle;
            }
        }
    }

    public void DamageEnemy(GameObject target)
    {
        if(target.TryGetComponent<EnemyAI>(out EnemyAI enemy))
        {
            enemy.TakeDamage(this);
        }
    }

    public void TakeDamage(EnemyAI enemy)
    {   
        if (currentHealth <= 0 || enemy == null) return;

        currentHealth = Mathf.Max(0, currentHealth - enemy.AttackDamage);

        if(currentHealth > 0)
            return;
 
        // Instantly disable the tower for the NavMesh to update
        gameObject.SetActive(false); 

        // Trigger the NavMesh to rebake paths now that this obstacle is gone
        RuntimeNavMesh runtimeNav = FindAnyObjectByType<RuntimeNavMesh>();
        if (runtimeNav != null)
        {
            runtimeNav.BakeMapAtRuntime();
        }

        if (placementManager == null)
        {
            Debug.LogError($"DefensiveTower '{name}' was destroyed but has no GridPlacementManager, RemoveTower skipped.", this);
            return;
        }

        placementManager.RemoveTower(gridX, gridZ);
    }

    public void Upgrade()
    {
        // DT-10: no-op at max level
        if (!CanUpgrade) return;

        // DT-9: one level up, full heal
        level++;
        currentHealth = totalHealth[level];

        int textureIndex = level - 1;
        if (towerRenderer != null && upgradeTextures != null && textureIndex >= 0 && textureIndex < upgradeTextures.Length && upgradeTextures[textureIndex] != null)
        {
            towerRenderer.material.mainTexture = upgradeTextures[textureIndex];
        }
    }

    // Not covered by a requirement/test yet
    public void triggerRegenerate()
    {
        if (currentHealth <= 0 || currentHealth >= totalHealth[level]) return;
        if (healthRegenPerRound == null || healthRegenPerRound.Length == 0) return;

        int clampedIndex = Mathf.Clamp(level, 0, healthRegenPerRound.Length - 1);
        int regenAmount = Mathf.Max(0, healthRegenPerRound[clampedIndex]);

        currentHealth = Mathf.Min(totalHealth[level], currentHealth + regenAmount);
    }
    
    // getter
    public int Level => level;
    public int MaxLevel => maxLevel;
    public bool CanUpgrade => level < maxLevel;
    public int AttackDamage => attackDamage[level];
    public int CurrentHealth => currentHealth;
    public TowerState CurrentState => currentState;

    public int RefundValue => refundValue[level];

    // DT-11
    public int UpgradeCost
    {
        get
        {
            if (!CanUpgrade)
            {
                throw new InvalidOperationException(
                    $"DefensiveTower '{name}' is already at max level ({maxLevel}), no upgrade cost defined.");
            }

            return upgradeCost[level];
        }
    }

    // setter (for testing purposes)
    public void SetCurrentHealth(int health)
    {
        currentHealth = health;
    }

    public void SetAttackRange(float range)
    {
        attackRange = range;
    }

    public void SetAttackCooldown(float cooldown)
    {
        attackCooldown = cooldown;
    }

    // Must be called before Awake (GameObject inactive) so the load-time assertion can be tested.
    public void SetConfiguration(int maxLevel, int[] totalHealth, int[] upgradeCost, int[] attackDamage)
    {
        this.maxLevel = maxLevel;
        this.totalHealth = totalHealth;
        this.upgradeCost = upgradeCost;
        this.attackDamage = attackDamage;
    }
}