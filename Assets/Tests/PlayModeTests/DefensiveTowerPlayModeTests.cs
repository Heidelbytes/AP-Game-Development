using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

/// <summary>
/// PlayMode tests for the requirement "Defensive Tower" (DT-4 to DT-12).
/// One test per acceptance criterion; the category is the criterion ID.
///
/// Test world: ground cube 100 x 2 x 100 with its top surface at y = 0 and a runtime NavMesh, so that
/// EnemyAI (RequireComponent NavMeshAgent) can be created. Enemies have speed 0 and no tower is tagged
/// "DefensiveTower", so they stay LocatingTarget and never move or attack. Enemy HP is read via
/// EnemyAI.CurrentHealth; the tests never call TakeDamage themselves.
/// Expected values are literals on purpose (do not read them from the code under test).
/// The tower uses the default configuration of the class (stands in for the prefab values).
/// </summary>
public class DefensiveTowerPlayModeTests
{
    private const float ATTACK_COOLDOWN = 0.5f;
    private const float TIMING_TOLERANCE = 0.1f;
    private const int ENEMY_HEALTH = 1000; // high enough that no enemy dies during a test

    private readonly List<GameObject> created = new List<GameObject>();
    private NavMeshDataInstance navMeshInstance;

    [SetUp]
    public void SetUp()
    {
        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ground.name = "Ground";
        ground.transform.position = new Vector3(0f, -1f, 0f);
        ground.transform.localScale = new Vector3(100f, 2f, 100f);
        created.Add(ground);

        BuildNavMesh();
    }

    [TearDown]
    public void TearDown()
    {
        if (navMeshInstance.valid)
            NavMesh.RemoveNavMeshData(navMeshInstance);

        foreach (GameObject go in created)
        {
            if (go != null)
                Object.DestroyImmediate(go);
        }
        created.Clear();
    }

    // ------------------------------------------------------------------
    // DT-4
    // ------------------------------------------------------------------

    [UnityTest, Category("DT_4")]
    public IEnumerator Targeting_NoEnemy_StaysIdle()
    {
        DefensiveTower tower = CreateTower();

        for (int i = 0; i < 10; i++)
        {
            yield return null;
            Assert.AreEqual(DefensiveTower.TowerState.Idle, tower.CurrentState);
        }
    }

    [UnityTest, Category("DT_4")]
    public IEnumerator Targeting_EnemyOutOfRange_StaysIdle_ThenAttacksWhenEnemyEntersRange()
    {
        DefensiveTower tower = CreateTower();
        EnemyAI enemy = CreateEnemy(new Vector3(11f, 0f, 0f));

        for (int i = 0; i < 10; i++)
        {
            yield return null;
            Assert.AreEqual(DefensiveTower.TowerState.Idle, tower.CurrentState);
        }

        // The search is repeated every frame: once the enemy is in range the tower picks it up.
        enemy.GetComponent<NavMeshAgent>().Warp(new Vector3(9f, 0f, 0f));
        yield return null;
        yield return null;

        Assert.AreEqual(DefensiveTower.TowerState.Attacking, tower.CurrentState);
    }

    // ------------------------------------------------------------------
    // DT-5
    // ------------------------------------------------------------------

    [UnityTest, Category("DT_5")]
    public IEnumerator Attack_DealsExactlyOneHitAfterCooldown()
    {
        DefensiveTower tower = CreateTower();
        EnemyAI enemy = CreateEnemy(new Vector3(5f, 0f, 0f));

        yield return WaitFor(() => tower.CurrentState == DefensiveTower.TowerState.Attacking, 2f);
        Assert.AreEqual(DefensiveTower.TowerState.Attacking, tower.CurrentState);
        float start = Time.time;

        yield return WaitFor(() => enemy.CurrentHealth < ENEMY_HEALTH, 2f);
        float timeToHit = Time.time - start;

        Assert.AreEqual(ENEMY_HEALTH - 25, enemy.CurrentHealth);
        Assert.AreEqual(ATTACK_COOLDOWN, timeToHit, TIMING_TOLERANCE);

        // 0.2 s after the first hit: still the same cycle, so no second hit.
        yield return new WaitForSeconds(0.2f);
        Assert.AreEqual(ENEMY_HEALTH - 25, enemy.CurrentHealth);
    }

    // ------------------------------------------------------------------
    // DT-6
    // ------------------------------------------------------------------

    [UnityTest, Category("DT_6")]
    public IEnumerator Attack_TargetLeavesRangeBeforeHit_NoDamage_StateIdle()
    {
        DefensiveTower tower = CreateTower();
        EnemyAI enemy = CreateEnemy(new Vector3(5f, 0f, 0f));

        yield return WaitFor(() => tower.CurrentState == DefensiveTower.TowerState.Attacking, 2f);
        Assert.AreEqual(DefensiveTower.TowerState.Attacking, tower.CurrentState);

        enemy.GetComponent<NavMeshAgent>().Warp(new Vector3(20f, 0f, 0f));

        yield return new WaitForSeconds(0.8f);

        Assert.AreEqual(ENEMY_HEALTH, enemy.CurrentHealth);
        Assert.AreEqual(DefensiveTower.TowerState.Idle, tower.CurrentState);
    }

