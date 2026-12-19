using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// PlayMode tests for the requirement "Building Refunding (Grid)" (RFD-1 .. RFD-6).
/// Tiles (grid center (7, 8)): (9,8) (10,8) (8,9) Free, (7,8) (8,8) (6,9) Beacon tiles (Occupied, d <= 1),
/// (11,8) Blocked, (14,8) PermanentBlocked.
/// Buildings are placed with TryPlace; Destroy is executed at the end of the frame, so tests that check
/// destruction wait one frame.
/// Expected values are literals on purpose.
///
/// Not part of these tests: refund value, crystal credit and building phase (economy requirements).
/// </summary>
public class BuildingRefundTests
{
    private GameObject managerGO;
    private HexGridManager manager;

    private GameObject placementManagerGO;
    private GridPlacementManager placementManager;

    private GameObject beaconGO;
    private CoreBeacon beacon;

    private Material freeMat;
    private Material occMat;
    private Material blockMat;
    private Material permBlockMat;

    private GameObject hexPrefab;
    private GameObject parentGO;
    private GameObject towerPrefab;
    private GameObject generatorPrefab;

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

        SetField(manager, "pfHexagon", hexPrefab.transform);
        SetField(manager, "gridParent", parentGO.transform);
        SetField(manager, "freeMaterial", freeMat);
        SetField(manager, "occupiedMaterial", occMat);
        SetField(manager, "blockedMaterial", blockMat);
        SetField(manager, "permanentBlockedMaterial", permBlockMat);

        managerGO.SetActive(true);

        beaconGO = new GameObject("CoreBeacon");
        beacon = beaconGO.AddComponent<CoreBeacon>();

        towerPrefab = new GameObject("TowerPrefab");
        towerPrefab.AddComponent<DefensiveTower>();

        generatorPrefab = new GameObject("GeneratorPrefab");
        generatorPrefab.AddComponent<Generator>();

