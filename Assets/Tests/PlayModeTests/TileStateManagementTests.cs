using System.Reflection;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// PlayMode tests for the requirement "TileState management" (TSM-1 .. TSM-7).
/// The grid center is (7, 8). Boundary tiles along the row z = 8 (see Notes of the requirement):
/// x=8 d=1, x=9 d=2, x=10 d=3, x=11 d=4, x=12 d=5, x=13 d=6, x=14 d=7.
/// Further tiles in other directions: (6,7) (7,7) (6,9) (7,9) d=1, (8,9) d=2,
/// (7,12) d=4, (7,14) d=6, (7,15) d=7, (0,0) d=11.
/// Expected values are literals on purpose (the distance function of the code is not used).
/// "All other tiles keep their state" (TSM-5, TSM-7) is checked on sample tiles.
/// </summary>
public class TileStateManagementTests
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

    // TSM-1: d <= BEACON_RADIUS (1) -> Occupied

    [TestCase(7, 8)] // center, d = 0
    [TestCase(8, 8)] // d = 1
    [TestCase(6, 8)]
    [TestCase(6, 7)]
    [TestCase(7, 7)]
    [TestCase(6, 9)]
    [TestCase(7, 9)]
    [Category("TSM_1")]
    public void Initial_CenterAndNeighbours_AreOccupied(int x, int z)
    {
        Assert.AreEqual(TileState.Occupied, manager.Grid.GetHexTileState(x, z));
    }

    [Test, Category("TSM_1")]
    public void Initial_GridCenterIs7And8()
    {
        Vector2Int center = manager.Grid.GetGridCenter();

        Assert.AreEqual(7, center.x);
        Assert.AreEqual(8, center.y);
    }

    // TSM-2

    [TestCase(9, 8)]  // d = 2
    [TestCase(8, 9)]  // d = 2
    [TestCase(10, 8)] // d = 3
    [Category("TSM_2")]
    public void Initial_TilesAtDistance2And3_AreFree(int x, int z)
    {
        Assert.AreEqual(TileState.Free, manager.Grid.GetHexTileState(x, z));
    }

    // TSM-3

    [TestCase(11, 8)] // d = 4
    [TestCase(7, 12)] // d = 4
    [TestCase(12, 8)] // d = 5
    [TestCase(13, 8)] // d = 6
    [TestCase(7, 14)] // d = 6
    [Category("TSM_3")]
    public void Initial_TilesAtDistance4To6_AreBlocked(int x, int z)
    {
        Assert.AreEqual(TileState.Blocked, manager.Grid.GetHexTileState(x, z));
    }

    // TSM-4

    [TestCase(14, 8)] // d = 7
    [TestCase(7, 15)] // d = 7
    [TestCase(0, 0)]  // d = 11
    [Category("TSM_4")]
    public void Initial_TilesAtDistance7AndMore_ArePermanentBlocked(int x, int z)
    {
        Assert.AreEqual(TileState.PermanentBlocked, manager.Grid.GetHexTileState(x, z));
    }

    // TSM-5: ChangeTileState changes exactly the given tile

    [Test, Category("TSM_5")]
    public void ChangeTileState_SetsStateOfTheGivenTile()
    {
        manager.ChangeTileState(9, 8, TileState.Blocked); // was Free (TSM2)

        Assert.AreEqual(TileState.Blocked, manager.Grid.GetHexTileState(9, 8));
    }

    [Test, Category("TSM_5")]
    public void ChangeTileState_OtherTilesKeepTheirState()
    {
        manager.ChangeTileState(9, 8, TileState.Blocked);

        Assert.AreEqual(TileState.Free, manager.Grid.GetHexTileState(10, 8));
        Assert.AreEqual(TileState.Free, manager.Grid.GetHexTileState(8, 9));
        Assert.AreEqual(TileState.Occupied, manager.Grid.GetHexTileState(8, 8));
        Assert.AreEqual(TileState.Blocked, manager.Grid.GetHexTileState(11, 8));
        Assert.AreEqual(TileState.PermanentBlocked, manager.Grid.GetHexTileState(14, 8));
    }

    // TSM-6: the visual shows the state

    [Test, Category("TSM_6")]
    public void Visual_AfterGeneration_TilesShowMaterialOfTheirState()
    {
        MeshRenderer occupied = manager.Grid.GetHexTile(7, 8).visualTransform.GetComponent<MeshRenderer>();
        MeshRenderer free = manager.Grid.GetHexTile(9, 8).visualTransform.GetComponent<MeshRenderer>();
        MeshRenderer blocked = manager.Grid.GetHexTile(11, 8).visualTransform.GetComponent<MeshRenderer>();
        MeshRenderer permanent = manager.Grid.GetHexTile(14, 8).visualTransform.GetComponent<MeshRenderer>();

        Assert.AreSame(occMat, occupied.sharedMaterial, "Occupied");
        Assert.AreSame(freeMat, free.sharedMaterial, "Free");
        Assert.AreSame(blockMat, blocked.sharedMaterial, "Blocked");
        Assert.AreSame(permBlockMat, permanent.sharedMaterial, "PermanentBlocked");
    }

    [Test, Category("TSM_6")]
    public void Visual_AfterChangeToOccupied_ShowsOccupiedMaterial()
    {
        manager.ChangeTileState(9, 8, TileState.Occupied);

        MeshRenderer renderer = manager.Grid.GetHexTile(9, 8).visualTransform.GetComponent<MeshRenderer>();
        Assert.AreSame(occMat, renderer.sharedMaterial);
    }

    [Test, Category("TSM_6")]
    public void Visual_AfterChangeToBlocked_ShowsBlockedMaterial()
    {
        manager.ChangeTileState(9, 8, TileState.Blocked);

        MeshRenderer renderer = manager.Grid.GetHexTile(9, 8).visualTransform.GetComponent<MeshRenderer>();
        Assert.AreSame(blockMat, renderer.sharedMaterial);
    }

    [Test, Category("TSM_6")]
    public void Visual_AfterChangeToPermanentBlocked_ShowsPermanentBlockedMaterial()
    {
        manager.ChangeTileState(9, 8, TileState.PermanentBlocked);

        MeshRenderer renderer = manager.Grid.GetHexTile(9, 8).visualTransform.GetComponent<MeshRenderer>();
        Assert.AreSame(permBlockMat, renderer.sharedMaterial);
    }

    [Test, Category("TSM_6")]
    public void Visual_AfterChangeBackToFree_ShowsFreeMaterial()
    {
        manager.ChangeTileState(9, 8, TileState.Blocked);
        manager.ChangeTileState(9, 8, TileState.Free);

        MeshRenderer renderer = manager.Grid.GetHexTile(9, 8).visualTransform.GetComponent<MeshRenderer>();
        Assert.AreSame(freeMat, renderer.sharedMaterial);
    }


    // TSM-7
 

    [TestCase(-1, 0)]
    [TestCase(15, 0)]
    [TestCase(0, -1)]
    [TestCase(0, 17)]
    [Category("TSM_7")]
    public void OutsideGrid_AccessThrowsArgumentOutOfRange(int x, int z)
    {
        Assert.Throws<System.ArgumentOutOfRangeException>(() => manager.Grid.GetHexTile(x, z));
        Assert.Throws<System.ArgumentOutOfRangeException>(() => manager.Grid.GetHexTileState(x, z));
        Assert.Throws<System.ArgumentOutOfRangeException>(() => manager.ChangeTileState(x, z, TileState.Free));
    }

    [Test, Category("TSM_7")]
    public void OutsideGrid_ChangeTileState_ChangesNoState()
    {
        Assert.Throws<System.ArgumentOutOfRangeException>(() => manager.ChangeTileState(15, 0, TileState.Free));

        // the neighbouring tile inside the grid is unchanged
        Assert.AreEqual(TileState.PermanentBlocked, manager.Grid.GetHexTileState(14, 0));
    }
}