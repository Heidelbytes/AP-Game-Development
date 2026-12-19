using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// PlayMode tests for the requirement "Build Radius Upgrade" (BRU-1 .. BRU-5).
/// Sample tiles (grid center (7, 8)):
///   d = 4: (11,8) (3,8) (7,12) (7,4)     d = 5: (12,8)     d = 6: (13,8) (7,14)
///   d >= 7: (14,8) (7,15) (0,0)          Free at start: (9,8) d = 2, (10,8) d = 3
///   Beacon tiles (d <= 1): (7,8) (8,8) (6,9)
/// A placed building is simulated with ChangeTileState(.., Occupied), BRU does not depend on placement.
/// CountTiles is only needed because BRU-1 speaks of "all 24 tiles".
/// Expected values are literals on purpose (BUILD_RADIUS_PER_BEACON_UPGRADE = 1, Beacon MAX_LEVEL = 2).
///
/// BRU-3: the tests expect a warning starting with "Invalid build radius amount".
/// BRU-4 / BRU-5 use GridPlacementManager.TryUpgrade together with a real CoreBeacon.
/// </summary>
public class BuildRadiusUpgradeTests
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

        placementManagerGO = new GameObject("GridPlacementManager");
        placementManager = placementManagerGO.AddComponent<GridPlacementManager>();
        SetField(placementManager, "gridManager", manager);
        SetField(placementManager, "coreBeacon", beacon);
    }

    [TearDown]
    public void TearDown()
    {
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

    // BRU-1

    [TestCase(11, 8)]
    [TestCase(3, 8)]
    [TestCase(7, 12)]
    [TestCase(7, 4)]
    [Category("BRU_1")]
    public void Initially_TilesAtDistance4_AreNotFree(int x, int z)
    {
        Assert.AreNotEqual(TileState.Free, manager.Grid.GetHexTileState(x, z));
    }

    [TestCase(11, 8)]
    [TestCase(3, 8)]
    [TestCase(7, 12)]
    [TestCase(7, 4)]
    [Category("BRU_1")]
    public void Upgrade1_TilesAtDistance4_AreFree(int x, int z)
    {
        manager.UpgradeBuildRadius(1);

        Assert.AreEqual(TileState.Free, manager.Grid.GetHexTileState(x, z));
    }

    [Test, Category("BRU_1")]
    public void Upgrade1_Exactly24TilesBecomeFree()
    {
        int freeBefore = CountTiles(TileState.Free);

        manager.UpgradeBuildRadius(1);

        Assert.AreEqual(24, CountTiles(TileState.Free) - freeBefore);
    }

    [TestCase(12, 8)] // d = 5
    [TestCase(13, 8)] // d = 6
    [TestCase(7, 14)] // d = 6
    [Category("BRU_1")]
    public void Upgrade1_TilesAtDistance5And6_AreStillBlocked(int x, int z)
    {
        manager.UpgradeBuildRadius(1);

        Assert.AreEqual(TileState.Blocked, manager.Grid.GetHexTileState(x, z));
    }

    // BRU-2

    [Test, Category("BRU_2")]
    public void Upgrade_OccupiedTilesKeepTheirState()
    {
        manager.ChangeTileState(9, 8, TileState.Occupied); // stands in for a placed building

        manager.UpgradeBuildRadius(1);

        Assert.AreEqual(TileState.Occupied, manager.Grid.GetHexTileState(9, 8));
        Assert.AreEqual(TileState.Occupied, manager.Grid.GetHexTileState(7, 8)); // Beacon
    }

    [TestCase(9, 8)]
    [TestCase(10, 8)]
    [Category("BRU_2")]
    public void Upgrade_FreeTilesKeepTheirState(int x, int z)
    {
        manager.UpgradeBuildRadius(1);

        Assert.AreEqual(TileState.Free, manager.Grid.GetHexTileState(x, z));
    }

    [TestCase(11, 8)] // d = 4
    [TestCase(12, 8)] // d = 5
    [TestCase(13, 8)] // d = 6
    [TestCase(7, 14)] // d = 6
    [Category("BRU_2")]
    public void Upgrade10_BlockedTilesAtDistance4To6_BecomeFree(int x, int z)
    {
        manager.UpgradeBuildRadius(10);

        Assert.AreEqual(TileState.Free, manager.Grid.GetHexTileState(x, z));
    }

    [TestCase(14, 8)] // d = 7
    [TestCase(7, 15)] // d = 7
    [TestCase(0, 0)]  // d = 11
    [Category("BRU_2")]
    public void Upgrade10_TilesAtDistance7AndMore_StayPermanentBlocked(int x, int z)
    {
        manager.UpgradeBuildRadius(10);

        Assert.AreEqual(TileState.PermanentBlocked, manager.Grid.GetHexTileState(x, z));
    }

    // BRU-3

    [TestCase(0)]
    [TestCase(-1)]
    [Category("BRU_3")]
    public void UpgradeWithZeroOrNegativeAmount_ChangesNoTileAndLogsWarning(int amount)
    {
        int freeBefore = CountTiles(TileState.Free);
        int blockedBefore = CountTiles(TileState.Blocked);
        LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("Invalid build radius amount.*"));

        manager.UpgradeBuildRadius(amount);

        Assert.AreEqual(freeBefore, CountTiles(TileState.Free));
        Assert.AreEqual(blockedBefore, CountTiles(TileState.Blocked));
        Assert.AreEqual(TileState.Free, manager.Grid.GetHexTileState(10, 8));
        Assert.AreEqual(TileState.Blocked, manager.Grid.GetHexTileState(11, 8));
    }

    [TestCase(0)]
    [TestCase(-1)]
    [Category("BRU_3")]
    public void UpgradeWithZeroOrNegativeAmount_DoesNotChangeTheRadius(int amount)
    {
        LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("Invalid build radius amount.*"));
        manager.UpgradeBuildRadius(amount);

        manager.UpgradeBuildRadius(1); // radius must be 3 + 1, not 3 + 1 + amount

        Assert.AreEqual(TileState.Free, manager.Grid.GetHexTileState(11, 8));    // d = 4
        Assert.AreEqual(TileState.Blocked, manager.Grid.GetHexTileState(12, 8)); // d = 5
    }

    // BRU-4

    [TestCase(7, 8)] // center
    [TestCase(8, 8)] // d = 1
    [TestCase(6, 9)] // d = 1
    [Category("BRU_4")]
    public void TryUpgradeOnBeaconTile_ReturnsTrueAndUpgradesBeacon(int x, int z)
    {
        Assert.AreEqual(25, beacon.UpgradeCost); // level 0

        bool upgraded = placementManager.TryUpgrade(x, z);

        Assert.IsTrue(upgraded);
        Assert.AreEqual(50, beacon.UpgradeCost); // level 1
    }

    [Test, Category("BRU_4")]
    public void TryUpgradeOnBeaconTile_RaisesBuildRadiusByOne()
    {
        placementManager.TryUpgrade(7, 8);

        Assert.AreEqual(TileState.Free, manager.Grid.GetHexTileState(11, 8));    // d = 4
        Assert.AreEqual(TileState.Free, manager.Grid.GetHexTileState(7, 12));    // d = 4
        Assert.AreEqual(TileState.Blocked, manager.Grid.GetHexTileState(12, 8)); // d = 5
    }

    [Test, Category("BRU_4")]
    public void TryUpgradeOnBeaconTile_Twice_RadiusRisesByOneEachTime()
    {
        placementManager.TryUpgrade(7, 8);
        placementManager.TryUpgrade(7, 8);

        Assert.AreEqual(TileState.Free, manager.Grid.GetHexTileState(12, 8));    // d = 5
        Assert.AreEqual(TileState.Blocked, manager.Grid.GetHexTileState(13, 8)); // d = 6
    }

    // BRU-5

    [Test, Category("BRU_5")]
    public void TryUpgradeOnBeaconAtMaxLevel_ReturnsFalseAndRadiusStays()
    {
        Assert.IsTrue(placementManager.TryUpgrade(7, 8));  // level 1, radius 4
        Assert.IsTrue(placementManager.TryUpgrade(7, 8));  // level 2, radius 5

        bool upgraded = placementManager.TryUpgrade(7, 8); // MAX_LEVEL reached

        Assert.IsFalse(upgraded);
        Assert.AreEqual(TileState.Free, manager.Grid.GetHexTileState(12, 8));    // d = 5 still Free
        Assert.AreEqual(TileState.Blocked, manager.Grid.GetHexTileState(13, 8)); // d = 6 still Blocked
    }

    [Test, Category("BRU_5")]
    public void TryUpgradeOnBeaconTile_WithoutBeaconAssigned_ReturnsFalseAndRadiusStays()
    {
        SetField(placementManager, "coreBeacon", null);

        bool upgraded = placementManager.TryUpgrade(7, 8);

        Assert.IsFalse(upgraded);
        Assert.AreEqual(TileState.Blocked, manager.Grid.GetHexTileState(11, 8)); // d = 4 still Blocked
    }


    // Helpers

    private static void SetField(object target, string fieldName, object value)
    {
        FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.IsNotNull(field, "Expected private field '" + fieldName + "' on " + target.GetType().Name);
        field.SetValue(target, value);
    }

    private int CountTiles(TileState state)
    {
        int count = 0;
        for (int x = 0; x < 15; x++)
            for (int z = 0; z < 17; z++)
                if (manager.Grid.GetHexTileState(x, z) == state)
                    count++;
        return count;
    }
}