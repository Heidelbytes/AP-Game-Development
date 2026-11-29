using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

/// <summary>
/// PlayMode tests for SVP and CWP.
/// </summary>
public class WaveManagerPlayModeTests
{
    private const string CONTAINER_NAME = "--- Spawned Enemies ---";
    private const float ANGLE_TOLERANCE_DEG = 1f;

    private GameObject managerObject;
    private WaveManager manager;
    private GameObject groundObject;
    private GameObject prefabA;
    private GameObject prefabB;
    private NavMeshDataInstance navMeshInstance;

    [SetUp]
    public void SetUp()
    {
        managerObject = new GameObject("WaveManager Test");
        manager = managerObject.AddComponent<WaveManager>();

        // Create a large ground plane for the NavMesh
        groundObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
        groundObject.transform.localScale = new Vector3(100f, 2f, 100f);
        manager.planeRenderer = groundObject.GetComponent<MeshRenderer>();

        // Create two enemy prefabs for the tests
        prefabA = CreateInactivePrefab("EnemyA");
        prefabB = CreateInactivePrefab("EnemyB");
        manager.Prefabs = new List<EnemyPrefab>
        {
            new EnemyPrefab { name = "A", enemyPrefab = prefabA },
            new EnemyPrefab { name = "B", enemyPrefab = prefabB }
        };

        BuildNavMesh();
    }

    [TearDown]
    public void TearDown()
    {
        if (navMeshInstance.valid)
            NavMesh.RemoveNavMeshData(navMeshInstance);

        if (WaveManager.Instance == manager)
            WaveManager.Instance = null;

        Object.DestroyImmediate(managerObject);
        Object.DestroyImmediate(groundObject);
        Object.DestroyImmediate(prefabA);
        Object.DestroyImmediate(prefabB);

        GameObject container = GameObject.Find(CONTAINER_NAME);
        if (container != null)
            Object.DestroyImmediate(container);
    }

    // ------------------------------------------------------------------
    // SVP
    // ------------------------------------------------------------------

    [Test, Category("SVP_1")]
    public void Spawn_EnemiesAreOnNavMeshAtSpawnDistance()
    {
        manager.waves = new List<Wave> { CreateWave(SpawnAngleMode.FullCircle, 0f, ("A", 15)) };

        manager.SpawnEnemyWave(0);

        Transform container = GameObject.Find(CONTAINER_NAME).transform;
        Assert.AreEqual(15, container.childCount);

        foreach (Transform enemy in container)
        {
            //SamplePosition returns true if the position is on the NavMesh, false otherwise.
            Assert.IsTrue(NavMesh.SamplePosition(enemy.position, out _, 0.1f, NavMesh.AllAreas),
                "Enemy is not on the NavMesh");

            float distance = new Vector2(enemy.position.x, enemy.position.z).magnitude;
            Assert.AreEqual(WaveManager.SPAWN_DISTANCE, distance, WaveManager.SPAWN_TOLERANCE);
        }
    }

    [Test, Category("SVP_2")]
    public void Spawn_NoValidPosition_SkipsEnemyAndLogsWarning()
    {
        NavMesh.RemoveNavMeshData(navMeshInstance);
        navMeshInstance = default;
        manager.waves = new List<Wave> { CreateWave(SpawnAngleMode.FullCircle, 0f, ("A", 1)) };

        LogAssert.Expect(LogType.Warning, new Regex("No valid spawn position"));
        int spawned = manager.SpawnEnemyWave(0);

        Assert.AreEqual(0, spawned);
    }

    // ------------------------------------------------------------------
    // CWP
    // ------------------------------------------------------------------

    [Test, Category("CWP_1")]
    public void Wave_SpawnsExactAmountAndTypePerGroup()
    {
        manager.waves = new List<Wave>
        {
            CreateWave(SpawnAngleMode.FullCircle, 0f,
                ("A", 4), ("B", 7), ("A", 0), ("Unknown", 3))
        };

        LogAssert.Expect(LogType.Warning, new Regex("No prefab found"));
        int spawned = manager.SpawnEnemyWave(0);

        Transform container = GameObject.Find(CONTAINER_NAME).transform;
        Assert.AreEqual(11, spawned);
        Assert.AreEqual(4, CountChildrenStartingWith(container, "EnemyA"));
        Assert.AreEqual(7, CountChildrenStartingWith(container, "EnemyB"));
    }

