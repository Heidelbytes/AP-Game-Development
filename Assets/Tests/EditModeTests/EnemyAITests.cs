using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// EditMode tests for the static method EnemyAI.SelectClosestTarget (requirement "Enemy pathfinding
/// and targeting", ETP-1 and part of ETP-3).
/// </summary>
public class EnemyAITests
{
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

    [Test, Category("ETP_1")]
    public void Select_BuildingCloserThanCore_ReturnsBuilding()
    {
        Transform near = CreateAt("Near", new Vector3(3f, 0f, 0f));
        Transform far = CreateAt("Far", new Vector3(8f, 0f, 0f));
        Transform core = CreateAt("Core", new Vector3(5f, 0f, 0f));

        Transform result = EnemyAI.SelectClosestTarget(Vector3.zero, new List<Transform> { far, near }, core);

        Assert.AreSame(near, result);
    }

    [Test, Category("ETP_1")]
    public void Select_CoreCloserThanAllBuildings_ReturnsCore()
    {
        Transform building = CreateAt("Building", new Vector3(8f, 0f, 0f));
        Transform core = CreateAt("Core", new Vector3(0f, 0f, 2f));

        Transform result = EnemyAI.SelectClosestTarget(Vector3.zero, new List<Transform> { building }, core);

        Assert.AreSame(core, result);
    }

    [Test, Category("ETP_1")]
    public void Select_EqualDistanceBuildingAndCore_PrefersBuilding()
    {
        // Both are exactly 5 away from the origin (squared distance 25).
        Transform building = CreateAt("Building", new Vector3(5f, 0f, 0f));
        Transform core = CreateAt("Core", new Vector3(-5f, 0f, 0f));

        Transform result = EnemyAI.SelectClosestTarget(Vector3.zero, new List<Transform> { building }, core);

        Assert.AreSame(building, result);
    }

    [Test, Category("ETP_1")]
    public void Select_EqualDistanceBetweenBuildings_ReturnsFirstInList()
    {
        Transform first = CreateAt("First", new Vector3(5f, 0f, 0f));
        Transform second = CreateAt("Second", new Vector3(-5f, 0f, 0f));
        Transform core = CreateAt("Core", new Vector3(0f, 0f, 20f));

        Transform result = EnemyAI.SelectClosestTarget(Vector3.zero, new List<Transform> { first, second }, core);

        Assert.AreSame(first, result);
    }

    [Test, Category("ETP_1")]
    public void Select_NullAndDestroyedEntries_AreSkipped()
    {
        Transform destroyed = CreateAt("Destroyed", new Vector3(1f, 0f, 0f));
        Object.DestroyImmediate(destroyed.gameObject);
        Transform valid = CreateAt("Valid", new Vector3(6f, 0f, 0f));
        Transform core = CreateAt("Core", new Vector3(0f, 0f, 20f));

        Transform result = EnemyAI.SelectClosestTarget(
            Vector3.zero, new List<Transform> { null, destroyed, valid }, core);

        Assert.AreSame(valid, result);
    }

    [Test, Category("ETP_1")]
    public void Select_NoCore_ReturnsClosestBuilding()
    {
        Transform near = CreateAt("Near", new Vector3(2f, 0f, 0f));
        Transform far = CreateAt("Far", new Vector3(9f, 0f, 0f));

        Transform result = EnemyAI.SelectClosestTarget(Vector3.zero, new List<Transform> { far, near }, null);

        Assert.AreSame(near, result);
    }

    [Test, Category("ETP_1")]
    public void Select_NoBuildings_ReturnsCore()
    {
        Transform core = CreateAt("Core", new Vector3(4f, 0f, 0f));

        Transform result = EnemyAI.SelectClosestTarget(Vector3.zero, new List<Transform>(), core);

        Assert.AreSame(core, result);
    }

    [Test, Category("ETP_3")]
    public void Select_NoCandidates_ReturnsNull()
    {
        Transform result = EnemyAI.SelectClosestTarget(Vector3.zero, new List<Transform>(), null);

        Assert.IsNull(result);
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