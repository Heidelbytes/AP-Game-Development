using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// PlayMode tests for the requirement "Building Placement and Removal" (BPR-1 .. BPR-8).
/// Tiles (grid center (7, 8)): (9,8) Free, (7,8) Occupied (Beacon), (11,8) Blocked, (14,8) PermanentBlocked.
/// Buildings are counted via DefensiveTower / Generator instances before and after the call.
/// "All other tiles keep their state" (BPR-2) is checked on the sample tiles (10,8), (7,8), (11,8), (14,8).
/// Expected values are literals on purpose.
///
/// BPR-4: the tests expect an error log starting with "Invalid building prefab".
/// BPR-7: no error log is expected for BuildingType.None (an unexpected error log fails the test).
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
    private GameObject generatorPrefab;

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

        generatorPrefab = new GameObject("GeneratorPrefab");
        generatorPrefab.AddComponent<Generator>();

        typeof(GridPlacementManager)
            .GetField("generatorPF", BindingFlags.NonPublic | BindingFlags.Instance)
            .SetValue(placementManager, generatorPrefab);
    }

    [TearDown]
    public void TearDown()
    {
        // destroys the prefab stand-ins and all placed buildings (clones)
        foreach (DefensiveTower tower in Object.FindObjectsByType<DefensiveTower>())
            Object.DestroyImmediate(tower.gameObject);

        foreach (Generator generator in Object.FindObjectsByType<Generator>())
            Object.DestroyImmediate(generator.gameObject);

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
    public void Place_Tower_CreatesExactlyOneTowerAndReturnsTrue()
    {
        int before = Object.FindObjectsByType<DefensiveTower>().Length;

        bool placed = placementManager.TryPlace(BuildingType.Tower, 9, 8);

        int after = Object.FindObjectsByType<DefensiveTower>().Length;
        Assert.IsTrue(placed);
        Assert.AreEqual(before + 1, after);
    }

    [Test, Category("BPR_1")]
    public void Place_Tower_StoresTowerInPlacedTower()
    {
        int generatorsBefore = Object.FindObjectsByType<Generator>().Length;
        placementManager.TryPlace(BuildingType.Tower, 9, 8);

        GridObject tile = manager.Grid.GetHexTile(9, 8);
        Assert.IsNotNull(tile.placedTower);
        Assert.IsNotNull(tile.placedTower.GetComponent<DefensiveTower>());
        Assert.AreEqual(generatorsBefore, Object.FindObjectsByType<Generator>().Length); // no generator is placed
    }

    [Test, Category("BPR_1")]
    public void Place_Generator_CreatesExactlyOneGeneratorAndNoTower()
    {
        int generatorsBefore = Object.FindObjectsByType<Generator>().Length;
        int towersBefore = Object.FindObjectsByType<DefensiveTower>().Length;

        bool placed = placementManager.TryPlace(BuildingType.Generator, 9, 8);

        Assert.IsTrue(placed);
        Assert.AreEqual(generatorsBefore + 1, Object.FindObjectsByType<Generator>().Length);
        Assert.AreEqual(towersBefore, Object.FindObjectsByType<DefensiveTower>().Length);
    }

    [Test, Category("BPR_1")]
    public void Place_Generator_StoresGeneratorInPlacedTower()
    {
        placementManager.TryPlace(BuildingType.Generator, 9, 8);

        GridObject tile = manager.Grid.GetHexTile(9, 8);
        Assert.IsNotNull(tile.placedTower);
        Assert.IsNotNull(tile.placedTower.GetComponent<Generator>());
    }

    [TestCase(BuildingType.Tower)]
    [TestCase(BuildingType.Generator)]
    [Category("BPR_1")]
    public void Place_OnValidPosition_BuildingIsAboveTileByHeightOffset(BuildingType type)
    {
        placementManager.TryPlace(type, 9, 8);

        GridObject tile = manager.Grid.GetHexTile(9, 8);
        Vector3 expected = tile.visualTransform.position + new Vector3(0f, 0.05f, 0f); // BUILDING_HEIGHT_OFFSET
        Assert.AreEqual(expected, tile.placedTower.transform.position);
    }

    // BPR-2

    [TestCase(BuildingType.Tower)]
    [TestCase(BuildingType.Generator)]
    [Category("BPR_2")]
    public void Place_OnValidPosition_TileBecomesOccupied(BuildingType type)
    {
        placementManager.TryPlace(type, 9, 8);

        Assert.AreEqual(TileState.Occupied, manager.Grid.GetHexTileState(9, 8));
    }

    [Test, Category("BPR_2")]
    public void Place_OnValidPosition_OtherTilesKeepTheirState()
    {
        placementManager.TryPlace(BuildingType.Tower, 9, 8);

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
    public void Place_OnInvalidTile_CreatesNothingAndKeepsStateAndReturnsFalse(int x, int z, TileState expectedState)
    {
        int before = Object.FindObjectsByType<DefensiveTower>().Length;

        bool placed = placementManager.TryPlace(BuildingType.Tower, x, z);

        int after = Object.FindObjectsByType<DefensiveTower>().Length;
        Assert.IsFalse(placed);
        Assert.AreEqual(before, after);
        Assert.IsNull(manager.Grid.GetHexTile(x, z).placedTower);
        Assert.AreEqual(expectedState, manager.Grid.GetHexTileState(x, z));
    }

    [TestCase(-1, 0)]
    [TestCase(15, 0)]
    [TestCase(0, -1)]
    [TestCase(0, 17)]
    [Category("BPR_3")]
    public void Place_OutsideGrid_CreatesNothingAndReturnsFalse(int x, int z)
    {
        int before = Object.FindObjectsByType<DefensiveTower>().Length;

        bool placed = placementManager.TryPlace(BuildingType.Tower, x, z); // an exception fails the test automatically

        int after = Object.FindObjectsByType<DefensiveTower>().Length;
        Assert.IsFalse(placed);
        Assert.AreEqual(before, after);
    }

    [Test, Category("BPR_3")]
    public void Place_SecondTimeOnSameTile_KeepsOriginalBuilding()
    {
        placementManager.TryPlace(BuildingType.Tower, 9, 8);
        GameObject original = manager.Grid.GetHexTile(9, 8).placedTower;
        int afterFirst = Object.FindObjectsByType<DefensiveTower>().Length;

        bool placed = placementManager.TryPlace(BuildingType.Tower, 9, 8);

        int afterSecond = Object.FindObjectsByType<DefensiveTower>().Length;
        Assert.IsFalse(placed);
        Assert.AreSame(original, manager.Grid.GetHexTile(9, 8).placedTower);
        Assert.AreEqual(afterFirst, afterSecond);
        Assert.AreEqual(TileState.Occupied, manager.Grid.GetHexTileState(9, 8));
    }

    // BPR-4

    [Test, Category("BPR_4")]
    public void Place_TowerPrefabIsNull_NothingCreatedTileStaysFreeErrorLogged()
    {
        typeof(GridPlacementManager)
            .GetField("towerPF", BindingFlags.NonPublic | BindingFlags.Instance)
            .SetValue(placementManager, null);

        int before = Object.FindObjectsByType<DefensiveTower>().Length;
        LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("Invalid building prefab.*"));

        bool placed = placementManager.TryPlace(BuildingType.Tower, 9, 8);

        int after = Object.FindObjectsByType<DefensiveTower>().Length;
        Assert.IsFalse(placed);
        Assert.AreEqual(before, after);
        Assert.IsNull(manager.Grid.GetHexTile(9, 8).placedTower);
        Assert.AreEqual(TileState.Free, manager.Grid.GetHexTileState(9, 8));
    }

    [Test, Category("BPR_4")]
    public void Place_GeneratorPrefabIsNull_NothingCreatedTileStaysFreeErrorLogged()
    {
        typeof(GridPlacementManager)
            .GetField("generatorPF", BindingFlags.NonPublic | BindingFlags.Instance)
            .SetValue(placementManager, null);

        int before = Object.FindObjectsByType<Generator>().Length;
        LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("Invalid building prefab.*"));

        bool placed = placementManager.TryPlace(BuildingType.Generator, 9, 8);

        int after = Object.FindObjectsByType<Generator>().Length;
        Assert.IsFalse(placed);
        Assert.AreEqual(before, after);
        Assert.IsNull(manager.Grid.GetHexTile(9, 8).placedTower);
        Assert.AreEqual(TileState.Free, manager.Grid.GetHexTileState(9, 8));
    }

    [Test, Category("BPR_4")]
    public void Place_PrefabWithoutBuildingComponent_NothingCreatedTileStaysFreeErrorLogged()
    {
        GameObject prefabWithoutBuilding = new GameObject("PrefabWithoutBuilding");

        typeof(GridPlacementManager)
            .GetField("towerPF", BindingFlags.NonPublic | BindingFlags.Instance)
            .SetValue(placementManager, prefabWithoutBuilding);

        LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("Invalid building prefab.*"));

        bool placed = placementManager.TryPlace(BuildingType.Tower, 9, 8);

        Assert.IsFalse(placed);
        Assert.IsNull(GameObject.Find("PrefabWithoutBuilding(Clone)"), "no instance may remain in the scene");
        Assert.IsNull(manager.Grid.GetHexTile(9, 8).placedTower);
        Assert.AreEqual(TileState.Free, manager.Grid.GetHexTileState(9, 8));

        Object.DestroyImmediate(prefabWithoutBuilding);
    }

    // BPR-5

    [UnityTest, Category("BPR_5")]
    public IEnumerator Remove_TileWithBuilding_DestroysBuildingAndFreesTile()
    {
        placementManager.TryPlace(BuildingType.Tower, 9, 8);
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

    // BPR-7

    [Test, Category("BPR_7")]
    public void Place_TypeNone_CreatesNothingReturnsFalseWithoutError()
    {
        int towersBefore = Object.FindObjectsByType<DefensiveTower>().Length;
        int generatorsBefore = Object.FindObjectsByType<Generator>().Length;

        bool placed = placementManager.TryPlace(BuildingType.None, 9, 8); // an unexpected error log fails the test

        Assert.IsFalse(placed);
        Assert.AreEqual(towersBefore, Object.FindObjectsByType<DefensiveTower>().Length);
        Assert.AreEqual(generatorsBefore, Object.FindObjectsByType<Generator>().Length);
        Assert.IsNull(manager.Grid.GetHexTile(9, 8).placedTower);
        Assert.AreEqual(TileState.Free, manager.Grid.GetHexTileState(9, 8));
    }

    // BPR-8

    [Test, Category("BPR_8")]
    public void SelectedType_IsInitiallyNone()
    {
        Assert.AreEqual(BuildingType.None, placementManager.SelectedType);
    }

    [Test, Category("BPR_8")]
    public void SelectBuilding_SelectsTheGivenType()
    {
        placementManager.SelectBuilding(BuildingType.Tower);

        Assert.AreEqual(BuildingType.Tower, placementManager.SelectedType);
    }

    [Test, Category("BPR_8")]
    public void SelectBuilding_OtherType_ReplacesTheSelection()
    {
        placementManager.SelectBuilding(BuildingType.Tower);
        placementManager.SelectBuilding(BuildingType.Generator);

        Assert.AreEqual(BuildingType.Generator, placementManager.SelectedType);
    }

    [Test, Category("BPR_8")]
    public void SelectBuilding_SameTypeAgain_ResetsTheSelectionToNone()
    {
        placementManager.SelectBuilding(BuildingType.Generator);
        placementManager.SelectBuilding(BuildingType.Generator);

        Assert.AreEqual(BuildingType.None, placementManager.SelectedType);
    }
}