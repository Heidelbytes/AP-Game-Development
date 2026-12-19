using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public class CoreBeaconHealthTests
{
    private GameObject gameManagerObject;
    private GameManager gameManager;

    private GameObject beaconObject;
    private CoreBeacon coreBeacon;


    [SetUp]
    public void SetUp()
    {
        gameManagerObject = new GameObject("Test_GameManager");
        gameManager = gameManagerObject.AddComponent<GameManager>();
        InvokePrivateMethod(gameManager, "Awake");
        SetPrivateField(gameManager, "phase", gamePhase.BuildingPhase);

        beaconObject = new GameObject("Test_CoreBeacon");
        coreBeacon = beaconObject.AddComponent<CoreBeacon>();
        SetPrivateField(coreBeacon, "totalHealth", new int[] { 1000, 1000, 1000 });
        SetPrivateField(coreBeacon, "level", 0);
        SetPrivateField(coreBeacon, "healthRegenPerRound", new int[] { 100, 150, 200 });

        InvokePrivateMethod(coreBeacon, "Awake");
        InvokePrivateMethod(coreBeacon, "OnEnable");
    }

    [TearDown]
    public void TearDown()
    {
        if (coreBeacon != null)
        {
            InvokePrivateMethod(coreBeacon, "OnDisable");
        }

        if (beaconObject != null)
        {
            Object.DestroyImmediate(beaconObject);
        }

        if (gameManagerObject != null)
        {
            Object.DestroyImmediate(gameManagerObject);
        }

        ResetGameManagerSingleton();
    }

    // =========================================================
    // CBH-1
    // =========================================================

    [Test]
    [Category("CBH1")]
    public void InitialHealthEqualsMaxHealthPoints()
    {
        Assert.AreEqual(1000, coreBeacon.CurrentHealth);
        Assert.GreaterOrEqual(coreBeacon.CurrentHealth, 0);
        Assert.LessOrEqual(coreBeacon.CurrentHealth, 1000);
    }

    [Test]
    [Category("CBH1")]
    public void RegenerationIsCappedAtMaxHealthPoints()
    {
        SetPrivateField(coreBeacon, "currentHealth", 950);
        SetPrivateField(gameManager, "phase", gamePhase.BuildingPhase);

        SetPrivateField(gameManager, "phase", gamePhase.DefensivePhase);
        SetPrivateField(gameManager, "phase", gamePhase.BuildingPhase); 

        Assert.AreEqual(1000, coreBeacon.CurrentHealth);
    }

    [Test]
    [Category("CBH1")]
    public void DamageClampsHealthAtZero()
    {
        SetPrivateField(coreBeacon, "currentHealth", 50);
        EnemyAI enemy = CreateEnemy(120);

        coreBeacon.TakeDamage(enemy);

        Assert.AreEqual(0, coreBeacon.CurrentHealth);
        Object.DestroyImmediate(enemy.gameObject);
    }

    // =========================================================
    // CBH-2
    // =========================================================

    [Test]
    [Category("CBH2")]
    public void HitReducesHealthByEnemyDamage()
    {
        EnemyAI enemy = CreateEnemy(75);

        coreBeacon.TakeDamage(enemy);

        Assert.AreEqual(925, coreBeacon.CurrentHealth);
        Object.DestroyImmediate(enemy.gameObject);
    }

    // =========================================================
    // CBH-3
    // =========================================================

    [Test]
    [Category("CBH3")]
    public void RegeneratesAtEndOfDefensivePhaseWhenDamaged()
    {
        SetPrivateField(coreBeacon, "currentHealth", 600);
        SetPrivateField(coreBeacon, "level", 0);
        SetPrivateField(gameManager, "phase", gamePhase.BuildingPhase);

        SetPrivateField(gameManager, "phase", gamePhase.DefensivePhase);
        SetPrivateField(gameManager, "phase", gamePhase.BuildingPhase);

        Assert.AreEqual(700, coreBeacon.CurrentHealth);
    }

    [Test]
    [Category("CBH3")]
    public void RegeneratesAccordingToUpgradeLevel()
    {
        SetPrivateField(gameManager, "phase", gamePhase.BuildingPhase);

        SetPrivateField(coreBeacon, "currentHealth", 500);
        SetPrivateField(coreBeacon, "level", 0);
        SetPrivateField(gameManager, "phase", gamePhase.DefensivePhase);
        SetPrivateField(gameManager, "phase", gamePhase.BuildingPhase);
        Assert.AreEqual(600, coreBeacon.CurrentHealth);

        SetPrivateField(coreBeacon, "currentHealth", 500);
        SetPrivateField(coreBeacon, "level", 1);
        SetPrivateField(gameManager, "phase", gamePhase.DefensivePhase);
        SetPrivateField(gameManager, "phase", gamePhase.BuildingPhase);
        Assert.AreEqual(650, coreBeacon.CurrentHealth);

        SetPrivateField(coreBeacon, "currentHealth", 500);
        SetPrivateField(coreBeacon, "level", 2);
        SetPrivateField(gameManager, "phase", gamePhase.DefensivePhase);
        SetPrivateField(gameManager, "phase", gamePhase.BuildingPhase);
        Assert.AreEqual(700, coreBeacon.CurrentHealth);
    }

    [Test]
    [Category("CBH3")]
    public void DoesNotRegenerateWhenHealthIsZero()
    {
        SetPrivateField(coreBeacon, "currentHealth", 0);
        SetPrivateField(coreBeacon, "isDestroyed", true);
        SetPrivateField(gameManager, "phase", gamePhase.DefensivePhase);

        SetPrivateField(gameManager, "phase", gamePhase.BuildingPhase);

        Assert.AreEqual(0, coreBeacon.CurrentHealth);
    }

    // =========================================================
    // CBH-4
    // =========================================================

    [Test]
    [Category("CBH4")]
    public void DamageDestroysBeaconAndSetsGameStateLost()
    {
        SetPrivateField(coreBeacon, "currentHealth", 100);
        EnemyAI enemy = CreateEnemy(150);

        coreBeacon.TakeDamage(enemy);

        Assert.AreEqual(0, coreBeacon.CurrentHealth);
        Assert.AreEqual(gameState.Lost, gameManager.getGameState());
        Assert.IsFalse(beaconObject.activeSelf);

        Object.DestroyImmediate(enemy.gameObject);
    }

    [Test]
    [Category("CBH4")]
    public void RemainingHealthAboveZeroKeepsBeaconActiveAndRunning()
    {
        SetPrivateField(coreBeacon, "currentHealth", 101);
        EnemyAI enemy = CreateEnemy(100);

        coreBeacon.TakeDamage(enemy);

        Assert.AreEqual(1, coreBeacon.CurrentHealth);
        Assert.AreEqual(gameState.Running, gameManager.getGameState());
        Assert.IsTrue(beaconObject.activeSelf);

        Object.DestroyImmediate(enemy.gameObject);
    }

    // =========================================================
    // Helper-Methoden
    // =========================================================

    private EnemyAI CreateEnemy(int damage)
    {
        GameObject enemyGo = new GameObject("Test_Enemy");
        EnemyAI enemy = enemyGo.AddComponent<EnemyAI>();
        enemy.SetAttackDamage(damage);
        return enemy;
    }

    private void SetPrivateField(object target, string fieldName, object value)
    {
        FieldInfo field = target.GetType().GetField(
            fieldName,
            BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public
        );
        Assert.IsNotNull(field, $"Feld '{fieldName}' wurde auf {target.GetType().Name} nicht gefunden.");
        field.SetValue(target, value);
    }

    private void InvokePrivateMethod(object target, string methodName)
    {
        MethodInfo method = target.GetType().GetMethod(
            methodName,
            BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public
        );
        Assert.IsNotNull(method, $"Methode '{methodName}' wurde auf {target.GetType().Name} nicht gefunden.");
        method.Invoke(target, null);
    }

    private void ResetGameManagerSingleton()
    {
        FieldInfo instanceField = typeof(GameManager).GetField(
            "Instance",
            BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public
        );
        if (instanceField != null)
        {
            instanceField.SetValue(null, null);
        }
    }
}