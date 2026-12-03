using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

/// <summary>
/// PlayMode tests for the requirement "Generator Levels and Upgrade" (GEN).
/// One test per acceptance criterion; the category is the criterion ID.
///
/// PlayMode is needed because Awake (GEN-1, GEN-7) is only called for MonoBehaviours in PlayMode.
/// Damage, defeat and removal are NOT tested here, they belong to the requirement CS.
/// Expected values are literals on purpose (do not read them from the code under test).
/// </summary>
public class GeneratorPlayModeTests
{
    // Values of the default configuration (Data Dictionary).
    private const int MAX_LEVEL = 2;
    private const int MAX_HEALTH_LEVEL_0 = 100;
    private const int MAX_HEALTH_LEVEL_1 = 150;
    private const int MAX_HEALTH_LEVEL_2 = 200;
    private const int UPGRADE_COST_LEVEL_0 = 20;
    private const int UPGRADE_COST_LEVEL_1 = 30;

    private readonly List<GameObject> created = new List<GameObject>();

    [TearDown]
    public void TearDown()
    {
        foreach (GameObject go in created)
        {
            if (go != null)
                Object.DestroyImmediate(go);
        }
        created.Clear();
    }

    // ------------------------------------------------------------------
    // GEN-1
    // ------------------------------------------------------------------

    [UnityTest, Category("GEN_1")]
    public IEnumerator Init_AfterAwake_LevelZeroAndFullHealth()
    {
        Generator generator = CreateGenerator();
        yield return null;

        Assert.AreEqual(0, generator.Level);
        Assert.AreEqual(MAX_HEALTH_LEVEL_0, generator.CurrentHealth);
    }

    // ------------------------------------------------------------------
    // GEN-2
    // ------------------------------------------------------------------

    [UnityTest, Category("GEN_2")]
    public IEnumerator Upgrade_BelowMaxLevel_IncreasesLevelByExactlyOne()
    {
        Generator generator = CreateGenerator();
        yield return null;

        generator.Upgrade();
        Assert.AreEqual(1, generator.Level);

        generator.Upgrade();
        Assert.AreEqual(2, generator.Level);
    }

    // ------------------------------------------------------------------
    // GEN-3
    // ------------------------------------------------------------------

    [UnityTest, Category("GEN_3")]
    public IEnumerator Upgrade_DamagedGenerator_RestoresFullHealthOfNewLevel()
    {
        Generator generator = CreateGenerator();
        yield return null;

        generator.SetCurrentHealth(40);
        generator.Upgrade();

        Assert.AreEqual(MAX_HEALTH_LEVEL_1, generator.CurrentHealth);

        generator.SetCurrentHealth(1);
        generator.Upgrade();

        Assert.AreEqual(MAX_HEALTH_LEVEL_2, generator.CurrentHealth);
    }

    // ------------------------------------------------------------------
    // GEN-4
    // ------------------------------------------------------------------

    [UnityTest, Category("GEN_4")]
    public IEnumerator Upgrade_AtMaxLevel_ChangesNothingAndThrowsNoException()
    {
        Generator generator = CreateGenerator();
        yield return null;

        generator.Upgrade();
        generator.Upgrade();
        Assert.AreEqual(MAX_LEVEL, generator.Level);
        generator.SetCurrentHealth(50);

        Assert.DoesNotThrow(() => generator.Upgrade());

        Assert.AreEqual(MAX_LEVEL, generator.Level);
        Assert.AreEqual(50, generator.CurrentHealth);
    }

    [UnityTest, Category("GEN_4")]
    public IEnumerator CanUpgrade_TrueExactlyBelowMaxLevel()
    {
        Generator generator = CreateGenerator();
        yield return null;

        Assert.IsTrue(generator.CanUpgrade);   // level 0

        generator.Upgrade();
        Assert.IsTrue(generator.CanUpgrade);   // level 1 = MAX_LEVEL - 1

        generator.Upgrade();
        Assert.IsFalse(generator.CanUpgrade);  // level 2 = MAX_LEVEL
    }

    // ------------------------------------------------------------------
    // GEN-5
    // ------------------------------------------------------------------

    [UnityTest, Category("GEN_5")]
    public IEnumerator UpgradeCost_BelowMaxLevel_ReturnsCostOfCurrentLevel()
    {
        Generator generator = CreateGenerator();
        yield return null;

        Assert.AreEqual(UPGRADE_COST_LEVEL_0, generator.UpgradeCost);

        generator.Upgrade();
        Assert.AreEqual(UPGRADE_COST_LEVEL_1, generator.UpgradeCost);
    }

    // ------------------------------------------------------------------
    // GEN-6
    // ------------------------------------------------------------------

    [UnityTest, Category("GEN_6")]
    public IEnumerator UpgradeCost_AtMaxLevel_ThrowsInvalidOperationExceptionAndChangesNoState()
    {
        Generator generator = CreateGenerator();
        yield return null;

        generator.Upgrade();
        generator.Upgrade();
        int healthBefore = generator.CurrentHealth;

        Assert.Throws<InvalidOperationException>(() => { int cost = generator.UpgradeCost; });

        Assert.AreEqual(MAX_LEVEL, generator.Level);
        Assert.AreEqual(healthBefore, generator.CurrentHealth);
    }

    // ------------------------------------------------------------------
    // GEN-7
    // ------------------------------------------------------------------

    [UnityTest, Category("GEN_7")]
    public IEnumerator Config_TotalHealthTooShort_TriggersAssertionAtLoadTime()
    {
        LogAssert.Expect(LogType.Assert, new Regex("Invalid generator configuration.*"));

        // MAX_LEVEL = 2 needs 3 health entries, only 2 given.
        CreateGeneratorWithConfiguration(MAX_LEVEL, new[] { 100, 150 }, new[] { 20, 30 });
        yield return null;
    }

    [UnityTest, Category("GEN_7")]
    public IEnumerator Config_UpgradeCostTooLong_TriggersAssertionAtLoadTime()
    {
        LogAssert.Expect(LogType.Assert, new Regex("Invalid generator configuration.*"));

        // MAX_LEVEL = 2 needs 2 cost entries, 3 given.
        CreateGeneratorWithConfiguration(MAX_LEVEL, new[] { 100, 150, 200 }, new[] { 20, 30, 40 });
        yield return null;
    }

    [UnityTest, Category("GEN_7")]
    public IEnumerator Config_ValidArrays_TriggersNoAssertion()
    {
        // An unexpected Assert log fails the test automatically.
        CreateGeneratorWithConfiguration(MAX_LEVEL, new[] { 100, 150, 200 }, new[] { 20, 30 });
        yield return null;
    }

    // ------------------------------------------------------------------
    // Helpers
    // ------------------------------------------------------------------

    /// <summary>Generator with the default configuration of the script.</summary>
    private Generator CreateGenerator()
    {
        var go = new GameObject("Generator");
        created.Add(go);
        return go.AddComponent<Generator>();
    }

    /// <summary>
    /// Generator with a custom configuration. The GameObject is inactive while the configuration is set,
    /// so that Awake already sees it.
    /// </summary>
    private Generator CreateGeneratorWithConfiguration(int maxLevel, int[] totalHealth, int[] upgradeCost)
    {
        var go = new GameObject("Generator");
        go.SetActive(false);
        created.Add(go);

        Generator generator = go.AddComponent<Generator>();
        generator.SetConfiguration(maxLevel, totalHealth, upgradeCost);

        go.SetActive(true);
        return generator;
    }
}
