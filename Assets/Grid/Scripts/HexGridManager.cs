using UnityEngine;
using UnityEngine.InputSystem;


public class HexGridManager : MonoBehaviour
{
    public static HexGridManager Instance;

    // Data Dictionary
    public const int GRID_WIDTH = 15;
    public const int GRID_HEIGHT = 17;
    public const float CELL_SIZE = 1f;
    public static readonly Vector3 GRID_ORIGIN = new Vector3(-7f, 0.01f, -6f);
    public const int BEACON_RADIUS = 1;
    public const int INITIAL_BUILD_RADIUS = 3;
    public const int MAX_BUILD_RADIUS = 7;


    [Header("Prefabs & Parents")]
    [SerializeField] private Transform pfHexagon;
    [SerializeField] private Transform gridParent;
    
    [Header("Grid Settings")]
    [SerializeField] private bool generateGridOnStart = true;
    private bool showGrid = true;
    private int currentBuildRadius;

    [Header("Tile Visual Materials")]
    [SerializeField] private Material freeMaterial;
    [SerializeField] private Material occupiedMaterial;
    [SerializeField] private Material blockedMaterial;
    [SerializeField] private Material permanentBlockedMaterial;

    private HexGrid HexGrid;


    #region USABLE_FUNCTIONS

    // function to toggle showGrid and update the Grid (True = Grid / False = no Grid)
    public void SetBuildMode(bool active)
    {
        showGrid = active;
        gridParent.gameObject.SetActive(active);
    }

    // sets TileState of the GridObject and updates the Visual of the HexagonTile
    public void ChangeTileState(int x, int z, TileState newTileState)
    {
        HexGrid.SetHexTileState(x, z, newTileState);
        UpdateTileVisual(x, z);
    }

    // sets new currentBuildRadius and updates the HexTiles and the Visuals
    public void UpgradeBuildRadius(int amountToAdd = 1)
    {
        if (amountToAdd <= 0)
        {
            Debug.LogWarning("Invalid build radius amount: " + amountToAdd + " must be >0");
            return;
        }

        currentBuildRadius += amountToAdd;
        Vector2Int center = HexGrid.GetGridCenter();

        // get each GridObject and updates state from blocked to free if in new Radius
        for (int x = 0; x < HexGrid.GetGridWidth(); x++)
        {
            for (int z = 0; z < HexGrid.GetGridHeight(); z++)
            {
                GridObject gridObject = HexGrid.GetHexTile(x, z);
                if (gridObject == null) 
                    continue;

                int distance = HexGrid.GetHexTileDistance(x, z, center.x, center.y);

                if (gridObject.state == TileState.Blocked && distance <= currentBuildRadius)
                {
                    ChangeTileState(x, z, TileState.Free);
                }
            }
        }
    }

    public bool IsBeaconTile(int x, int z)
    {
        if (!HexGrid.IsInsideGrid(x, z))
            return false;

        Vector2Int center = HexGrid.GetGridCenter();
        return HexGrid.GetHexTileDistance(x, z, center.x, center.y) <= BEACON_RADIUS;
    }


    // Getter
    public HexGrid Grid => HexGrid;
    public bool HasGrid => HexGrid != null;
    public bool ShowGrid => showGrid;




    #endregion




    #region GRID_SETUP
    private void Awake()
    {   
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        // set BuildRadius
        currentBuildRadius = INITIAL_BUILD_RADIUS;

        if (generateGridOnStart)
        {
            GenerateGrid();
        }
    }

    private void GenerateGrid()
    {
        if (pfHexagon == null)
        {
            Debug.LogError("pfHexagon is not assigned.");
            return;
        }


        HexGrid = new HexGrid(GRID_WIDTH, GRID_HEIGHT, CELL_SIZE, GRID_ORIGIN);

        // get the center of the Grid
        Vector2Int center = HexGrid.GetGridCenter();

        // set the hex prefabs
        for (int x = 0; x < GRID_WIDTH; x++) {
            for (int z = 0; z < GRID_HEIGHT; z++) {
                Transform visualTransform = Instantiate(
                    pfHexagon, 
                    HexGrid.GetHexTileWorldPosition(x, z), 
                    Quaternion.Euler(90, 0, 0),
                    gridParent
                    );

                HexGrid.GetHexTile(x, z).visualTransform = visualTransform;

                // set initial Tilestates for each HexTile
                TileState initialState = DetermineInitialTileState(x, z, center);
                HexGrid.SetHexTileState(x, z, initialState);
                UpdateTileVisual(x, z); // Set Visual
            }
        }
    }

    // sets the rules for the initial TileState of a given HexTile and the center of the grid
    private TileState DetermineInitialTileState(int x, int z, Vector2Int center)
    {
        // central HexTiles occupied by the beacon
        if (IsBeaconTile(x, z))
            return TileState.Occupied;


        int distance = HexGrid.GetHexTileDistance(x, z, center.x, center.y);

        // outside of buildable map (the forrest)
        if (distance >= MAX_BUILD_RADIUS)
            return TileState.PermanentBlocked;

        // initial buildable HexTiles
        if (distance <= INITIAL_BUILD_RADIUS)
            return TileState.Free;

        // the rest of the HexTiles is by default blocked until they get unlocked
        return TileState.Blocked;
    }

    #endregion




    #region TILE_STATE/VISUALS
    private void UpdateTileVisual(int x, int z)
    {
        // get GridObject
        GridObject gridObject = HexGrid.GetHexTile(x, z);
        if (gridObject.visualTransform == null)
            return;

        // get MeshRenderer
        MeshRenderer renderer = gridObject.visualTransform.GetComponent<MeshRenderer>(); 
        if (renderer == null) 
            return;

        // set the right material for the object state
        switch (gridObject.state)
        {
            case TileState.Free:
                renderer.sharedMaterial = freeMaterial;
                break;
            case TileState.Occupied:
                renderer.sharedMaterial = occupiedMaterial;
                break;
            case TileState.Blocked:
                renderer.sharedMaterial = blockedMaterial;
                break;
            case TileState.PermanentBlocked:
                renderer.sharedMaterial = permanentBlockedMaterial;
                break;
        }

    }


    #endregion

    



    

    // raycasting to get Mouse position on grid
    public static Vector3 GetMouseWorldPosition() {
    return GetMouseWorldPositionOnGround(Mouse.current.position.ReadValue(), Camera.main);
    }

    public static Vector3 GetMouseWorldPositionOnGround(Vector3 screenPosition, Camera worldCamera) {
        Ray ray = worldCamera.ScreenPointToRay(screenPosition);
        Plane groundPlane = new Plane(Vector3.up, Vector3.zero);

        if (groundPlane.Raycast(ray, out float distance)) {
            return ray.GetPoint(distance);
        }

        return Vector3.zero;
    }
}
