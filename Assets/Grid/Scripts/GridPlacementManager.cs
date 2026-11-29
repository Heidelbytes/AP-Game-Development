using UnityEngine;

public class GridPlacementManager : MonoBehaviour
{
    private const float BUILDING_HEIGHT_OFFSET = 0.5f;


    [SerializeField] private HexGridManager gridManager;
    [SerializeField] private GameObject towerPF;
   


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



    public void TryPlaceTower(int x, int z) 
    {
        if (!IsBuildable(x, z))
            return;

        if (towerPF == null || !towerPF.TryGetComponent<DefensiveTower>(out _))
        {
            Debug.LogError("Invalid tower prefab: towerPF is not assigned or has no DefensiveTower component.");
            return;
        }

        GridObject current = gridManager.Grid.GetHexTile(x, z);

        GameObject tower = Instantiate(
            towerPF, 
            current.visualTransform.position + new Vector3(0, BUILDING_HEIGHT_OFFSET, 0), 
            Quaternion.identity
            );
        current.placedTower = tower;

        DefensiveTower defensiveTower = tower.GetComponent<DefensiveTower>();
        defensiveTower.Initialize(this, x, z);

        gridManager.ChangeTileState(x, z, TileState.Occupied);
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


}
