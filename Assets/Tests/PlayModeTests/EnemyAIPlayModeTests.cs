using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

/// <summary>
/// PlayMode tests for the requirements
///   "Enemy pathfinding and targeting" (ETP), "Walking towards target" (WTT) and
///   "Enemy attacking and cooldowns" (EAC).
/// One test per acceptance criterion; the category is the criterion ID.
///
/// Test world: ground cube 100 x 2 x 100 with its top surface at y = 0 (EnemyAI.LateUpdate forces y = 0),
/// a runtime NavMesh built from all physics colliders AFTER the buildings were placed, so buildings
/// are obstacles like in the game. Buildings are 2 x 2 x 2 cubes (tag "DefensiveTower") with a DefensiveTower.
/// (-) Damage is checked via DefensiveTower.CurrentHealth; the tests never call TakeDamage themselves.
/// Expected values are literals on purpose (do not read them from the code under test).
///
/// Not covered by a test (see requirement notes):
///  - EAC-1 "Animator attack trigger fired exactly once": an Animator without controller cannot be observed.
///    Verified by code review.
///  - EAC-4 "no damage dealt": the target no longer exists, so its health cannot be read. The test checks
///    that no exception occurs (an exception fails the test automatically) and the timing of the state change.
///  - The Animator has no controller in this test world, so Unity logs warnings about missing parameters.
///    Warnings do not fail a test.
/// </summary>
public class EnemyAIPlayModeTests
{
    // Enemy configuration of the test world (stands in for the prefab values).
    private const float MOVEMENT_SPEED = 10f;
    private const float ATTACK_RANGE = 2f;
    private const float TIME_TILL_HIT = 0.5f;
    private const float TOTAL_ATTACK_ANIMATION_TIME = 1.2f;
    private const float ATTACK_COOLDOWN = 1.5f;
    private const int ATTACK_DAMAGE = 10;

    // Literal expectations.
    private const float CYCLE_DURATION = 1.5f;        // max(1.2, 1.5)
    private const float DESTINATION_TOLERANCE = 0.2f; // Data Dictionary
    private const float TIMING_TOLERANCE = 0.1f;      // slack for frame hiccups in the editor
    private const int TOWER_HEALTH = 1000;            // high enough that no tower dies during a test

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
    // ETP
    // ------------------------------------------------------------------

    [UnityTest, Category("ETP_2")]
    public IEnumerator Targeting_DestinationIsClosestPointOnBounds_StateIsMoving()
    {
        CreateBuilding(new Vector3(20f, 0f, 0f)); // cube spans x = 19 .. 21
        BuildNavMesh();
        EnemyAI enemy = CreateEnemy(Vector3.zero);
        NavMeshAgent agent = enemy.GetComponent<NavMeshAgent>();

        yield return null;

        Assert.AreEqual(EnemyAI.EnemyState.Moving, enemy.CurrentState);

        // Closest point on the cube bounds from origin is (19, 0, 0), snapped onto the NavMesh.
        var boundsEdgePoint = new Vector3(19f, 0f, 0f);
        NavMeshHit navHit;
        Vector3 expectedDestination = NavMesh.SamplePosition(boundsEdgePoint, out navHit, 2f, NavMesh.AllAreas)
            ? navHit.position
            : boundsEdgePoint;

        float deviation = Vector3.Distance(expectedDestination, agent.destination);
        Assert.LessOrEqual(deviation, DESTINATION_TOLERANCE,
            "Destination deviates " + deviation + " from the NavMesh-projected bounds point (agent.destination = "
            + agent.destination + ", expected = " + expectedDestination + ")");
    }

    [UnityTest, Category("ETP_3")]
    public IEnumerator Targeting_NoCandidate_StaysInLocatingTarget()
    {
        BuildNavMesh();
        EnemyAI enemy = CreateEnemy(Vector3.zero);
        NavMeshAgent agent = enemy.GetComponent<NavMeshAgent>();

        for (int i = 0; i < 10; i++)
        {
            yield return null;
            Assert.AreEqual(EnemyAI.EnemyState.LocatingTarget, enemy.CurrentState);
        }

        Assert.IsFalse(agent.hasPath);
    }

    // ------------------------------------------------------------------
    // WTT
    // ------------------------------------------------------------------

    [UnityTest, Category("WTT_1")]
    public IEnumerator Walking_ArrivesInTimeAndIsNotStoppedWhileMoving()
    {
        CreateBuilding(new Vector3(30f, 0f, 0f)); // cube spans x = 29 .. 31
        BuildNavMesh();
        EnemyAI enemy = CreateEnemy(new Vector3(-10f, 0f, 0f));
        NavMeshAgent agent = enemy.GetComponent<NavMeshAgent>();

        // Path length to the bounds edge: 29 - (-10) = 39 m. Limit: 39 / 10 + 2 s.
        const float PATH_LENGTH = 39f;
        float limit = PATH_LENGTH / MOVEMENT_SPEED + 2f;
        float start = Time.time;

        yield return null; // first Update: state becomes Moving
        Assert.AreEqual(EnemyAI.EnemyState.Moving, enemy.CurrentState);

        while (enemy.CurrentState == EnemyAI.EnemyState.Moving && Time.time - start < limit + 1f)
        {
            Assert.IsFalse(agent.isStopped, "Agent must not be stopped while Moving");
            yield return null;
        }

        float elapsed = Time.time - start;
        Assert.AreEqual(EnemyAI.EnemyState.Attacking, enemy.CurrentState, "Enemy did not arrive");
        Assert.LessOrEqual(elapsed, limit);
        Assert.LessOrEqual(agent.remainingDistance, agent.stoppingDistance + 0.05f);
    }

