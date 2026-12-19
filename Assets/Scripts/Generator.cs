using System;
using UnityEngine;

public class Generator : MonoBehaviour, IBuilding
{
    [Header("General Stats")]
    [SerializeField] private int level = 0;
    [SerializeField] private int maxLevel = 2;
    [SerializeField] private int initialCost = 10;
    [SerializeField] private int [] upgradeCost = { 20, 30 };
    [SerializeField] private int [] refundValue = { 5, 10, 15 };
    
    [Header("Health Stats")]
    [SerializeField] private int[] totalHealth = { 100, 150, 200 };
    [SerializeField] private int currentHealth = 100;
    [SerializeField] private int [] healthRegenPerRound = { 30, 40, 50 };

    [Header("Crystal Generation Stats")]
    [SerializeField] private int [] crystalGenerationPerRound = { 10, 15, 20 };

    [Header("Visual Stats")]
    private Renderer towerRenderer;
    [SerializeField] private Texture[] upgradeTextures; // [0] = Level 1 and [1] = Level2

    //----
    private GridPlacementManager placementManager;

    private int gridX;
    private int gridZ;

    private void Awake()
    {
        // GEN-7: MAX_HEALTH_POINTS has MAX_LEVEL + 1 entries, UPGRADE_COST has MAX_LEVEL entries
        Debug.Assert(
            totalHealth != null && upgradeCost != null
                && totalHealth.Length == maxLevel + 1
                && upgradeCost.Length == maxLevel,
            $"Invalid generator configuration on '{name}': expected totalHealth.Length == maxLevel + 1 and upgradeCost.Length == maxLevel (maxLevel = {maxLevel}).",
            this
        );

        // gets generator mesh for texture change
        if (towerRenderer == null)
        {
            towerRenderer = GetComponentInChildren<Renderer>();
        }

        // GEN-1: start with full health of the current level
        currentHealth = totalHealth[level];
    }

    public void Initialize(
        GridPlacementManager placementManager,
        int x,
        int z)
    {
        this.placementManager = placementManager;

        gridX = x;
        gridZ = z;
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


        placementManager.RemoveTower(gridX, gridZ);
    }

    // Not covered by a requirement/test yet
    public void triggerRegenerate()
    {
        if (currentHealth <= 0 || currentHealth >= totalHealth[level]) return;

        int regenAmount = Mathf.Max(0, healthRegenPerRound[level]);

        currentHealth = Mathf.Min(totalHealth[level], currentHealth + regenAmount);
    }

    [ContextMenu("Test Upgrade")]
    public void Upgrade()
    {
        // GEN-4: no-op at max level
        if (!CanUpgrade) return;

        // GEN-2 + GEN-3: one level up, full heal
        level++;
        currentHealth = totalHealth[level];

        int textureIndex = level - 1;
        if (towerRenderer != null && upgradeTextures != null && textureIndex >= 0 && textureIndex < upgradeTextures.Length && upgradeTextures[textureIndex] != null)
        {
            towerRenderer.material.mainTexture = upgradeTextures[textureIndex];
        }
    }

    // getter
    public int Level => level;
    public int MaxLevel => maxLevel;
    public int CurrentHealth => currentHealth;
    public bool CanUpgrade => level < maxLevel;
    public int crystalGeneration => crystalGenerationPerRound[level];
    public int RefundValue => refundValue[level];

    // GEN-5 / GEN-6
    public int UpgradeCost
    {
        get
        {
            if (!CanUpgrade)
            {
                throw new InvalidOperationException(
                    $"Generator '{name}' is already at max level ({maxLevel}), no upgrade cost defined.");
            }

            return upgradeCost[level];
        }
    }

    // setter (for testing purposes)
    public void SetCurrentHealth(int health)
    {
        currentHealth = health;
    }

    // Must be called before Awake (GameObject inactive) so the load-time assertion can be tested.
    public void SetConfiguration(int maxLevel, int[] totalHealth, int[] upgradeCost)
    {
        this.maxLevel = maxLevel;
        this.totalHealth = totalHealth;
        this.upgradeCost = upgradeCost;
    }
}
