public enum BuildingType { None, Tower, Generator }

public interface IUpgradable
{
    bool CanUpgrade { get; }
    int UpgradeCost { get; }
    void Upgrade();
}

public interface IBuilding : IUpgradable
{
    int RefundValue { get; }
    void Initialize(GridPlacementManager placementManager, int x, int z);
}