        placementManagerGO = new GameObject("GridPlacementManager");
        placementManager = placementManagerGO.AddComponent<GridPlacementManager>();
        SetField(placementManager, "gridManager", manager);
        SetField(placementManager, "coreBeacon", beacon);
        SetField(placementManager, "towerPF", towerPrefab);
        SetField(placementManager, "generatorPF", generatorPrefab);
    }

    [TearDown]
    public void TearDown()
    {
        // destroys the prefab stand-ins and all placed buildings (clones)
        foreach (DefensiveTower tower in Object.FindObjectsByType<DefensiveTower>())
            Object.DestroyImmediate(tower.gameObject);

        foreach (Generator generator in Object.FindObjectsByType<Generator>())
            Object.DestroyImmediate(generator.gameObject);

        Object.DestroyImmediate(placementManagerGO);
        Object.DestroyImmediate(beaconGO);
        Object.DestroyImmediate(managerGO);
        Object.DestroyImmediate(hexPrefab);
        Object.DestroyImmediate(parentGO);

        Object.DestroyImmediate(freeMat);
        Object.DestroyImmediate(occMat);
        Object.DestroyImmediate(blockMat);
        Object.DestroyImmediate(permBlockMat);
    }


    // RFD-1: Building on the tile


    [UnityTest, Category("RFD_1")]
    public IEnumerator TryRefund_Tower_ReturnsTrueDestroysBuildingAndFreesTile()
    {
        placementManager.TryPlace(BuildingType.Tower, 9, 8);
        GameObject building = manager.Grid.GetHexTile(9, 8).placedTower;
        Assert.IsNotNull(building);

        bool refunded = placementManager.TryRefund(9, 8);
        yield return null; // Destroy is executed at the end of the frame

        Assert.IsTrue(refunded);
        Assert.IsTrue(building == null, "building must be destroyed (Unity null)");
        Assert.IsNull(manager.Grid.GetHexTile(9, 8).placedTower);
        Assert.AreEqual(TileState.Free, manager.Grid.GetHexTileState(9, 8));
    }

    [UnityTest, Category("RFD_1")]
    public IEnumerator TryRefund_Generator_ReturnsTrueDestroysBuildingAndFreesTile()
    {
        placementManager.TryPlace(BuildingType.Generator, 9, 8);
        GameObject building = manager.Grid.GetHexTile(9, 8).placedTower;
        Assert.IsNotNull(building);

        bool refunded = placementManager.TryRefund(9, 8);
        yield return null;

        Assert.IsTrue(refunded);
        Assert.IsTrue(building == null, "building must be destroyed (Unity null)");
        Assert.IsNull(manager.Grid.GetHexTile(9, 8).placedTower);
        Assert.AreEqual(TileState.Free, manager.Grid.GetHexTileState(9, 8));
    }

    [UnityTest, Category("RFD_1")]
    public IEnumerator TryRefund_UpgradedBuilding_ReturnsTrueDestroysBuildingAndFreesTile()
    {
        placementManager.TryPlace(BuildingType.Tower, 9, 8);
        placementManager.TryUpgrade(9, 8);
        placementManager.TryUpgrade(9, 8); // MAX_LEVEL
        GameObject building = manager.Grid.GetHexTile(9, 8).placedTower;

        bool refunded = placementManager.TryRefund(9, 8);
        yield return null;

        Assert.IsTrue(refunded);
        Assert.IsTrue(building == null, "building must be destroyed (Unity null)");
        Assert.IsNull(manager.Grid.GetHexTile(9, 8).placedTower);
        Assert.AreEqual(TileState.Free, manager.Grid.GetHexTileState(9, 8));
    }


    // RFD-2: no Building on the tile


    [TestCase(9, 8, TileState.Free)]
    [TestCase(11, 8, TileState.Blocked)]
    [TestCase(14, 8, TileState.PermanentBlocked)]
    [Category("RFD_2")]
    public void TryRefund_TileWithoutBuilding_ReturnsFalseAndChangesNothing(
        int x, int z, TileState expectedState)
    {
        bool refunded = true;

        Assert.DoesNotThrow(() => refunded = placementManager.TryRefund(x, z));

        Assert.IsFalse(refunded);
        Assert.IsNull(manager.Grid.GetHexTile(x, z).placedTower);
        Assert.AreEqual(expectedState, manager.Grid.GetHexTileState(x, z));
    }

    [Test, Category("RFD_2")]
    public void TryRefund_SecondTimeOnSameTile_ReturnsFalseAndChangesNothing()
    {
        placementManager.TryPlace(BuildingType.Tower, 9, 8);
        Assert.IsTrue(placementManager.TryRefund(9, 8));

        bool refunded = true;
        Assert.DoesNotThrow(() => refunded = placementManager.TryRefund(9, 8));

        Assert.IsFalse(refunded);
        Assert.IsNull(manager.Grid.GetHexTile(9, 8).placedTower);
        Assert.AreEqual(TileState.Free, manager.Grid.GetHexTileState(9, 8));
    }


    // RFD-3: Beacon tiles


    [TestCase(7, 8)] // center
    [TestCase(8, 8)] // d = 1
    [TestCase(6, 9)] // d = 1
    [Category("RFD_3")]
    public void TryRefund_BeaconTile_ReturnsFalseAndBeaconStays(int x, int z)
    {
        bool refunded = true;

        Assert.DoesNotThrow(() => refunded = placementManager.TryRefund(x, z));

        Assert.IsFalse(refunded);
        Assert.AreEqual(TileState.Occupied, manager.Grid.GetHexTileState(x, z));
        Assert.IsTrue(beacon != null, "Core Beacon must still exist");
        Assert.IsTrue(beaconGO.activeSelf);
    }


    // RFD-4: outside the grid


    [TestCase(-1, 0)]
    [TestCase(15, 0)]
    [TestCase(0, -1)]
    [TestCase(0, 17)]
    [Category("RFD_4")]
    public void TryRefund_OutsideGrid_ReturnsFalseAndChangesNothing(int x, int z)
    {
        placementManager.TryPlace(BuildingType.Tower, 9, 8);
        bool refunded = true;

        Assert.DoesNotThrow(() => refunded = placementManager.TryRefund(x, z));

        Assert.IsFalse(refunded);
        Assert.IsNotNull(manager.Grid.GetHexTile(9, 8).placedTower);
        Assert.AreEqual(TileState.Occupied, manager.Grid.GetHexTileState(9, 8));
    }


    // RFD-5: no side effects on other tiles and buildings


    [UnityTest, Category("RFD_5")]
    public IEnumerator TryRefund_OtherTilesKeepTheirState()
    {
        placementManager.TryPlace(BuildingType.Tower, 9, 8);

        placementManager.TryRefund(9, 8);
        yield return null;

        Assert.AreEqual(TileState.Free, manager.Grid.GetHexTileState(10, 8));
        Assert.AreEqual(TileState.Occupied, manager.Grid.GetHexTileState(7, 8));
        Assert.AreEqual(TileState.Blocked, manager.Grid.GetHexTileState(11, 8));
        Assert.AreEqual(TileState.PermanentBlocked, manager.Grid.GetHexTileState(14, 8));
    }

    [UnityTest, Category("RFD_5")]
    public IEnumerator TryRefund_OtherBuildingsStayAndKeepTheirTile()
    {
        placementManager.TryPlace(BuildingType.Tower, 9, 8);
        placementManager.TryPlace(BuildingType.Generator, 10, 8);
        GameObject other = manager.Grid.GetHexTile(10, 8).placedTower;

        placementManager.TryRefund(9, 8);
        yield return null;

        Assert.IsTrue(other != null, "other building must still exist");
        Assert.AreSame(other, manager.Grid.GetHexTile(10, 8).placedTower);
        Assert.AreEqual(TileState.Occupied, manager.Grid.GetHexTileState(10, 8));
    }


    // RFD-6: freed tile can be built on again

    [UnityTest, Category("RFD_6")]
    public IEnumerator TryRefund_FreedTile_CanBeBuiltOnAgain()
    {
        placementManager.TryPlace(BuildingType.Tower, 9, 8);
        Assert.IsTrue(placementManager.TryRefund(9, 8));
        yield return null;

        bool placed = placementManager.TryPlace(BuildingType.Generator, 9, 8);

        Assert.IsTrue(placed);
        Assert.IsNotNull(manager.Grid.GetHexTile(9, 8).placedTower.GetComponent<Generator>());
        Assert.AreEqual(TileState.Occupied, manager.Grid.GetHexTileState(9, 8));
    }

    // Helpers

    private static void SetField(object target, string fieldName, object value)
    {
        FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.IsNotNull(field, "Expected private field '" + fieldName + "' on " + target.GetType().Name);
        field.SetValue(target, value);
    }
}