    [UnityTest, Category("DT_6")]
    public IEnumerator Attack_TargetLeavesRange_SelectsNewTarget()
    {
        DefensiveTower tower = CreateTower();
        EnemyAI first = CreateEnemy(new Vector3(5f, 0f, 0f));
        EnemyAI second = CreateEnemy(new Vector3(8f, 0f, 0f));

        yield return WaitFor(() => tower.CurrentState == DefensiveTower.TowerState.Attacking, 2f);
        first.GetComponent<NavMeshAgent>().Warp(new Vector3(20f, 0f, 0f));

        yield return WaitFor(() => second.CurrentHealth < ENEMY_HEALTH, 3f);

        Assert.AreEqual(ENEMY_HEALTH, first.CurrentHealth);
        Assert.AreEqual(ENEMY_HEALTH - 25, second.CurrentHealth);
    }

    [UnityTest, Category("DT_6")]
    public IEnumerator Attack_TargetDestroyedBeforeHit_NoExceptionAndStateIdle()
    {
        DefensiveTower tower = CreateTower();
        EnemyAI enemy = CreateEnemy(new Vector3(5f, 0f, 0f));

        yield return WaitFor(() => tower.CurrentState == DefensiveTower.TowerState.Attacking, 2f);
        Assert.AreEqual(DefensiveTower.TowerState.Attacking, tower.CurrentState);

        Object.DestroyImmediate(enemy.gameObject); // an exception in the tower would fail the test

        yield return new WaitForSeconds(0.8f);

        Assert.AreEqual(DefensiveTower.TowerState.Idle, tower.CurrentState);
    }

    // ------------------------------------------------------------------
    // DT-7
    // ------------------------------------------------------------------

    [UnityTest, Category("DT_7")]
    public IEnumerator Attack_SecondHitOneCooldownAfterFirst_OnSameTarget()
    {
        DefensiveTower tower = CreateTower();
        EnemyAI enemy = CreateEnemy(new Vector3(5f, 0f, 0f));

        yield return WaitFor(() => enemy.CurrentHealth < ENEMY_HEALTH, 3f);
        float firstHit = Time.time;

        yield return WaitFor(() => enemy.CurrentHealth <= ENEMY_HEALTH - 50, 2f);

        Assert.AreEqual(ENEMY_HEALTH - 50, enemy.CurrentHealth);
        Assert.AreEqual(ATTACK_COOLDOWN, Time.time - firstHit, TIMING_TOLERANCE);
        Assert.AreEqual(DefensiveTower.TowerState.Attacking, tower.CurrentState);
    }

    // ------------------------------------------------------------------
    // DT-8
    // ------------------------------------------------------------------

    [Test, Category("DT_8")]
    public void Init_AfterAwake_LevelZeroAndFullHealth()
    {
        DefensiveTower tower = CreateTower();

        Assert.AreEqual(0, tower.Level);
        Assert.AreEqual(100, tower.CurrentHealth);
    }

    // ------------------------------------------------------------------
    // DT-9
    // ------------------------------------------------------------------

    [Test, Category("DT_9")]
    public void Upgrade_BelowMaxLevel_IncreasesLevelAndHealsFully()
    {
        DefensiveTower tower = CreateTower();
        tower.SetCurrentHealth(40);

        tower.Upgrade();

        Assert.AreEqual(1, tower.Level);
        Assert.AreEqual(150, tower.CurrentHealth);
        Assert.AreEqual(50, tower.AttackDamage);

        tower.SetCurrentHealth(1);
        tower.Upgrade();

        Assert.AreEqual(2, tower.Level);
        Assert.AreEqual(200, tower.CurrentHealth);
        Assert.AreEqual(75, tower.AttackDamage);
    }

    [Test, Category("DT_9")]
    public void AttackDamage_Level0_Is25()
    {
        DefensiveTower tower = CreateTower();

        Assert.AreEqual(25, tower.AttackDamage);
    }

    // ------------------------------------------------------------------
    // DT-10
    // ------------------------------------------------------------------

    [Test, Category("DT_10")]
    public void Upgrade_AtMaxLevel_ChangesNothingAndThrowsNoException()
    {
        DefensiveTower tower = CreateTower();
        tower.Upgrade();
        tower.Upgrade();
        tower.SetCurrentHealth(77);

        Assert.DoesNotThrow(() => tower.Upgrade());

        Assert.AreEqual(2, tower.Level);
        Assert.AreEqual(77, tower.CurrentHealth);
    }

