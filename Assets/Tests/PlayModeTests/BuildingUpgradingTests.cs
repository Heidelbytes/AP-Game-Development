using System.Reflection;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// PlayMode tests for the requirement "Building Upgrading (Grid)" (UPG-1 .. UPG-6).
/// Tiles (grid center (7, 8)): (9,8) and (10,8) Free, (7,8) (8,8) (6,9) Beacon tiles (Occupied, d <= 1),
/// (11,8) Blocked, (14,8) PermanentBlocked.
/// Default configuration (Data Dictionary):
///   Tower / Generator: MAX_LEVEL = 2, MAX_HEALTH_POINTS = 100 / 150 / 200
///   Core Beacon:       MAX_LEVEL = 2, MAX_HEALTH_POINTS = 200 / 300 / 500
/// The Core Beacon has no Level getter, so its level is observed via CurrentHealth (a level-up heals fully).
/// Expected values are literals on purpose.
///
/// Not part of these tests: the effects of a level-up on the entity (DT, GEN, CBH) and the build radius
/// increase of a Beacon upgrade (BRU-4). Costs, crystals and the building phase belong to the economy requirements.
/// </summary>
public class BuildingUpgradeTests
{
    private const int BEACON_HEALTH_LEVEL_0 = 200;
    private const int BEACON_HEALTH_LEVEL_1 = 300;
    private const int BEACON_HEALTH_LEVEL_2 = 500;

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


    // UPG-1: Building below MAX_LEVEL


    [Test, Category("UPG_1")]
    public void TryUpgrade_TowerBelowMaxLevel_ReturnsTrueAndRaisesLevelByOne()
    {
        placementManager.TryPlace(BuildingType.Tower, 9, 8);
        DefensiveTower tower = GetTower(9, 8);

        bool upgraded = placementManager.TryUpgrade(9, 8);

        Assert.IsTrue(upgraded);
        Assert.AreEqual(1, tower.Level);

        Assert.IsTrue(placementManager.TryUpgrade(9, 8));
        Assert.AreEqual(2, tower.Level);
    }

    [Test, Category("UPG_1")]
    public void TryUpgrade_GeneratorBelowMaxLevel_ReturnsTrueAndRaisesLevelByOne()
    {
        placementManager.TryPlace(BuildingType.Generator, 9, 8);
        Generator generator = GetGenerator(9, 8);

        bool upgraded = placementManager.TryUpgrade(9, 8);

        Assert.IsTrue(upgraded);
        Assert.AreEqual(1, generator.Level);

        Assert.IsTrue(placementManager.TryUpgrade(9, 8));
        Assert.AreEqual(2, generator.Level);
    }

    [Test, Category("UPG_1")]
    public void TryUpgrade_OtherBuildingsKeepTheirLevel()
    {
        placementManager.TryPlace(BuildingType.Tower, 9, 8);
        placementManager.TryPlace(BuildingType.Tower, 10, 8);
        placementManager.TryPlace(BuildingType.Generator, 8, 9);
        DefensiveTower upgradedTower = GetTower(9, 8);
        DefensiveTower otherTower = GetTower(10, 8);
        Generator otherGenerator = GetGenerator(8, 9);

        placementManager.TryUpgrade(9, 8);

        Assert.AreEqual(1, upgradedTower.Level);
        Assert.AreEqual(0, otherTower.Level);
        Assert.AreEqual(0, otherGenerator.Level);
    }


    // UPG-2: Building at MAX_LEVEL


    [Test, Category("UPG_2")]
    public void TryUpgrade_TowerAtMaxLevel_ReturnsFalseAndChangesNothing()
    {
        placementManager.TryPlace(BuildingType.Tower, 9, 8);
        DefensiveTower tower = GetTower(9, 8);
        placementManager.TryUpgrade(9, 8);
        placementManager.TryUpgrade(9, 8);
        tower.SetCurrentHealth(77);

        bool upgraded = true;
        Assert.DoesNotThrow(() => upgraded = placementManager.TryUpgrade(9, 8));

        Assert.IsFalse(upgraded);
        Assert.AreEqual(2, tower.Level);
        Assert.AreEqual(77, tower.CurrentHealth);
    }

    [Test, Category("UPG_2")]
    public void TryUpgrade_GeneratorAtMaxLevel_ReturnsFalseAndChangesNothing()
    {
        placementManager.TryPlace(BuildingType.Generator, 9, 8);
        Generator generator = GetGenerator(9, 8);
        placementManager.TryUpgrade(9, 8);
        placementManager.TryUpgrade(9, 8);
        generator.SetCurrentHealth(50);

        bool upgraded = true;
        Assert.DoesNotThrow(() => upgraded = placementManager.TryUpgrade(9, 8));

        Assert.IsFalse(upgraded);
        Assert.AreEqual(2, generator.Level);
        Assert.AreEqual(50, generator.CurrentHealth);
    }


    // UPG-3: Beacon tiles

    [TestCase(7, 8)] // center
    [TestCase(8, 8)] // d = 1
    [TestCase(6, 9)] // d = 1
    [Category("UPG_3")]
    public void TryUpgrade_BeaconTileBelowMaxLevel_ReturnsTrueAndUpgradesBeacon(int x, int z)
    {
        Assert.AreEqual(BEACON_HEALTH_LEVEL_0, beacon.CurrentHealth);

        bool upgraded = placementManager.TryUpgrade(x, z);

        Assert.IsTrue(upgraded);
        Assert.AreEqual(BEACON_HEALTH_LEVEL_1, beacon.CurrentHealth);
        Assert.IsTrue(beacon.CanUpgrade);
    }

