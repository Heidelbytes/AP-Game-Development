using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

/// <summary>
/// PlayMode tests for the requirement "Runtime NavMesh baking" (RNM).
/// </summary>
public class RuntimeNavMeshPlayModeTests
{
    private readonly List<GameObject> created = new List<GameObject>();

    private GameObject ground;
    private GameObject navMeshObject;
    private RuntimeNavMesh runtimeNavMesh;
    private NavMeshSurface navMeshSurface;

    [SetUp]
    public void SetUp()
    {
        ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ground.name = "Ground";
        ground.transform.position = new Vector3(0f, -0.5f, 0f);
        ground.transform.localScale = new Vector3(20f, 1f, 20f);
        created.Add(ground);

        navMeshObject = new GameObject("RuntimeNavMesh");
        navMeshSurface = navMeshObject.AddComponent<NavMeshSurface>();
        navMeshSurface.collectObjects = CollectObjects.All;
        navMeshSurface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        runtimeNavMesh = navMeshObject.AddComponent<RuntimeNavMesh>();
        created.Add(navMeshObject);
    }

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

    [UnityTest, Category("RNM_1")]
    public IEnumerator BakeMapAtRuntime_AfterObstacleRemoved_UpdatesWalkableNavMesh()
    {
        // Place a wall spanning the full width (x = -10..10 on a 20x20 ground) at z = 0
        // so (0, 0, -5) cannot reach (0, 0, 5) while the wall is present.
        GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = "BlockingWall";
        wall.transform.position = new Vector3(0f, 1f, 0f);
        wall.transform.localScale = new Vector3(20f, 2f, 2f);
        created.Add(wall);

        Physics.SyncTransforms();
        yield return null;

        // Initial bake with wall in place.
        Assert.DoesNotThrow(() => runtimeNavMesh.BakeMapAtRuntime());
        yield return null;

        Vector3 start = new Vector3(0f, 0f, -5f);
        Vector3 goal = new Vector3(0f, 0f, 5f);

        NavMeshPath blockedPath = new NavMeshPath();
        bool foundPathWhileBlocked = NavMesh.CalculatePath(start, goal, NavMesh.AllAreas, blockedPath);
        Assert.IsFalse(
            foundPathWhileBlocked && blockedPath.status == NavMeshPathStatus.PathComplete,
            "Expected path between start and goal to be incomplete while blocking wall spans the walkable area.");

        // Remove the wall (walkable surface / obstacle layout changes) and bake again at runtime.
        Object.DestroyImmediate(wall);
        created.Remove(wall);
        Physics.SyncTransforms();
        yield return null;

        Assert.DoesNotThrow(() => runtimeNavMesh.BakeMapAtRuntime());
        yield return null;

        NavMeshPath clearPath = new NavMeshPath();
        bool foundPathAfterBake = NavMesh.CalculatePath(start, goal, NavMesh.AllAreas, clearPath);

        Assert.IsTrue(foundPathAfterBake);
        Assert.AreEqual(NavMeshPathStatus.PathComplete, clearPath.status);
    }

    [Test, Category("RNM_2")]
    public void BakeMapAtRuntime_MissingNavMeshSurface_LogsErrorWithoutException()
    {
        SetNavMeshSurfaceField(runtimeNavMesh, null);

        LogAssert.Expect(LogType.Error, new Regex("Missing NavMeshSurface"));

        Assert.DoesNotThrow(() => runtimeNavMesh.BakeMapAtRuntime());
    }

    // ------------------------------------------------------------------
    // Helpers
    // ------------------------------------------------------------------

    private static void SetNavMeshSurfaceField(RuntimeNavMesh target, NavMeshSurface value)
    {
        FieldInfo field = typeof(RuntimeNavMesh).GetField(
            "navMeshSurface",
            BindingFlags.Instance | BindingFlags.NonPublic);

        Assert.IsNotNull(field, "Expected private field 'navMeshSurface' on RuntimeNavMesh.");
        field.SetValue(target, value);
    }
}