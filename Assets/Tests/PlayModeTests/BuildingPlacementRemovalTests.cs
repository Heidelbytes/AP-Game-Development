using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// PlayMode tests for the requirement "Building Placement and Removal" (BPR-1 .. BPR-6).
/// Tiles (grid center (7, 8)): (9,8) Free, (7,8) Occupied (Beacon), (11,8) Blocked, (14,8) PermanentBlocked.
/// Buildings are counted via DefensiveTower instances before and after the call.
/// "All other tiles keep their state" (BPR-2) is checked on the sample tiles (10,8), (7,8), (11,8), (14,8).
/// Expected values are literals on purpose.
///
/// BPR-4 does not name the error text. The tests expect a message starting with "Invalid tower prefab",
/// so the code has to log exactly such an error (an unexpected error log would fail every test).
///
/// Not covered by a test (see requirement notes): the tag "Building" of the prefab and
/// DefensiveTower.Initialize(...): verified by code review.
/// </summary>
public class BuildingPlacementRemovalTests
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
    private GameObject towerPrefab;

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

        towerPrefab = new GameObject("TowerPrefab");
        towerPrefab.AddComponent<DefensiveTower>();

        typeof(GridPlacementManager)
            .GetField("towerPF", BindingFlags.NonPublic | BindingFlags.Instance)
            .SetValue(placementManager, towerPrefab);
    }

    [TearDown]
    public void TearDown()
    {
        // destroys the prefab stand-in and all placed buildings (clones)
        foreach (DefensiveTower tower in Object.FindObjectsByType<DefensiveTower>())
            Object.DestroyImmediate(tower.gameObject);

        Object.DestroyImmediate(managerGO);
        Object.DestroyImmediate(placementManagerGO);
        Object.DestroyImmediate(hexPrefab);
        Object.DestroyImmediate(parentGO);

        Object.DestroyImmediate(freeMat);
        Object.DestroyImmediate(occMat);
        Object.DestroyImmediate(blockMat);
        Object.DestroyImmediate(permBlockMat);
    }

    // BPR-1

    [Test, Category("BPR_1")]
    public void Place_OnValidPosition_CreatesExactlyOneBuilding()
    {
        int before = Object.FindObjectsByType<DefensiveTower>().Length;

        placementManager.TryPlaceTower(9, 8);

        int after = Object.FindObjectsByType<DefensiveTower>().Length;
        Assert.AreEqual(before + 1, after);
    }

    [Test, Category("BPR_1")]
    public void Place_OnValidPosition_StoresBuildingInPlacedTower()
    {
        placementManager.TryPlaceTower(9, 8);

        GridObject tile = manager.Grid.GetHexTile(9, 8);
        Assert.IsNotNull(tile.placedTower);
        Assert.IsNotNull(tile.placedTower.GetComponent<DefensiveTower>());
    }

    [Test, Category("BPR_1")]
    public void Place_OnValidPosition_BuildingIsAboveTileByHeightOffset()
    {
        placementManager.TryPlaceTower(9, 8);

        GridObject tile = manager.Grid.GetHexTile(9, 8);
        Vector3 expected = tile.visualTransform.position + new Vector3(0f, 0.5f, 0f); // BUILDING_HEIGHT_OFFSET
        Assert.AreEqual(expected, tile.placedTower.transform.position);
    }

    // BPR-2

    [Test, Category("BPR_2")]
    public void Place_OnValidPosition_TileBecomesOccupied()
    {
        placementManager.TryPlaceTower(9, 8);

        Assert.AreEqual(TileState.Occupied, manager.Grid.GetHexTileState(9, 8));
    }

    [Test, Category("BPR_2")]
    public void Place_OnValidPosition_OtherTilesKeepTheirState()
    {
        placementManager.TryPlaceTower(9, 8);

        Assert.AreEqual(TileState.Free, manager.Grid.GetHexTileState(10, 8));
        Assert.AreEqual(TileState.Occupied, manager.Grid.GetHexTileState(7, 8));
        Assert.AreEqual(TileState.Blocked, manager.Grid.GetHexTileState(11, 8));
        Assert.AreEqual(TileState.PermanentBlocked, manager.Grid.GetHexTileState(14, 8));
    }

    // BPR-3

    [TestCase(7, 8, TileState.Occupied)]
    [TestCase(11, 8, TileState.Blocked)]
    [TestCase(14, 8, TileState.PermanentBlocked)]
    [Category("BPR_3")]
    public void Place_OnInvalidTile_CreatesNothingAndKeepsState(int x, int z, TileState expectedState)
    {
        int before = Object.FindObjectsByType<DefensiveTower>().Length;

        placementManager.TryPlaceTower(x, z);

        int after = Object.FindObjectsByType<DefensiveTower>().Length;
        Assert.AreEqual(before, after);
        Assert.IsNull(manager.Grid.GetHexTile(x, z).placedTower);
        Assert.AreEqual(expectedState, manager.Grid.GetHexTileState(x, z));
    }

    [TestCase(-1, 0)]
    [TestCase(15, 0)]
    [TestCase(0, -1)]
    [TestCase(0, 17)]
    [Category("BPR_3")]
    public void Place_OutsideGrid_CreatesNothing(int x, int z)
    {
        int before = Object.FindObjectsByType<DefensiveTower>().Length;

        placementManager.TryPlaceTower(x, z); // an exception fails the test automatically

        int after = Object.FindObjectsByType<DefensiveTower>().Length;
        Assert.AreEqual(before, after);
    }

    [Test, Category("BPR_3")]
    public void Place_SecondTimeOnSameTile_KeepsOriginalBuilding()
    {
        placementManager.TryPlaceTower(9, 8);
        GameObject original = manager.Grid.GetHexTile(9, 8).placedTower;
        int afterFirst = Object.FindObjectsByType<DefensiveTower>().Length;

        placementManager.TryPlaceTower(9, 8);

        int afterSecond = Object.FindObjectsByType<DefensiveTower>().Length;
        Assert.AreSame(original, manager.Grid.GetHexTile(9, 8).placedTower);
        Assert.AreEqual(afterFirst, afterSecond);
        Assert.AreEqual(TileState.Occupied, manager.Grid.GetHexTileState(9, 8));
    }

    // BPR-4

    [Test, Category("BPR_4")]
    public void Place_PrefabIsNull_NothingCreatedTileStaysFreeErrorLogged()
    {
        typeof(GridPlacementManager)
            .GetField("towerPF", BindingFlags.NonPublic | BindingFlags.Instance)
            .SetValue(placementManager, null);

        int before = Object.FindObjectsByType<DefensiveTower>().Length;
        LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("Invalid tower prefab.*"));

        placementManager.TryPlaceTower(9, 8);

        int after = Object.FindObjectsByType<DefensiveTower>().Length;
        Assert.AreEqual(before, after);
        Assert.IsNull(manager.Grid.GetHexTile(9, 8).placedTower);
        Assert.AreEqual(TileState.Free, manager.Grid.GetHexTileState(9, 8));
    }

    [Test, Category("BPR_4")]
    public void Place_PrefabWithoutDefensiveTower_NothingCreatedTileStaysFreeErrorLogged()
    {
        GameObject prefabWithoutTower = new GameObject("PrefabWithoutTower");

        typeof(GridPlacementManager)
            .GetField("towerPF", BindingFlags.NonPublic | BindingFlags.Instance)
            .SetValue(placementManager, prefabWithoutTower);

        LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("Invalid tower prefab.*"));

        placementManager.TryPlaceTower(9, 8);

        Assert.IsNull(GameObject.Find("PrefabWithoutTower(Clone)"), "no instance may remain in the scene");
        Assert.IsNull(manager.Grid.GetHexTile(9, 8).placedTower);
        Assert.AreEqual(TileState.Free, manager.Grid.GetHexTileState(9, 8));

        Object.DestroyImmediate(prefabWithoutTower);
    }

    // BPR-5

    [UnityTest, Category("BPR_5")]
    public IEnumerator Remove_TileWithBuilding_DestroysBuildingAndFreesTile()
    {
        placementManager.TryPlaceTower(9, 8);
        GameObject building = manager.Grid.GetHexTile(9, 8).placedTower;
        Assert.IsNotNull(building);

        placementManager.RemoveTower(9, 8);
        yield return null; // Destroy is executed at the end of the frame

        Assert.IsTrue(building == null, "building must be destroyed (Unity null)");
        Assert.IsNull(manager.Grid.GetHexTile(9, 8).placedTower);
        Assert.AreEqual(TileState.Free, manager.Grid.GetHexTileState(9, 8));
    }

    // BPR-6

    [Test, Category("BPR_6")]
    public void Remove_FreeTileWithoutBuilding_ChangesNothing()
    {
        Assert.DoesNotThrow(() => placementManager.RemoveTower(9, 8));

        Assert.IsNull(manager.Grid.GetHexTile(9, 8).placedTower);
        Assert.AreEqual(TileState.Free, manager.Grid.GetHexTileState(9, 8));
    }

    [Test, Category("BPR_6")]
    public void Remove_BeaconTileWithoutBuilding_StaysOccupied()
    {
        Assert.DoesNotThrow(() => placementManager.RemoveTower(7, 8));

        Assert.AreEqual(TileState.Occupied, manager.Grid.GetHexTileState(7, 8));
    }

    [TestCase(-1, 0)]
    [TestCase(15, 0)]
    [TestCase(0, -1)]
    [TestCase(0, 17)]
    [Category("BPR_6")]
    public void Remove_OutsideGrid_ThrowsArgumentOutOfRange(int x, int z)
    {
        Assert.Throws<System.ArgumentOutOfRangeException>(() => placementManager.RemoveTower(x, z));
    }
}