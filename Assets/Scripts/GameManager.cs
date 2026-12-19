using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using System;


public enum gameState { Running, Paused, Lost }
public enum gamePhase { DefensivePhase, BuildingPhase }

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    private gameState state = gameState.Running;
    private gamePhase phase = gamePhase.BuildingPhase;
    private int waveCount;
    private bool isWaveSpawnedThisPhase = false;
    private Dictionary<string, int> lastCounts;

    private int[] energyGeneratorCountByLvl = new int[3];
    private int[] energyGeneratorYieldByLvl = { 10, 15, 20 };

    private int energyCrystalsGainedByYeti = 3;
    private int energyCrystalsGainedByZombie = 1;


    [Header("Stats:")]
    [SerializeField] private int energyCrystals;
    [SerializeField] private int score;


    [Header("Additional components:")]
    [SerializeField] private EndingScreenUI endingScreenUI;

    public event Action<gamePhase> OnPhaseChanged;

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
        phase = gamePhase.BuildingPhase;
        OnPhaseChanged?.Invoke(phase);
    }

    private void Update()
    {
        if (state != gameState.Running)
            return;

        if (phase == gamePhase.DefensivePhase && isWaveSpawnedThisPhase)
        {   
            string prefixYeti = "Yeti";
            string prefixZombie = "Zombie";
            CheckReducedEnemies(prefixZombie, prefixYeti);

            bool noEnemiesActive = lastCounts.Count == 0 || lastCounts.Values.All(count => count == 0);

            if (WaveManager.Instance != null && noEnemiesActive)
            {
                EndDefensivePhase();
            }
        }
    }

    public void StartDefensivePhase()
    {   
        if (state != gameState.Running || phase != gamePhase.BuildingPhase)
            return;

        phase = gamePhase.DefensivePhase;
        isWaveSpawnedThisPhase = false;
        OnPhaseChanged?.Invoke(phase);
        HexGridManager.Instance.SetBuildMode(false);

        if (WaveManager.Instance != null)
        {
            int spawned = WaveManager.Instance.SpawnEnemyWave(waveCount);
            if (spawned > 0)
            {
                isWaveSpawnedThisPhase = true;
            }
            else
            {
                EndDefensivePhase();
            }
        }
    }

    public void EndDefensivePhase()
    {
        isWaveSpawnedThisPhase = false;
        waveCount++;
        phase = gamePhase.BuildingPhase;

        int earnedCrystals = getEnergyCrstalsEarnedByBuildings();
        if (earnedCrystals > 0)
        {
            updateEnergyCrystals(earnedCrystals);
        }
        HexGridManager.Instance.SetBuildMode(true);
        OnPhaseChanged?.Invoke(phase);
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

    public gamePhase getGamePhase()
    {
        return phase;
    }

    public void updateEnergyGeneratorCount(int generatorIndex, int delta)
    {
        if (generatorIndex < 0 || generatorIndex >= energyGeneratorCountByLvl.Length)
        {
            return;
        }

        energyGeneratorCountByLvl[generatorIndex] = Mathf.Max(0, energyGeneratorCountByLvl[generatorIndex] + delta);
    }

    public void updateEnergyCrystals(int amount)
    {
        energyCrystals += amount;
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


    private void CheckReducedEnemies(params string[] prefixes)
    {
        Dictionary<string, int> currentCounts = WaveManager.Instance.GetActiveEnemyCountByPrefix(prefixes);

        if (lastCounts == null)
        {
            lastCounts = currentCounts;
            return;
        }

        foreach (var keyValuePair in currentCounts)
        {
            string prefix = keyValuePair.Key;
            int current = keyValuePair.Value;

            if (lastCounts.TryGetValue(prefix, out int last))
            {
                int diff = last - current;
                if (diff > 0)
                {
                    if(prefix == prefixes[0]) {
                        updateEnergyCrystals(energyCrystalsGainedByZombie*diff);
                    }

                    else if(prefix == prefixes[1]) {
                        updateEnergyCrystals(energyCrystalsGainedByYeti*diff);
                    }
                }
            }
        }

        lastCounts = currentCounts;
    }

}