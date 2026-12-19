using System.Collections;
using UnityEngine;

public class CoreBeacon : MonoBehaviour, IUpgradable
{
    [Header("General Stats")]
    [SerializeField] private int level = 0;
    [SerializeField] private int maxLevel = 2;
    [SerializeField] private int [] upgradeCost = { 25, 50 };

    [Header("Health Stats")]
    [SerializeField] private int[] totalHealth = { 200, 300, 500 };
    [SerializeField] private int currentHealth = 200;
    [SerializeField] private int [] healthRegenPerRound = { 50, 75, 100 };

    [Header("Global Shader & Particle Stats")]
    [SerializeField] private float[] levelRadii = { 1f, 3f, 5f };
    [SerializeField] private float radiusAnimationDuration = 0.75f;

    [SerializeField] private Transform fire;
    [SerializeField] private float[] fireScales = { 6.2f, 7.7f, 10f };

    [Header("Light Stats")]
    [SerializeField] private Light beaconLight;
    [SerializeField] private float[] lightRanges = { 8f, 11f, 15f };
    [SerializeField] private float[] lightIntensities = { 2f, 3.5f, 5f };
    [SerializeField] private float flickerAmount = 0.4f;
    [SerializeField] private float flickerSpeed = 1.2f;


    //----
    private bool isDestroyed;
    private float currentRadius;
    private float targetLightIntensity;
    private Vector3 baseFireScale = Vector3.one;
    private Coroutine radiusRoutine;

    private void Awake()
    {
        currentHealth = Mathf.Max(1, totalHealth[level]);

        if (fire != null)
        {
            baseFireScale = fire.localScale;
            fire.localScale = baseFireScale * fireScales[level];
        }

        currentRadius = levelRadii[level];
        Shader.SetGlobalVector("_Position", transform.position);
        Shader.SetGlobalFloat("_Radius", currentRadius);

        // light
        if (beaconLight == null)
        {
            beaconLight = GetComponentInChildren<Light>();
        }

        ApplyLightForLevel();
    }

    private void OnEnable()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnPhaseChanged += triggerRegenerate;
        }
    }

    private void OnDisable()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnPhaseChanged -= triggerRegenerate;
        }
    }

    private void Update()
    {
        if(isDestroyed) return;

        Shader.SetGlobalVector("_Position", transform.position);
        Shader.SetGlobalFloat("_Radius", currentRadius);

        UpdateLightFlicker();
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
    
    public void triggerRegenerate(gamePhase newPhase)
    {   
        if (newPhase == gamePhase.DefensivePhase) return;
        if (isDestroyed || currentHealth <= 0 || currentHealth >= totalHealth[level]) return;
        if (healthRegenPerRound == null || healthRegenPerRound.Length == 0) return;

        currentHealth = Mathf.Min(totalHealth[level], currentHealth + healthRegenPerRound[level]);
    }

    [ContextMenu("Test Upgrade")]
    public void Upgrade()
    {
        if (isDestroyed || level >= maxLevel) return;

        level++;
        currentHealth = Mathf.Max(1, totalHealth[level]);

        // fire scale
        if (fire != null)
        {
            fire.localScale = baseFireScale * fireScales[level];
        }

        // light scale
        ApplyLightForLevel();

        // smooth transition of shader to new level
        float targetRadius = levelRadii[level];

        if (radiusRoutine != null)
        {
            StopCoroutine(radiusRoutine);
        }

        radiusRoutine = StartCoroutine(AnimateRadius(targetRadius, radiusAnimationDuration));
    }


    private IEnumerator AnimateRadius(float targetRadius, float duration)
    {
        float startRadius = currentRadius;
        float elapsed = 0f;

        while(elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float smoothT = Mathf.SmoothStep(0f, 1f, t);
            currentRadius = Mathf.Lerp(startRadius, targetRadius, smoothT);
            yield return null;
        }

        currentRadius = targetRadius;
        radiusRoutine = null;
    }

    private void ApplyLightForLevel()
    {
        if (beaconLight == null) return;

        beaconLight.range = lightRanges[level];
        targetLightIntensity = lightIntensities[level];
        beaconLight.intensity = targetLightIntensity;
    }

    private void UpdateLightFlicker()
    {
        if (beaconLight == null) return;

        float noise = Mathf.PerlinNoise(0.37f, Time.time * flickerSpeed);
        float offset = (noise - 0.5f) * 2f * flickerAmount;
        beaconLight.intensity = Mathf.Max(0f, targetLightIntensity + offset);
    }
    
    public int CurrentHealth => currentHealth;
    public int UpgradeCost => upgradeCost[level];
    public bool CanUpgrade => level < maxLevel;
}