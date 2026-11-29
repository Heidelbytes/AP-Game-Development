using NUnit.Framework;
using UnityEngine;

/// <summary>
/// EditMode tests for the HexGrid part of the requirement "Hex-Grid Initialization":
/// HGI-1 (dimensions, tile coordinates) and HGI-3 (world position of tile (0,0), round trip).
/// HGI-2 and HGI-4 need the HexGridManager and are tested in HexGridInitializationPlayModeTests.
/// Expected values are literals on purpose (do not read them from the code under test).
/// </summary>
public class HexGridInitializationTests
{

    private HexGrid grid;

    [SetUp]
    public void Setup()
    {
        // Data Dictionary: GRID_WIDTH 15, GRID_HEIGHT 17, CELL_SIZE 1, GRID_ORIGIN (-7, 0.01, -6)
        grid = new HexGrid(15, 17, 1f, new Vector3(-7f, 0.01f, -6f));
    }

    // HGI-1

    [Test, Category("HGI_1")]
    public void Grid_HasWidth15AndHeight17()
    {
        Assert.AreEqual(15, grid.GetGridWidth());
        Assert.AreEqual(17, grid.GetGridHeight());
    }

    [Test, Category("HGI_1")]
    public void Grid_EveryCoordinateHasGridObjectWithOwnCoordinates()
    {
        for (int x = 0; x < 15; x++)
        {
            for (int z = 0; z < 17; z++)
            {
                GridObject tile = grid.GetHexTile(x, z);

                Assert.IsNotNull(tile);
                Assert.AreEqual(x, tile.x);
                Assert.AreEqual(z, tile.z);
            }
        }
    }

    // HGI-3

    [Test, Category("HGI_3")]
    public void WorldPosition_OfTile00_IsGridOrigin()
    {
        Vector3 expected = new Vector3(-7f, 0.01f, -6f);

        Assert.AreEqual(expected, grid.GetHexTileWorldPosition(0, 0));
    }

    [Test, Category("HGI_3")]
    public void WorldToHexTile_RoundTrip_ReturnsOwnCoordinatesForAllTiles()
    {
        for (int x = 0; x < 15; x++)
        {
            for (int z = 0; z < 17; z++)
            {
                Vector3 world = grid.GetHexTileWorldPosition(x, z);

                int resultX, resultZ;
                grid.WorldToHexTile(world, out resultX, out resultZ);

                Assert.AreEqual(x, resultX, "x of tile (" + x + "," + z + ")");
                Assert.AreEqual(z, resultZ, "z of tile (" + x + "," + z + ")");
            }
        }
    }
}