    [Test, Category("UPG_3")]
    public void TryUpgrade_BeaconTileTwice_BeaconReachesMaxLevel()
    {
        Assert.IsTrue(placementManager.TryUpgrade(7, 8));
        Assert.IsTrue(placementManager.TryUpgrade(7, 8));

        Assert.AreEqual(BEACON_HEALTH_LEVEL_2, beacon.CurrentHealth);
        Assert.IsFalse(beacon.CanUpgrade);
    }

    [Test, Category("UPG_3")]
    public void TryUpgrade_BeaconAtMaxLevel_ReturnsFalseAndChangesNothing()
    {
        placementManager.TryUpgrade(7, 8);
        placementManager.TryUpgrade(7, 8);

        bool upgraded = true;
        Assert.DoesNotThrow(() => upgraded = placementManager.TryUpgrade(7, 8));

        Assert.IsFalse(upgraded);
        Assert.AreEqual(BEACON_HEALTH_LEVEL_2, beacon.CurrentHealth);
        Assert.IsFalse(beacon.CanUpgrade);
    }

    [Test, Category("UPG_3")]
    public void TryUpgrade_BeaconTile_WithoutBeaconAssigned_ReturnsFalse()
    {
        SetField(placementManager, "coreBeacon", null);

        bool upgraded = true;
        Assert.DoesNotThrow(() => upgraded = placementManager.TryUpgrade(7, 8));

        Assert.IsFalse(upgraded);
        Assert.AreEqual(BEACON_HEALTH_LEVEL_0, beacon.CurrentHealth);
    }

    // UPG-4: nothing to upgrade

    [TestCase(9, 8, TileState.Free)]
    [TestCase(11, 8, TileState.Blocked)]
    [TestCase(14, 8, TileState.PermanentBlocked)]
    [Category("UPG_4")]
    public void TryUpgrade_TileWithoutBuildingAndNoBeaconTile_ReturnsFalseAndChangesNothing(
        int x, int z, TileState expectedState)
    {
        bool upgraded = true;
        Assert.DoesNotThrow(() => upgraded = placementManager.TryUpgrade(x, z));

        Assert.IsFalse(upgraded);
        Assert.AreEqual(expectedState, manager.Grid.GetHexTileState(x, z));
        Assert.IsNull(manager.Grid.GetHexTile(x, z).placedTower);
        Assert.AreEqual(BEACON_HEALTH_LEVEL_0, beacon.CurrentHealth);
        Assert.AreEqual(0, Object.FindObjectsByType<DefensiveTower>().Length - 1,
            "only the prefab stand-in may exist, no tower was created"); // 1 = TowerPrefab
    }

    // UPG-5: outside the grid

    [TestCase(-1, 0)]
    [TestCase(15, 0)]
    [TestCase(0, -1)]
    [TestCase(0, 17)]
    [Category("UPG_5")]
    public void TryUpgrade_OutsideGrid_ReturnsFalseAndThrowsNoException(int x, int z)
    {
        bool upgraded = true;

        Assert.DoesNotThrow(() => upgraded = placementManager.TryUpgrade(x, z));

        Assert.IsFalse(upgraded);
        Assert.AreEqual(BEACON_HEALTH_LEVEL_0, beacon.CurrentHealth);
    }

    // UPG-6: no side effects on tiles and placed building

    [Test, Category("UPG_6")]
    public void TryUpgrade_Success_KeepsTileStateAndBuildingInstance()
    {
        placementManager.TryPlace(BuildingType.Tower, 9, 8);
        GameObject original = manager.Grid.GetHexTile(9, 8).placedTower;

        placementManager.TryUpgrade(9, 8);

        Assert.AreSame(original, manager.Grid.GetHexTile(9, 8).placedTower);
        Assert.AreEqual(TileState.Occupied, manager.Grid.GetHexTileState(9, 8));
    }

    [Test, Category("UPG_6")]
    public void TryUpgrade_AtMaxLevel_KeepsTileStateAndBuildingInstance()
    {
        placementManager.TryPlace(BuildingType.Generator, 9, 8);
        GameObject original = manager.Grid.GetHexTile(9, 8).placedTower;
        placementManager.TryUpgrade(9, 8);
        placementManager.TryUpgrade(9, 8);

        bool upgraded = placementManager.TryUpgrade(9, 8);

        Assert.IsFalse(upgraded);
        Assert.AreSame(original, manager.Grid.GetHexTile(9, 8).placedTower);
        Assert.AreEqual(TileState.Occupied, manager.Grid.GetHexTileState(9, 8));
    }

    [Test, Category("UPG_6")]
    public void TryUpgrade_OnBuilding_OtherTilesKeepTheirState()
    {
        placementManager.TryPlace(BuildingType.Tower, 9, 8);

        placementManager.TryUpgrade(9, 8);

        Assert.AreEqual(TileState.Free, manager.Grid.GetHexTileState(10, 8));
        Assert.AreEqual(TileState.Occupied, manager.Grid.GetHexTileState(7, 8));
        Assert.AreEqual(TileState.Blocked, manager.Grid.GetHexTileState(11, 8));
        Assert.AreEqual(TileState.PermanentBlocked, manager.Grid.GetHexTileState(14, 8));
    }

    // Helpers

    private DefensiveTower GetTower(int x, int z)
    {
        return manager.Grid.GetHexTile(x, z).placedTower.GetComponent<DefensiveTower>();
    }

    private Generator GetGenerator(int x, int z)
    {
        return manager.Grid.GetHexTile(x, z).placedTower.GetComponent<Generator>();
    }

    private static void SetField(object target, string fieldName, object value)
    {
        FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.IsNotNull(field, "Expected private field '" + fieldName + "' on " + target.GetType().Name);
        field.SetValue(target, value);
    }
}