using UnityEngine;
using Unity.AI.Navigation;

[RequireComponent(typeof(NavMeshSurface))]
public class RuntimeNavMesh : MonoBehaviour
{
    private NavMeshSurface navMeshSurface;
    private bool hasCachedSurface;

    private void Awake()
    {
        navMeshSurface = GetComponent<NavMeshSurface>();
        hasCachedSurface = true;
    }

    /// <summary>
    /// Rebuilds the NavMesh at runtime when walkable geometry/obstacles change
    /// or at the start of a defensive phase.
    /// </summary>
    public void BakeMapAtRuntime()
    {
        NavMeshSurface surface = ResolveNavMeshSurface();
        if (surface == null)
        {
            Debug.LogError("RuntimeNavMesh: Missing NavMeshSurface component on this GameObject!");
            return;
        }

        Debug.Log("NavMesh: Baking paths around runtime towers...");
        surface.BuildNavMesh();
    }

    private NavMeshSurface ResolveNavMeshSurface()
    {
        if (!hasCachedSurface && navMeshSurface == null)
        {
            navMeshSurface = GetComponent<NavMeshSurface>();
            hasCachedSurface = true;
        }

        return navMeshSurface;
    }
}