using UnityEngine;

public class DefensiveTower : MonoBehaviour
{
    [Header("Stats")]
    public int health;
    public int attackDamage;

    private GridPlacementManager placementManager;

    private int gridX;
    private int gridZ;


    public void Initialize(
        GridPlacementManager placementManager,
        int x,
        int z)
    {
        this.placementManager = placementManager;

        gridX = x;
        gridZ = z;
    }


    // This is called by the EnemyAI script when it attacks

    public void TakeDamage(EnemyAI enemy)
    {
        TakeDamage(enemy.attackDamage);
    }
    
    public void TakeDamage(int damage)
    {   

        health -= damage;

        if(health > 0)
            return;
 
        // Instantly disable the tower for the NavMesh to update
        gameObject.SetActive(false); 

        // Trigger the NavMesh to rebake paths now that this obstacle is gone
        RuntimeNavMesh runtimeNav = FindAnyObjectByType<RuntimeNavMesh>();
        if (runtimeNav != null)
        {
            runtimeNav.BakeMapAtRuntime();
        }


        placementManager.RemoveTower(gridX, gridZ);
        
    
    }

}