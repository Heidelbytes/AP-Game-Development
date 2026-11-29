using UnityEngine;

public class CoreBeacon : MonoBehaviour
{
    [Header("Health Settings")]
    [SerializeField] private int maxHealthPoints = 1000;
    [SerializeField] private int upgradeLevel = 0;
    [SerializeField] private int[] healthRegenPerRound = { 100, 150, 200 };

    private int beaconHealth;
    private bool isDestroyed;

    private void Awake()
    {
        maxHealthPoints = Mathf.Max(1, maxHealthPoints);
        beaconHealth = maxHealthPoints;

    }

    private void Start() 
    {   
        GameManager.Instance.triggerLossState();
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
        if (isDestroyed || enemy == null) return;

        int damage = Mathf.Max(0, enemy.attackDamage);
        beaconHealth = Mathf.Max(0, beaconHealth - damage);

        if (beaconHealth <= 0)
        {
            isDestroyed = true;

            if (GameManager.Instance != null)
            {
                GameManager.Instance.triggerLossState();
            }

            RuntimeNavMesh runtimeNav = FindObjectOfType<RuntimeNavMesh>();
            if (runtimeNav != null)
            {
                runtimeNav.BakeMapAtRuntime();
            }

            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }

    public int getBeaconHealth()
    {
        return beaconHealth;
    }

    public void triggerRegenerate()
    {
        if (isDestroyed || beaconHealth <= 0 || beaconHealth >= maxHealthPoints) return;
        if (healthRegenPerRound == null || healthRegenPerRound.Length == 0) return;

        int clampedIndex = Mathf.Clamp(upgradeLevel, 0, healthRegenPerRound.Length - 1);
        int regenAmount = Mathf.Max(0, healthRegenPerRound[clampedIndex]);

        beaconHealth = Mathf.Min(maxHealthPoints, beaconHealth + regenAmount);
    }

}