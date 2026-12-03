using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// EditMode tests for the static method DefensiveTower.SelectClosestTarget
/// (requirement "Defensive Tower", DT-1 to DT-3). The category is the criterion ID.
/// Expected values are literals on purpose. ATTACK_RANGE of the test world: 10.
/// </summary>
public class DefensiveTowerTests
{
    private const float RANGE = 10f;

    private readonly List<GameObject> created = new List<GameObject>();

    [TearDown]
    public void TearDown()
    {
        foreach (GameObject go in created)
        {
            if (go != null)
                Object.DestroyImmediate(go);
        }
        created.Clear();
    }

    // ------------------------------------------------------------------
    // DT-1
    // ------------------------------------------------------------------

    [Test, Category("DT_1")]
    public void Select_TwoEnemiesInRange_ReturnsClosest()
    {
        Transform near = CreateAt("Near", new Vector3(4f, 0f, 0f));
        Transform far = CreateAt("Far", new Vector3(7f, 0f, 0f));

        Transform result = DefensiveTower.SelectClosestTarget(Vector3.zero, new List<Transform> { far, near }, RANGE);

        Assert.AreSame(near, result);
    }

    [Test, Category("DT_1")]
    public void Select_ClosestEnemyOutOfRange_ReturnsClosestInRange()
    {
        Transform inRange = CreateAt("InRange", new Vector3(8f, 0f, 0f));
        Transform outOfRange = CreateAt("OutOfRange", new Vector3(15f, 0f, 0f));

        Transform result = DefensiveTower.SelectClosestTarget(
            Vector3.zero, new List<Transform> { outOfRange, inRange }, RANGE);

        Assert.AreSame(inRange, result);
    }

    [Test, Category("DT_1")]
    public void Select_EqualDistance_ReturnsFirstInList()
    {
        Transform first = CreateAt("First", new Vector3(5f, 0f, 0f));
        Transform second = CreateAt("Second", new Vector3(-5f, 0f, 0f));

        Transform result = DefensiveTower.SelectClosestTarget(Vector3.zero, new List<Transform> { first, second }, RANGE);

        Assert.AreSame(first, result);
    }

    [Test, Category("DT_1")]
    public void Select_NoEnemies_ReturnsNull()
    {
        Transform result = DefensiveTower.SelectClosestTarget(Vector3.zero, new List<Transform>(), RANGE);

        Assert.IsNull(result);
    }

    // ------------------------------------------------------------------
    // DT-2
    // ------------------------------------------------------------------

    [Test, Category("DT_2")]
    public void Select_EnemyExactlyAtRange_IsValidTarget()
    {
        Transform atRange = CreateAt("AtRange", new Vector3(10f, 0f, 0f));

        Transform result = DefensiveTower.SelectClosestTarget(Vector3.zero, new List<Transform> { atRange }, RANGE);

        Assert.AreSame(atRange, result);
    }

    [Test, Category("DT_2")]
    public void Select_EnemyJustBeyondRange_IsNotValidTarget()
    {
        Transform beyond = CreateAt("Beyond", new Vector3(10.01f, 0f, 0f));

        Transform result = DefensiveTower.SelectClosestTarget(Vector3.zero, new List<Transform> { beyond }, RANGE);

        Assert.IsNull(result);
    }

    [Test, Category("DT_2")]
    public void Select_HeightDifferenceIsIgnored()
    {
        // Horizontal distance 10, vertical distance 100: still in range.
        Transform high = CreateAt("High", new Vector3(10f, 100f, 0f));

        Transform result = DefensiveTower.SelectClosestTarget(Vector3.zero, new List<Transform> { high }, RANGE);

        Assert.AreSame(high, result);
    }

    // ------------------------------------------------------------------
    // DT-3
    // ------------------------------------------------------------------

    [Test, Category("DT_3")]
    public void Select_NullAndDestroyedEntries_AreSkipped()
    {
        Transform destroyed = CreateAt("Destroyed", new Vector3(1f, 0f, 0f));
        Object.DestroyImmediate(destroyed.gameObject);
        Transform valid = CreateAt("Valid", new Vector3(6f, 0f, 0f));

        Transform result = DefensiveTower.SelectClosestTarget(
            Vector3.zero, new List<Transform> { null, destroyed, valid }, RANGE);

        Assert.AreSame(valid, result);
    }

    // ------------------------------------------------------------------
    // Helper
    // ------------------------------------------------------------------

    private Transform CreateAt(string objectName, Vector3 position)
    {
        var go = new GameObject(objectName);
        go.transform.position = position;
        created.Add(go);
        return go.transform;
    }
}
