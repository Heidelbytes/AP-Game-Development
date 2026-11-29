using NUnit.Framework;
using UnityEngine;

/// <summary>
/// EditMode tests for the requirement "Valid Placement Position":
/// VPP-1 (IsInsideGrid on the HexGrid) and VPP-4 (static GridPlacementManager.IsBuildableState).
/// VPP-2 and VPP-3 need the managers and are tested in ValidPlacementPositionPlayModeTests.
/// That GridInteractionManager.HandleHover really uses IsBuildableState is verified by code review.
/// </summary>
public class ValidPlacementPositionTests
{
    private HexGrid grid;

    [SetUp]
    public void Setup()
    {
        grid = new HexGrid(15, 17, 1f, new Vector3(-7f, 0.01f, -6f));
    }

    // VPP-1

    [TestCase(0, 0, true)]
    [TestCase(14, 16, true)]
    [TestCase(7, 8, true)]
    [TestCase(-1, 0, false)]
    [TestCase(15, 0, false)]
    [TestCase(0, -1, false)]
    [TestCase(0, 17, false)]
    [Category("VPP_1")]
    public void IsInsideGrid_IsTrueExactlyForCoordinatesInside15x17(int x, int z, bool expected)
    {
        Assert.AreEqual(expected, grid.IsInsideGrid(x, z));
    }

    // VPP-4

    [TestCase(TileState.Free, true)]
    [TestCase(TileState.Occupied, false)]
    [TestCase(TileState.Blocked, false)]
    [TestCase(TileState.PermanentBlocked, false)]
    [Category("VPP_4")]
    public void IsBuildableState_IsTrueOnlyForFree(TileState state, bool expected)
    {
        Assert.AreEqual(expected, GridPlacementManager.IsBuildableState(state));
    }
}