using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Controls how enemies are distributed around the Core Beacon.
/// </summary>
public enum SpawnAngleMode
{
    FullCircle,   // 360 degrees around the Core Beacon
    OneDirection  // arc of 2 * HALF_ARC_DEGREES around targetDirectionAngle
}

/// <summary>
/// Links an enemy type name to the prefab that is spawned for it.
/// </summary>
[System.Serializable]
public class EnemyPrefab
{
    public string name;
    public GameObject enemyPrefab;
}

/// <summary>
/// One enemy type and how many of it spawn in a wave.
/// </summary>
[System.Serializable]
public class EnemyGroup
{
    public string name;
    public int amount;
}

/// <summary>
/// One configured wave.
/// </summary>
[System.Serializable]
public class Wave
{
    public List<EnemyGroup> enemyGroups;
    public SpawnAngleMode angleMode;
    public float targetDirectionAngle;
}

/// <summary>
/// Spawns enemy waves around the Core Beacon on valid NavMesh positions.
/// Requirements: "Spawning on valid positions" (SVP), "Correct wave properties" (CWP).
/// </summary>
public class WaveManager : MonoBehaviour
{
    /// <summary>Singleton access, used by the GameManager. Set in Awake.</summary>
    public static WaveManager Instance;

    /// <summary>Name of the hierarchy container that parents all spawned enemies.</summary>
    public const string CONTAINER_NAME = "--- Spawned Enemies ---";

    /// <summary>Distance from the Core Beacon where enemies are spawned.</summary>
    public const float SPAWN_DISTANCE = 10f;

    /// <summary>Allowed deviation from SPAWN_DISTANCE, also the NavMesh search radius.</summary>
    public const float SPAWN_TOLERANCE = 1f;

    /// <summary>Attempts with a new random angle per enemy.</summary>
    public const int MAX_SPAWN_ATTEMPTS = 10;

    /// <summary>Half opening angle of the arc in mode OneDirection.</summary>
    public const float HALF_ARC_DEGREES = 45f;

    public MeshRenderer planeRenderer;

    [Header("Enemy Waves")]
    public List<Wave> waves = new List<Wave>();

    [Header("Enemy Prefabs")]
    public List<EnemyPrefab> Prefabs = new List<EnemyPrefab>();