    [UnityTest, Category("WTT_2")]
    public IEnumerator Walking_TargetDestroyed_ChangesToLocatingTarget()
    {
        DefensiveTower tower = CreateBuilding(new Vector3(30f, 0f, 0f));
        BuildNavMesh();
        EnemyAI enemy = CreateEnemy(new Vector3(-10f, 0f, 0f));

        yield return null;
        yield return new WaitForSeconds(0.5f);
        Assert.AreEqual(EnemyAI.EnemyState.Moving, enemy.CurrentState);

        Object.DestroyImmediate(tower.gameObject);
        yield return null; // next Update after the destruction

        Assert.AreEqual(EnemyAI.EnemyState.LocatingTarget, enemy.CurrentState);
    }

    // ------------------------------------------------------------------
    // EAC
    // ------------------------------------------------------------------

    [UnityTest, Category("EAC_1")]
    public IEnumerator Attack_OnArrival_AgentIsStoppedWithZeroVelocity()
    {
        CreateBuilding(new Vector3(20f, 0f, 0f));
        BuildNavMesh();
        EnemyAI enemy = CreateEnemy(new Vector3(13f, 0f, 0f));
        NavMeshAgent agent = enemy.GetComponent<NavMeshAgent>();

        yield return WaitFor(() => enemy.CurrentState == EnemyAI.EnemyState.Attacking, 3f);
        Assert.AreEqual(EnemyAI.EnemyState.Attacking, enemy.CurrentState);

        yield return null; // the next Update starts the attack cycle
        Assert.IsTrue(agent.isStopped);

        yield return new WaitForFixedUpdate();
        yield return null;

        Assert.IsTrue(agent.isStopped);
        Assert.Less(agent.velocity.magnitude, 0.01f);
    }

    [UnityTest, Category("EAC_2")]
    public IEnumerator Attack_DealsExactlyOneHitPerCycleAfterTimeTillHit()
    {
        DefensiveTower tower = CreateBuilding(new Vector3(20f, 0f, 0f));
        BuildNavMesh();
        EnemyAI enemy = CreateEnemy(new Vector3(13f, 0f, 0f));
        NavMeshAgent agent = enemy.GetComponent<NavMeshAgent>();

        yield return WaitFor(() => agent.isStopped, 3f);
        Assert.IsTrue(agent.isStopped, "Attack cycle did not start");
        float cycleStart = Time.time;

        yield return WaitFor(() => tower.CurrentHealth < TOWER_HEALTH, 2f);
        float timeToHit = Time.time - cycleStart;

        Assert.AreEqual(TOWER_HEALTH - ATTACK_DAMAGE, tower.CurrentHealth);
        Assert.GreaterOrEqual(timeToHit, TIME_TILL_HIT);
        Assert.LessOrEqual(timeToHit, TIME_TILL_HIT + TIMING_TOLERANCE);

        // About 1.0 s after the cycle start: still the same cycle (1.5 s), so no second hit.
        yield return new WaitForSeconds(0.5f);
        Assert.AreEqual(TOWER_HEALTH - ATTACK_DAMAGE, tower.CurrentHealth);
    }

    [UnityTest, Category("EAC_3")]
    public IEnumerator Attack_CycleLastsMaxOfAnimationTimeAndCooldown_ThenRepeatsOnSameTarget()
    {
        DefensiveTower tower = CreateBuilding(new Vector3(20f, 0f, 0f));
        BuildNavMesh();
        EnemyAI enemy = CreateEnemy(new Vector3(13f, 0f, 0f));
        NavMeshAgent agent = enemy.GetComponent<NavMeshAgent>();

        yield return WaitFor(() => tower.CurrentHealth < TOWER_HEALTH, 3f);
        float firstHit = Time.time;
        bool agentWasReleased = false;
        float end = Time.time + 4f;

        while (tower.CurrentHealth > TOWER_HEALTH - 2 * ATTACK_DAMAGE && Time.time < end)
        {
            agentWasReleased |= !agent.isStopped;
            yield return null;
        }

        // Second hit = second cycle on the same target, one cycle length after the first hit.
        Assert.AreEqual(TOWER_HEALTH - 2 * ATTACK_DAMAGE, tower.CurrentHealth);
        Assert.AreEqual(CYCLE_DURATION, Time.time - firstHit, TIMING_TOLERANCE);
        Assert.IsTrue(agentWasReleased, "agent.isStopped was not reset at the end of the cycle");
        Assert.AreEqual(EnemyAI.EnemyState.Attacking, enemy.CurrentState);
    }