    [Test, Category("CWP_2")]
    public void Wave_EnemiesAreChildrenOfContainerUnderManager()
    {
        manager.waves = new List<Wave> { CreateWave(SpawnAngleMode.FullCircle, 0f, ("A", 3)) };

        manager.SpawnEnemyWave(0);

        GameObject container = GameObject.Find(CONTAINER_NAME);
        Assert.IsNotNull(container, "Container was not created");
        Assert.AreEqual(managerObject.transform, container.transform.parent);
        Assert.AreEqual(3, container.transform.childCount);
    }

    [Test, Category("CWP_3")]
    public void Wave_FullCircle_EnemiesSpreadAroundCenter()
    {
        manager.waves = new List<Wave> { CreateWave(SpawnAngleMode.FullCircle, 0f, ("A", 40)) };

        manager.SpawnEnemyWave(0);

        bool left = false, right = false, up = false, down = false;
        foreach (Transform enemy in GameObject.Find(CONTAINER_NAME).transform)
        {
            left |= enemy.position.x < 0f;
            right |= enemy.position.x > 0f;
            down |= enemy.position.z < 0f;
            up |= enemy.position.z > 0f;
        }

        Assert.IsTrue(left && right && up && down, "Enemies do not cover all directions");
    }

    [TestCase(90f)]
    [TestCase(0f)]
    [TestCase(450f)] // normalized to 90 degrees
    [Category("CWP_4")]
    public void Wave_OneDirection_EnemiesStayWithinArc(float targetAngle)
    {
        manager.waves = new List<Wave> { CreateWave(SpawnAngleMode.OneDirection, targetAngle, ("A", 30)) };

        manager.SpawnEnemyWave(0);

        Transform container = GameObject.Find(CONTAINER_NAME).transform;
        Assert.AreEqual(30, container.childCount);

        foreach (Transform enemy in container)
        {
            float angle = Mathf.Atan2(enemy.position.z, enemy.position.x) * Mathf.Rad2Deg;
            float deviation = Mathf.Abs(Mathf.DeltaAngle(angle, targetAngle));

            Assert.LessOrEqual(deviation, WaveManager.HALF_ARC_DEGREES + ANGLE_TOLERANCE_DEG);
        }
    }

    // ------------------------------------------------------------------
    // Helpers
    // ------------------------------------------------------------------

    private static GameObject CreateInactivePrefab(string prefabName)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        go.name = prefabName;
        go.SetActive(false);
        return go;
    }

    private static Wave CreateWave(SpawnAngleMode mode, float targetAngle, params (string name, int amount)[] groups)
    {
        var list = new List<EnemyGroup>();
        foreach (var g in groups)
            list.Add(new EnemyGroup { name = g.name, amount = g.amount });

        return new Wave { angleMode = mode, targetDirectionAngle = targetAngle, enemyGroups = list };
    }

    private static int CountChildrenStartingWith(Transform parent, string prefix)
    {
        int count = 0;
        foreach (Transform child in parent)
        {
            if (child.name.StartsWith(prefix))
                count++;
        }
        return count;
    }

    private void BuildNavMesh()
    {
        var sources = new List<NavMeshBuildSource>();
        var bounds = new Bounds(Vector3.zero, new Vector3(200f, 50f, 200f));

        NavMeshBuilder.CollectSources(bounds, ~0, NavMeshCollectGeometry.PhysicsColliders, 0,
            new List<NavMeshBuildMarkup>(), sources);

        NavMeshData data = NavMeshBuilder.BuildNavMeshData(
            NavMesh.GetSettingsByID(0), sources, bounds, Vector3.zero, Quaternion.identity);

        navMeshInstance = NavMesh.AddNavMeshData(data);
    }
}