    // ------------------------------------------------------------------
    // Unity lifecycle
    // ------------------------------------------------------------------

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (planeRenderer == null)
        {
            GameObject groundPlane = GameObject.Find("GroundPlane");
            if (groundPlane != null)
                planeRenderer = groundPlane.GetComponent<MeshRenderer>();
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    // ------------------------------------------------------------------
    // Angle range (pure function, EditMode tests)
    // ------------------------------------------------------------------

    /// <summary>
    /// Returns the range of spawn angles in radians for the given mode.
    /// FullCircle: 0 to 2*PI. OneDirection: targetDirectionAngle +/- HALF_ARC_DEGREES.
    /// </summary>
    /// <param name="mode">Angle mode of the wave.</param>
    /// <param name="targetDirectionAngle">Center of the arc in degrees (0 = +X, 90 = +Z); any value is normalized to 0..360.</param>
    public static (float min, float max) GetSpawnAngleRange(SpawnAngleMode mode, float targetDirectionAngle)
    {
        if (mode == SpawnAngleMode.FullCircle)
            return (0f, 2f * Mathf.PI);

        float centerRad = Mathf.Repeat(targetDirectionAngle, 360f) * Mathf.Deg2Rad;
        float halfSpanRad = HALF_ARC_DEGREES * Mathf.Deg2Rad;
        return (centerRad - halfSpanRad, centerRad + halfSpanRad);
    }

    // ------------------------------------------------------------------
    // Spawning
    // ------------------------------------------------------------------

    /// <summary>
    /// Spawns all enemy groups of the given wave.
    /// </summary>
    /// <param name="waveNumber">Index into <see cref="waves"/>.</param>
    /// <returns>Number of enemies that were actually spawned.</returns>
    public int SpawnEnemyWave(int waveNumber)
    {
        if (!TryGetWave(waveNumber, out Wave wave))
            return 0;

        Transform container = GetSpawnContainer();
        float groundY = planeRenderer.bounds.max.y;
        var (minRad, maxRad) = GetSpawnAngleRange(wave.angleMode, wave.targetDirectionAngle);

        int spawned = 0;
        foreach (EnemyGroup group in wave.enemyGroups)
            spawned += SpawnGroup(group, minRad, maxRad, groundY, container);

        return spawned;
    }

    /// <summary>
    /// Validates configuration and wave index; logs the reason if invalid.
    /// </summary>
    private bool TryGetWave(int waveNumber, out Wave wave)
    {
        wave = null;

        if (waves == null || planeRenderer == null || SPAWN_DISTANCE <= 0f)
        {
            Debug.LogError("WaveManager: waves, ground plane or SPAWN_DISTANCE (> 0) are not set up!");
            return false;
        }
        if (waveNumber < 0 || waveNumber >= waves.Count)
        {
            Debug.LogError("WaveManager: wave number out of range: " + waveNumber);
            return false;
        }

        wave = waves[waveNumber];
        if (wave == null || wave.enemyGroups == null)
        {
            Debug.LogWarning("WaveManager: wave " + waveNumber + " has no data or no enemy groups.");
            return false;
        }
        return true;
    }

    /// <summary>
    /// Spawns one enemy group and returns how many enemies were actually created.
    /// </summary>
    private int SpawnGroup(EnemyGroup group, float minRad, float maxRad, float groundY, Transform container)
    {
        if (group == null || group.amount <= 0)
            return 0;

        GameObject prefab = GetPrefab(group.name);
        if (prefab == null)
        {
            Debug.LogWarning("WaveManager: No prefab found for enemy type '" + group.name + "'.");
            return 0;
        }

        int spawned = 0;
        for (int i = 0; i < group.amount; i++)
        {
            if (TrySpawnEnemy(prefab, minRad, maxRad, groundY, container))
                spawned++;
        }
        return spawned;
    }

    /// <summary>
    /// Spawns a single enemy on a valid position; skips it (with warning) if none is found.
    /// </summary>
    private bool TrySpawnEnemy(GameObject prefab, float minRad, float maxRad, float groundY, Transform container)
    {
        if (!TryFindSpawnPosition(minRad, maxRad, groundY, out Vector3 position))
        {
            Debug.LogWarning("WaveManager: No valid spawn position found after "
                             + MAX_SPAWN_ATTEMPTS + " attempts, enemy skipped.");
            return false;
        }

        GameObject enemy = Instantiate(prefab, position, Quaternion.identity, container);
        enemy.transform.LookAt(new Vector3(0f, position.y, 0f)); // face the Core Beacon, not tested
        return true;
    }

    /// <summary>
    /// Tries random angles until a point is found that is on the NavMesh
    /// and horizontally SPAWN_DISTANCE +/- SPAWN_TOLERANCE away from (0, 0).
    /// </summary>
    private bool TryFindSpawnPosition(float minRad, float maxRad, float groundY, out Vector3 position)
    {
        for (int attempt = 0; attempt < MAX_SPAWN_ATTEMPTS; attempt++)
        {
            float angle = Random.Range(minRad, maxRad);
            var candidate = new Vector3(Mathf.Cos(angle) * SPAWN_DISTANCE, groundY, Mathf.Sin(angle) * SPAWN_DISTANCE);

            if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, SPAWN_TOLERANCE, NavMesh.AllAreas)
                && IsAtSpawnDistance(hit.position))
            {
                position = hit.position;
                return true;
            }
        }

        position = Vector3.zero;
        return false;
    }

    /// <summary>
    /// True if the horizontal distance to (0, 0) is within SPAWN_DISTANCE +/- SPAWN_TOLERANCE.
    /// </summary>
    static private bool IsAtSpawnDistance(Vector3 position)
    {
        float horizontalDistance = new Vector2(position.x, position.z).magnitude;
        return Mathf.Abs(horizontalDistance - SPAWN_DISTANCE) <= SPAWN_TOLERANCE;
    }

    // ------------------------------------------------------------------
    // Helpers
    // ------------------------------------------------------------------

    /// <summary>
    /// Returns the container under this manager that parents all spawned enemies; creates it if missing.
    /// </summary>
    private Transform GetSpawnContainer()
    {
        Transform container = transform.Find(CONTAINER_NAME);
        if (container != null)
            return container;

        var go = new GameObject(CONTAINER_NAME);
        go.transform.SetParent(transform, false);
        return go.transform;
    }

    /// <summary>
    /// Finds the prefab for an enemy type name, or null if there is none.
    /// </summary>
    private GameObject GetPrefab(string enemyName)
    {
        if (string.IsNullOrEmpty(enemyName) || Prefabs == null)
            return null;

        foreach (EnemyPrefab entry in Prefabs)
        {
            if (entry != null && entry.name == enemyName)
                return entry.enemyPrefab;
        }
        return null;
    }



    public Dictionary<string, int> GetActiveEnemyCountByPrefix(IEnumerable<string> prefixes)
    {
        var counts = new Dictionary<string, int>();
        
        foreach (string prefix in prefixes)
        {
            counts[prefix] = 0;
        }

        Transform container = transform.Find(CONTAINER_NAME);
        if (container == null)
            return counts;

        foreach (Transform child in container)
        {
            if (child == null || !child.gameObject.activeInHierarchy)
                continue;

            foreach (string prefix in prefixes)
            {
                if (child.name.StartsWith(prefix))
                {
                    counts[prefix]++;
                    break;
                }
            }
        }

        return counts;
    }

}