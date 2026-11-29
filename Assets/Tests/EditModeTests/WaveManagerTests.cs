using NUnit.Framework;
using UnityEngine;

/// <summary>
/// EditMode tests for the pure function WaveManager.GetSpawnAngleRange.
/// They check the exact angle boundaries (deterministic) that the PlayMode tests can only check with random samples. 
/// </summary>
public class WaveManagerTests
{
    private const float DELTA = 0.0001f;

    [Test, Category("CWP_3")]
    public void GetSpawnAngleRange_FullCircle_CoversZeroToTwoPi()
    {
        var range = WaveManager.GetSpawnAngleRange(SpawnAngleMode.FullCircle, 123f);

        Assert.AreEqual(0f, range.min, DELTA);
        Assert.AreEqual(2f * Mathf.PI, range.max, DELTA);
    }

    [TestCase(90f, 45f, 135f)]    // typical case
    [TestCase(0f, -45f, 45f)]     // lower edge of the normal range
    [TestCase(360f, -45f, 45f)]   // edge: 360 is normalized to 0
    [TestCase(450f, 45f, 135f)]   // above 360: normalized to 90
    [TestCase(-90f, 225f, 315f)]  // negative: normalized to 270
    [Category("CWP_4")]
    public void GetSpawnAngleRange_OneDirection_IsTargetPlusMinus45Degrees(
        float targetDegrees, float expectedMinDegrees, float expectedMaxDegrees)
    {
        var range = WaveManager.GetSpawnAngleRange(SpawnAngleMode.OneDirection, targetDegrees);

        Assert.AreEqual(expectedMinDegrees * Mathf.Deg2Rad, range.min, DELTA);
        Assert.AreEqual(expectedMaxDegrees * Mathf.Deg2Rad, range.max, DELTA);
    }
}
