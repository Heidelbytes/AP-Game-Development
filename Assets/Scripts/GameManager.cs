using UnityEngine;
using System;

public enum gameState { Running, Paused, Lost }
public enum gamePhase { DefensivePhase, BuildingPhase }

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    private gameState state = gameState.Running;
    private gamePhase phase = gamePhase.BuildingPhase;
    private int waveCount;
    private int[] energyGeneratorCountByLvl = new int[3];
    private int[] energyGeneratorYieldByLvl = new int[3];

    [Header("Stats:")]
    [SerializeField] private int energyCrystals;
    [SerializeField] private int score;


    [Header("Additional components:")]
    [SerializeField] private EndingScreenUI endingScreenUI;

    public event Action OnDefensivePhaseEnded;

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
    }

    private void Start()
    {
        if (WaveManager.Instance != null)
        {
            WaveManager.Instance.SpawnEnemyWave(1);
        }
    }

    public void triggerLossState()
    {
        if (state == gameState.Lost) return;

        state = gameState.Lost;

        if (endingScreenUI == null) endingScreenUI = FindFirstObjectByType<EndingScreenUI>(FindObjectsInactive.Include);

        if (endingScreenUI != null)
        {
            endingScreenUI.ShowEndingScreen();
        }
    }

    public int GetEnergyCrystals()
    {
        return energyCrystals;
    }

    public int GetScore()
    {
        return score;
    }

    public gameState getGameState()
    {
        return state;
    }

    public void updateEnergyGeneratorCount(int generatorIndex, int delta)
    {
        if (generatorIndex < 0 || generatorIndex >= energyGeneratorCountByLvl.Length)
        {
            return;
        }

        energyGeneratorCountByLvl[generatorIndex] = Mathf.Max(0, energyGeneratorCountByLvl[generatorIndex] + delta);
    }

    public void updateEnergyCrystals()
    {
        energyCrystals += getEnergyCrstalsEarnedByBuildings();
        energyCrystals += getEnergyCrstalsEarnedByEnemies();
    }

    public int getEnergyCrstalsEarnedByBuildings() 
    {
        int total = 0;
        for (int i = 0; i < energyGeneratorCountByLvl.Length; i++)
        {
            total += energyGeneratorCountByLvl[i] * energyGeneratorYieldByLvl[i];
        }
        return total;
    }

    public int getEnergyCrstalsEarnedByEnemies() 
    {
        // to do
        return 0;
    }

    public void switchPhases()
    {
        if(phase == gamePhase.DefensivePhase)
        {
            phase = gamePhase.BuildingPhase;
            updateEnergyCrystals();
            OnDefensivePhaseEnded?.Invoke();
        }
        else if(phase == gamePhase.BuildingPhase)
        {
            phase = gamePhase.DefensivePhase;
        }
    }

}