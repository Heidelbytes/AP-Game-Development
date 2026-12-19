using System;
using UnityEngine;

public class GridPlacementManager : MonoBehaviour
{
    private const float BUILDING_HEIGHT_OFFSET = 0.05f;


    [SerializeField] private HexGridManager gridManager;
    [SerializeField] private GameObject towerPF;
    [SerializeField] private GameObject generatorPF;
    [SerializeField] private CoreBeacon coreBeacon;

    private BuildingType selectedType = BuildingType.None;
    public BuildingType SelectedType => selectedType;


    public static bool IsBuildableState(TileState state) 
    { 
        return state == TileState.Free; 
    }

    public bool IsBuildable(int x, int z)
    {
        if (!gridManager.Grid.IsInsideGrid(x, z))
            return false;

        return IsBuildableState(gridManager.Grid.GetHexTileState(x, z));
    }



    // Key 1 / 2 
    public void SelectBuilding(BuildingType type)
    {
        selectedType = (selectedType == type) ? BuildingType.None : type;
    }



    public bool TryPlace(BuildingType type, int x, int z) 
    {
        if (type == BuildingType.None || !IsBuildable(x, z))
            return false;

        GameObject prefab = GetPrefab(type);
        if (prefab == null || !prefab.TryGetComponent<IBuilding>(out _))
        {
            Debug.LogError("Invalid building prefab: prefab of type " + type + "is not assigned or has no IBuilding component");
            return false;
        }

        // Crystal check that there are enough left for the initial cost
        // And subtract the inital costs

        GridObject current = gridManager.Grid.GetHexTile(x, z);

        GameObject building = Instantiate(
            prefab, 
            current.visualTransform.position + new Vector3(0, BUILDING_HEIGHT_OFFSET, 0), 
            Quaternion.identity
            );
        current.placedTower = building;

        building.GetComponent<IBuilding>().Initialize(this, x, z);

        gridManager.ChangeTileState(x, z, TileState.Occupied);

        return true;
    }

    public bool TryUpgrade(int x, int  z)
    {
         IUpgradable target = GetUpgradable(x, z);
        if (target == null || !target.CanUpgrade)
            return false;

        // check if there are enough crystals to buy upgrade
        // And subtract crystals

        target.Upgrade();
        return true;
    }

    public bool TryRefund(int x, int z)
    {
        if (!gridManager.Grid.IsInsideGrid(x, z))
            return false;

        GridObject current = gridManager.Grid.GetHexTile(x, z);
        if (current.placedTower == null || !current.placedTower.TryGetComponent<IBuilding>(out IBuilding building))
            return false;

        // add crystal refund value to the score

        RemoveTower(x, z);
        return true;
    }


    public void RemoveTower(int x, int z)
    {
        GridObject current = gridManager.Grid.GetHexTile(x, z);

        if (current.placedTower == null)
            return;

        Destroy(current.placedTower);

        current.placedTower = null;

        gridManager.ChangeTileState(x, z, TileState.Free);
    }


    private GameObject GetPrefab(BuildingType type)
    {
        switch (type)
        {
            case BuildingType.Tower: return towerPF;
            case BuildingType.Generator: return generatorPF;
            default: return null;
        }
    }

    private IUpgradable GetUpgradable(int x, int z)
    {
        if (!gridManager.Grid.IsInsideGrid(x, z))
            return null;

        GridObject current = gridManager.Grid.GetHexTile(x, z);
        if (current.placedTower != null)
            return current.placedTower.GetComponent<IUpgradable>();

        if (gridManager.IsBeaconTile(x, z) && coreBeacon != null)
            return coreBeacon;

        return null;
    }

}
