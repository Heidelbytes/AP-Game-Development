using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// PlayMode tests for the manager part of the requirement "Hex-Grid Initialization":
/// HGI-1 (grid size, tile coordinates), HGI-2 (visuals) in class HexGridInitializationPlayModeTests,
/// HGI-4 (no generation) in class HexGridNoGridTests.
/// The grid is generated in Awake, which runs when the manager is activated, so no frame has to pass.
/// Expected values are literals on purpose.
///
/// </summary>
public class HexGridInitializationPlayModeTests
{
    

    private GameObject managerGO;
    private HexGridManager manager;

    private Material freeMat;
    private Material occMat;
    private Material blockMat;
    private Material permBlockMat;

    private GameObject hexPrefab;
    private GameObject parentGO;

    [SetUp]
    public void Setup()
    {
        managerGO = new GameObject("HexGridManager");
        managerGO.SetActive(false); // Awake (grid generation) must run after the fields are set
        manager = managerGO.AddComponent<HexGridManager>();

        freeMat = new Material(Shader.Find("Standard"));
        occMat = new Material(Shader.Find("Standard"));
        blockMat = new Material(Shader.Find("Standard"));
        permBlockMat = new Material(Shader.Find("Standard"));

        hexPrefab = GameObject.CreatePrimitive(PrimitiveType.Cube);
        parentGO = new GameObject("GridParent");

        typeof(HexGridManager)
            .GetField("pfHexagon", BindingFlags.NonPublic | BindingFlags.Instance)
            .SetValue(manager, hexPrefab.transform);

        typeof(HexGridManager)
            .GetField("gridParent", BindingFlags.NonPublic | BindingFlags.Instance)
            .SetValue(manager, parentGO.transform);

        typeof(HexGridManager)
            .GetField("freeMaterial", BindingFlags.NonPublic | BindingFlags.Instance)
            .SetValue(manager, freeMat);

        typeof(HexGridManager)
            .GetField("occupiedMaterial", BindingFlags.NonPublic | BindingFlags.Instance)
            .SetValue(manager, occMat);

        typeof(HexGridManager)
            .GetField("blockedMaterial", BindingFlags.NonPublic | BindingFlags.Instance)
            .SetValue(manager, blockMat);

        typeof(HexGridManager)
            .GetField("permanentBlockedMaterial", BindingFlags.NonPublic | BindingFlags.Instance)
            .SetValue(manager, permBlockMat);

        managerGO.SetActive(true);
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(managerGO);
        Object.DestroyImmediate(hexPrefab);
        Object.DestroyImmediate(parentGO);

        Object.DestroyImmediate(freeMat);
        Object.DestroyImmediate(occMat);
        Object.DestroyImmediate(blockMat);
        Object.DestroyImmediate(permBlockMat);
    }

    // HGI-1

    [Test, Category("HGI_1")]
    public void Awake_GeneratesGridWith15x17Tiles()
    {
        Assert.IsTrue(manager.HasGrid);
        Assert.AreEqual(15, manager.Grid.GetGridWidth());
        Assert.AreEqual(17, manager.Grid.GetGridHeight());
    }

    [Test, Category("HGI_1")]
    public void Awake_EveryTileExistsWithOwnCoordinates()
    {
        for (int x = 0; x < 15; x++)
        {
            for (int z = 0; z < 17; z++)
            {
                GridObject tile = manager.Grid.GetHexTile(x, z);

                Assert.IsNotNull(tile);
                Assert.AreEqual(x, tile.x);
                Assert.AreEqual(z, tile.z);
            }
        }
    }

    // HGI-2

    [Test, Category("HGI_2")]
    public void Awake_GridParentHas255Children()
    {
        Assert.AreEqual(255, parentGO.transform.childCount);
    }

    [Test, Category("HGI_2")]
    public void Awake_EveryTileHasVisualChildOfGridParent()
    {
        for (int x = 0; x < 15; x++)
        {
            for (int z = 0; z < 17; z++)
            {
                Transform visual = manager.Grid.GetHexTile(x, z).visualTransform;

                Assert.IsNotNull(visual, "visualTransform of (" + x + "," + z + ")");
                Assert.AreSame(parentGO.transform, visual.parent);
            }
        }
    }

    [Test, Category("HGI_2")]
    public void Awake_EveryVisualIsLocatedAtWorldPositionOfItsTile()
    {
        for (int x = 0; x < 15; x++)
        {
            for (int z = 0; z < 17; z++)
            {
                Vector3 expected = manager.Grid.GetHexTileWorldPosition(x, z);
                Vector3 actual = manager.Grid.GetHexTile(x, z).visualTransform.position;

                Assert.AreEqual(expected, actual, "visual of (" + x + "," + z + ")");
            }
        }
    }
}

/// <summary>HGI-4: the manager is activated by the test itself, because the setup differs from the normal case.</summary>
public class HexGridNoGridTests
{
    private GameObject managerGO;
    private HexGridManager manager;
    private GameObject hexPrefab;
    private GameObject parentGO;

    [SetUp]
    public void Setup()
    {
        managerGO = new GameObject("HexGridManager");
        managerGO.SetActive(false); // Awake must not run before the fields are set
        manager = managerGO.AddComponent<HexGridManager>();

        hexPrefab = GameObject.CreatePrimitive(PrimitiveType.Cube);
        parentGO = new GameObject("GridParent");

        typeof(HexGridManager)
            .GetField("gridParent", BindingFlags.NonPublic | BindingFlags.Instance)
            .SetValue(manager, parentGO.transform);
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(managerGO);
        Object.DestroyImmediate(hexPrefab);
        Object.DestroyImmediate(parentGO);
    }

    [Test, Category("HGI_4")]
    public void GenerateGridOnStartFalse_NoGridAndNothingInstantiated()
    {
        // the prefab is assigned, so nothing is only instantiated because generation is switched off
        typeof(HexGridManager)
            .GetField("pfHexagon", BindingFlags.NonPublic | BindingFlags.Instance)
            .SetValue(manager, hexPrefab.transform);

        typeof(HexGridManager)
            .GetField("generateGridOnStart", BindingFlags.NonPublic | BindingFlags.Instance)
            .SetValue(manager, false);

        managerGO.SetActive(true);

        Assert.IsFalse(manager.HasGrid);
        Assert.AreEqual(0, parentGO.transform.childCount);
    }
}