using System.Reflection;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// PlayMode tests for the requirement "Valid Placement Position":
/// VPP-2 and VPP-3 (GridPlacementManager.IsBuildable).
/// Tiles (grid center (7, 8)): (9,8) Free, (7,8) Occupied, (11,8) Blocked, (14,8) PermanentBlocked.
/// An exception inside IsBuildable fails the test automatically (VPP-3 demands that it returns false).
/// </summary>
public class ValidPlacementPositionPlayModeTests
{
    private GameObject managerGO;
    private HexGridManager manager;

    private GameObject placementManagerGO;
    private GridPlacementManager placementManager;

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
        managerGO.SetActive(false);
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

        placementManagerGO = new GameObject("GridPlacementManager");
        placementManager = placementManagerGO.AddComponent<GridPlacementManager>();

        typeof(GridPlacementManager)
            .GetField("gridManager", BindingFlags.NonPublic | BindingFlags.Instance)
            .SetValue(placementManager, manager);
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(managerGO);
        Object.DestroyImmediate(placementManagerGO);
        Object.DestroyImmediate(hexPrefab);
        Object.DestroyImmediate(parentGO);

        Object.DestroyImmediate(freeMat);
        Object.DestroyImmediate(occMat);
        Object.DestroyImmediate(blockMat);
        Object.DestroyImmediate(permBlockMat);
    }

    // VPP-2

    [Test, Category("VPP_2")]
    public void IsBuildable_FreeTile_IsTrue()
    {
        Assert.IsTrue(placementManager.IsBuildable(9, 8));
    }

    [Test, Category("VPP_2")]
    public void IsBuildable_OccupiedTile_IsFalse()
    {
        Assert.IsFalse(placementManager.IsBuildable(7, 8));
    }

    [Test, Category("VPP_2")]
    public void IsBuildable_BlockedTile_IsFalse()
    {
        Assert.IsFalse(placementManager.IsBuildable(11, 8));
    }

    [Test, Category("VPP_2")]
    public void IsBuildable_PermanentBlockedTile_IsFalse()
    {
        Assert.IsFalse(placementManager.IsBuildable(14, 8));
    }

    // VPP-3

    [TestCase(-1, 0)]
    [TestCase(15, 0)]
    [TestCase(0, -1)]
    [TestCase(0, 17)]
    [Category("VPP_3")]
    public void IsBuildable_OutsideGrid_IsFalse(int x, int z)
    {
        Assert.IsFalse(placementManager.IsBuildable(x, z));
    }
}