    [Test, Category("DT_10")]
    public void CanUpgrade_IsTrueOnlyBelowMaxLevel()
    {
        DefensiveTower tower = CreateTower();

        Assert.IsTrue(tower.CanUpgrade);
        tower.Upgrade();
        Assert.IsTrue(tower.CanUpgrade);
        tower.Upgrade();
        Assert.IsFalse(tower.CanUpgrade);
    }

    // ------------------------------------------------------------------
    // DT-11
    // ------------------------------------------------------------------

    [Test, Category("DT_11")]
    public void UpgradeCost_BelowMaxLevel_ReturnsCostOfCurrentLevel()
    {
        DefensiveTower tower = CreateTower();

        Assert.AreEqual(10, tower.UpgradeCost);
        tower.Upgrade();
        Assert.AreEqual(20, tower.UpgradeCost);
    }

    [Test, Category("DT_11")]
    public void UpgradeCost_AtMaxLevel_ThrowsInvalidOperationExceptionAndChangesNoState()
    {
        DefensiveTower tower = CreateTower();
        tower.Upgrade();
        tower.Upgrade();

        Assert.Throws<InvalidOperationException>(() => { int cost = tower.UpgradeCost; });

        Assert.AreEqual(2, tower.Level);
        Assert.AreEqual(200, tower.CurrentHealth);
    }

    // ------------------------------------------------------------------
    // DT-12
    // ------------------------------------------------------------------

    [Test, Category("DT_12")]
    public void Config_WrongArrayLengths_TriggersAssertionAtLoadTime()
    {
        LogAssert.Expect(LogType.Assert, new System.Text.RegularExpressions.Regex("Invalid defensive tower configuration.*"));

        GameObject go = new GameObject("InvalidConfigTower");
        go.SetActive(false);
        created.Add(go);

        DefensiveTower tower = go.AddComponent<DefensiveTower>();
        // maxLevel 2 expects 3 health entries, 3 damage entries and 2 upgrade costs.
        tower.SetConfiguration(2, new[] { 100, 150 }, new[] { 10, 20 }, new[] { 25, 50, 75 });

        go.SetActive(true);
    }

    [Test, Category("DT_12")]
    public void Config_NonPositiveCooldown_TriggersAssertionAtLoadTime()
    {
        LogAssert.Expect(LogType.Assert, new System.Text.RegularExpressions.Regex("Invalid defensive tower configuration.*"));

        GameObject go = new GameObject("InvalidCooldownTower");
        go.SetActive(false);
        created.Add(go);

        DefensiveTower tower = go.AddComponent<DefensiveTower>();
        tower.SetAttackCooldown(0f);

        go.SetActive(true);
    }

    [Test, Category("DT_12")]
    public void Config_NonPositiveRange_TriggersAssertionAtLoadTime()
    {
        LogAssert.Expect(LogType.Assert, new System.Text.RegularExpressions.Regex("Invalid defensive tower configuration.*"));

        GameObject go = new GameObject("InvalidRangeTower");
        go.SetActive(false);
        created.Add(go);

        DefensiveTower tower = go.AddComponent<DefensiveTower>();
        tower.SetAttackRange(0f);

        go.SetActive(true);
    }

    // ------------------------------------------------------------------
    // Helpers
    // ------------------------------------------------------------------

    private static IEnumerator WaitFor(Func<bool> condition, float timeoutSeconds)
    {
        float end = Time.time + timeoutSeconds;
        while (!condition() && Time.time < end)
            yield return null;
    }

    /// <summary>
    /// Creates a tower at the origin with the default configuration of the class (not tagged, so enemies ignore it).
    /// </summary>
    private DefensiveTower CreateTower()
    {
        var go = new GameObject("Tower");
        go.transform.position = Vector3.zero;
        created.Add(go);
        return go.AddComponent<DefensiveTower>();
    }

    /// <summary>
    /// Creates a stationary enemy (speed 0) tagged "Enemy" with high health.
    /// </summary>
    private EnemyAI CreateEnemy(Vector3 groundPosition)
    {
        var go = new GameObject("Enemy");
        go.SetActive(false);
        go.tag = "Enemy";
        go.transform.position = groundPosition;

        EnemyAI enemy = go.AddComponent<EnemyAI>();
        go.GetComponent<NavMeshAgent>().speed = 0f;
        enemy.SetCurrentHealth(ENEMY_HEALTH);

        created.Add(go);
        go.SetActive(true);
        return enemy;
    }

    private void BuildNavMesh()
    {
        Physics.SyncTransforms();

        var sources = new List<NavMeshBuildSource>();
        var bounds = new Bounds(Vector3.zero, new Vector3(200f, 50f, 200f));

        NavMeshBuilder.CollectSources(bounds, ~0, NavMeshCollectGeometry.PhysicsColliders, 0,
            new List<NavMeshBuildMarkup>(), sources);

        NavMeshData data = NavMeshBuilder.BuildNavMeshData(
            NavMesh.GetSettingsByID(0), sources, bounds, Vector3.zero, Quaternion.identity);

        navMeshInstance = NavMesh.AddNavMeshData(data);
    }
}
