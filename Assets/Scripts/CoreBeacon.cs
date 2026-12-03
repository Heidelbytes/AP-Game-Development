using UnityEngine;

public class CoreBeacon : MonoBehaviour
{
    [Header("General Stats")]
    [SerializeField] private int level = 0;
    [SerializeField] private int maxLevel = 2;
    [SerializeField] private int [] upgradeCost = { 25, 50 };

    [Header("Health Stats")]
    [SerializeField] private int[] totalHealth = { 200, 300, 500 };
    [SerializeField] private int currentHealth = 200;
    [SerializeField] private int [] healthRegenPerRound = { 50, 75, 100 };

    //----
    private bool isDestroyed;

    private void Awake()
    {
        currentHealth = Mathf.Max(1, totalHealth[level]);
    }

    private void OnEnable()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnDefensivePhaseEnded += triggerRegenerate;
        }
    }

    private void OnDisable()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnDefensivePhaseEnded -= triggerRegenerate;
        }
    }

    public void TakeDamage(EnemyAI enemy)
    {
        if (isDestroyed || currentHealth <= 0 || enemy == null) return;

        currentHealth = Mathf.Max(0, currentHealth - enemy.AttackDamage);

        if (currentHealth <= 0)
        {
            isDestroyed = true;

            if (GameManager.Instance != null)
            {
                GameManager.Instance.triggerLossState();
            }

            RuntimeNavMesh runtimeNav = Object.FindAnyObjectByType<RuntimeNavMesh>();
            if (runtimeNav != null)
            {
                runtimeNav.BakeMapAtRuntime();
            }

            gameObject.SetActive(false);
            if (Application.isPlaying)
            {
                Destroy(gameObject);
            }
        }
    }
    
    public void triggerRegenerate()
    {
        if (isDestroyed || currentHealth <= 0 || currentHealth >= totalHealth[level]) return;
        if (healthRegenPerRound == null || healthRegenPerRound.Length == 0) return;

        int clampedIndex = Mathf.Clamp(level, 0, healthRegenPerRound.Length - 1);
        int regenAmount = Mathf.Max(0, healthRegenPerRound[clampedIndex]);

        currentHealth = Mathf.Min(totalHealth[level], currentHealth + regenAmount);
    }

    public void Upgrade()
    {
        if (isDestroyed || level >= maxLevel) return;

        level++;
        currentHealth = Mathf.Max(1, totalHealth[level]);
    }
    
    //getter
    public int CurrentHealth => currentHealth;
    public int UpgradeCost => upgradeCost[level];
}