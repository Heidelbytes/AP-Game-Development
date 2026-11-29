using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// PlayMode tests for the requirement "Build Radius Upgrade" (BRU-1 .. BRU-3).
/// Sample tiles (grid center (7, 8)):
///   d = 4: (11,8) (3,8) (7,12) (7,4)     d = 5: (12,8)     d = 6: (13,8) (7,14)
///   d >= 7: (14,8) (7,15) (0,0)          Free at start: (9,8) d = 2, (10,8) d = 3      Beacon: (7,8)
/// A placed building is simulated with ChangeTileState(.., Occupied), BRU does not depend on placement.
/// CountTiles is only needed because BRU-1 speaks of "all 24 tiles".
///
/// BRU-3 does not name the warning text. The tests expect a message starting with
/// "Invalid build radius amount", so the code has to log exactly such a warning.
/// </summary>
public class BuildRadiusUpgradeTests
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
        Assert.AreEqual(TileState.Occupied, manager.Grid.GetHexTileState(7, 8));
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
    [TestCase(13, 8)] // d = 6
    [TestCase(7, 14)] // d = 6
    [Category("BRU_2")]
    public void Upgrade10_BlockedTilesAtDistance2To6_BecomeFree(int x, int z)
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
    public void UpgradeWithZeroOrNegativeAmount_ChangesNothingAndLogsWarning(int amount)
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

    // Helper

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