    [UnityTest, Category("EAC_4")]
    public IEnumerator Attack_TargetDestroyedDuringCycle_WaitsForCycleEnd()
    {
        DefensiveTower tower = CreateBuilding(new Vector3(20f, 0f, 0f));
        BuildNavMesh();
        EnemyAI enemy = CreateEnemy(new Vector3(13f, 0f, 0f));
        NavMeshAgent agent = enemy.GetComponent<NavMeshAgent>();

        yield return WaitFor(() => agent.isStopped, 3f);
        Assert.IsTrue(agent.isStopped, "Attack cycle did not start");
        float cycleStart = Time.time;

        Object.DestroyImmediate(tower.gameObject); // before the hit (TIME_TILL_HIT = 0.5 s)

        // Still inside the running cycle: the enemy waits.
        yield return new WaitForSeconds(1.0f);
        Assert.AreEqual(EnemyAI.EnemyState.Attacking, enemy.CurrentState);

        yield return WaitFor(() => enemy.CurrentState == EnemyAI.EnemyState.LocatingTarget, 1.5f);
        float elapsed = Time.time - cycleStart;

        Assert.AreEqual(EnemyAI.EnemyState.LocatingTarget, enemy.CurrentState);
        Assert.GreaterOrEqual(elapsed, CYCLE_DURATION);
        Assert.LessOrEqual(elapsed, CYCLE_DURATION + TIMING_TOLERANCE);
    }

    [UnityTest, Category("EAC_5")]
    public IEnumerator Attack_InvalidTiming_TriggersAssertionAtLoadTime()
    {
        BuildNavMesh();

        // timeTillHit <= 0 violates 0 < TIME_TILL_HIT <= TOTAL_ATTACK_ANIMATION_TIME.
        LogAssert.Expect(LogType.Assert, new System.Text.RegularExpressions.Regex("Invalid attack timing.*"));

        var go = new GameObject("InvalidTimingEnemy");
        go.SetActive(false);
        go.transform.position = Vector3.zero;

        EnemyAI enemy = go.AddComponent<EnemyAI>();
        enemy.SetTimeTillHit(0f);
        enemy.SetTotalAttackAnimationTime(TOTAL_ATTACK_ANIMATION_TIME);

        created.Add(go);
        go.SetActive(true);
        yield return null;
    }

    [UnityTest, Category("EAC_6")]
    public IEnumerator Attack_RangeBelowMargin_TriggersAssertion()
    {
        BuildNavMesh();
        EnemyAI enemy = CreateEnemy(Vector3.zero);

        LogAssert.Expect(LogType.Assert, new System.Text.RegularExpressions.Regex("attackRange.*must be greater.*"));
        enemy.SetAttackRange(0.1f);

        Assert.GreaterOrEqual(enemy.GetComponent<NavMeshAgent>().stoppingDistance, 0f);
        yield return null;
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

    private DefensiveTower CreateBuilding(Vector3 groundPosition)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "DefensiveTower";
        go.tag = "DefensiveTower";
        go.transform.localScale = new Vector3(2f, 2f, 2f);
        go.transform.position = groundPosition + Vector3.up; // cube sits on the ground
        DefensiveTower tower = go.AddComponent<DefensiveTower>();
        tower.SetCurrentHealth(TOWER_HEALTH);
        created.Add(go);
        return tower;
    }

    /// <summary>
    /// Creates an EnemyAI at the given position, with the same configuration as the prefab in the game.
    /// </summary>
    private EnemyAI CreateEnemy(Vector3 groundPosition)
    {
        Assert.IsTrue(navMeshInstance.valid, "BuildNavMesh() must be called before CreateEnemy()");

        var go = new GameObject("Enemy");
        go.SetActive(false);
        go.transform.position = groundPosition;

        EnemyAI enemy = go.AddComponent<EnemyAI>();
        NavMeshAgent agent = go.GetComponent<NavMeshAgent>();
        agent.speed = MOVEMENT_SPEED;
        agent.acceleration = 100f; // reach full speed almost immediately

        enemy.SetTimeTillHit(TIME_TILL_HIT);
        enemy.SetTotalAttackAnimationTime(TOTAL_ATTACK_ANIMATION_TIME);
        enemy.SetAttackCooldown(ATTACK_COOLDOWN);
        enemy.SetAttackDamage(ATTACK_DAMAGE);

        created.Add(go);
        go.SetActive(true);
        enemy.SetAttackRange(ATTACK_RANGE);
        return enemy;
    }

    /// <summary>
    /// Builds the NavMesh from all physics colliders. Call after placing buildings, before creating enemies.
    /// </summary>
    private void BuildNavMesh()
    {
        if (navMeshInstance.valid)
            NavMesh.RemoveNavMeshData(navMeshInstance);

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