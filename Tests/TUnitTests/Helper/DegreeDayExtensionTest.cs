using Ddrp_Dotnet.Engine.Helper;

namespace Ddrp_Dotnet.Engine.Tests.Helper;

/// <summary>
/// Tests for DegreeDayExtension degree-day calculation methods.
/// </summary>
public sealed class DegreeDayExtensionTest
{
    private const double Delta = 1e-9;

    #region ComputeDegreeDays

    [Test]
    [Arguments(25, 10, 5, 30, DegreeDayMethod.Average)]
    [Arguments(25, 10, 5, 30, DegreeDayMethod.Triangle)]
    [Arguments(25, 10, 5, 30, DegreeDayMethod.SingleSine)]
    public async Task ComputeDegreeDays_WithValidTemperatures_ReturnsCorrectValue(
        double maxTemp,
        double minTemp,
        double lowerThreshold,
        double upperThreshold,
        DegreeDayMethod method)
    {
        // Act
        var result = DegreeDayExtension.ComputeDegreeDays(maxTemp, minTemp, lowerThreshold, upperThreshold, method);
        var expected = method switch
        {
            DegreeDayMethod.Average => DegreeDayExtension.ComputeAverageDegreeDays(maxTemp, minTemp, lowerThreshold, upperThreshold),
            DegreeDayMethod.Triangle => DegreeDayExtension.ComputeTriangleDegreeDays(maxTemp, minTemp, lowerThreshold, upperThreshold),
            DegreeDayMethod.SingleSine => DegreeDayExtension.ComputeSingleSineDegreeDays(maxTemp, minTemp, lowerThreshold, upperThreshold),
            _ => DegreeDayExtension.ComputeTriangleDegreeDays(maxTemp, minTemp, lowerThreshold, upperThreshold)
        };

        // Assert
        await Assert.That(Math.Abs(result - expected) <= Delta).IsTrue();
    }

    [Test]
    public async Task ComputeDegreeDays_WithUnknownMethod_DefaultsToTriangle()
    {
        // Arrange
        var expected = DegreeDayExtension.ComputeTriangleDegreeDays(25, 10, 5, 30);

        // Act
        var result = DegreeDayExtension.ComputeDegreeDays(25, 10, 5, 30, (DegreeDayMethod)999);

        // Assert
        await Assert.That(Math.Abs(result - expected) <= Delta).IsTrue();
    }

    #endregion

    #region ComputeAverageDegreeDays

    [Test]
    [Arguments(25, 10, 5, 30, 12.5)]
    [Arguments(20, 15, 10, 25, 7.5)]
    [Arguments(15, 10, 10, 25, 2.5)]
    public async Task ComputeAverageDegreeDays_WithValidTemperatures_ReturnsCorrectValue(
        double maxTemp,
        double minTemp,
        double lowerThreshold,
        double upperThreshold,
        double expected)
    {
        // Act
        var result = DegreeDayExtension.ComputeAverageDegreeDays(maxTemp, minTemp, lowerThreshold, upperThreshold);

        // Assert
        await Assert.That(Math.Abs(result - expected) <= Delta).IsTrue();
    }

    [Test]
    [Arguments(5, 0, 10, 30)]
    public async Task ComputeAverageDegreeDays_WhenMaxTempBelowLowerThreshold_ReturnsZero(
        double maxTemp,
        double minTemp,
        double lowerThreshold,
        double upperThreshold)
    {
        // Act
        var result = DegreeDayExtension.ComputeAverageDegreeDays(maxTemp, minTemp, lowerThreshold, upperThreshold);

        // Assert
        await Assert.That(result).IsEqualTo(0d);
    }

    [Test]
    [Arguments(35, 25, 5, 20)]
    public async Task ComputeAverageDegreeDays_WhenMinTempAboveUpperThreshold_ReturnsZero(
        double maxTemp,
        double minTemp,
        double lowerThreshold,
        double upperThreshold)
    {
        // Act
        var result = DegreeDayExtension.ComputeAverageDegreeDays(maxTemp, minTemp, lowerThreshold, upperThreshold);

        // Assert
        await Assert.That(result).IsEqualTo(0d);
    }

    [Test]
    public async Task ComputeAverageDegreeDays_WhenAverageCappedByUpperThreshold_ReturnsCappedValue()
    {
        // Act
        var result = DegreeDayExtension.ComputeAverageDegreeDays(50, 5, 10, 20);

        // Assert - average is 35, capped at 20, minus 10 = 10
        await Assert.That(Math.Abs(result - 10d) <= Delta).IsTrue();
    }

    [Test]
    // max == lower: average (7.5) is below lower threshold → 0
    [Arguments(10, 5, 10, 30)]
    // average exactly equals lower: (15+5)/2 = 10, result = max(0, 10-10) = 0
    [Arguments(15, 5, 10, 30)]
    public async Task ComputeAverageDegreeDays_WhenAverageAtOrBelowLowerThreshold_ReturnsZero(
        double maxTemp,
        double minTemp,
        double lowerThreshold,
        double upperThreshold)
    {
        // Act
        var result = DegreeDayExtension.ComputeAverageDegreeDays(maxTemp, minTemp, lowerThreshold, upperThreshold);

        // Assert
        await Assert.That(result).IsEqualTo(0d);
    }

    [Test]
    // min == upper: condition is '>' so NOT returned as 0 — avg=27.5 capped at 25, result = 25-10 = 15
    [Arguments(30, 25, 10, 25, 15.0)]
    public async Task ComputeAverageDegreeDays_WhenMinTemperatureEqualsUpperThreshold_ReturnsPositiveValue(
        double maxTemp,
        double minTemp,
        double lowerThreshold,
        double upperThreshold,
        double expected)
    {
        // Act
        var result = DegreeDayExtension.ComputeAverageDegreeDays(maxTemp, minTemp, lowerThreshold, upperThreshold);

        // Assert
        await Assert.That(Math.Abs(result - expected) <= Delta).IsTrue();
    }

    #endregion

    #region ComputeTriangleDegreeDays

    [Test]
    [Arguments(25, 10, 5, 30, 12.5)]
    [Arguments(20, 10, 5, 30, 10.0)]
    public async Task ComputeTriangleDegreeDays_WithValidTemperatures_ReturnsCorrectValue(
        double maxTemp,
        double minTemp,
        double lowerThreshold,
        double upperThreshold,
        double expected)
    {
        // Act
        var result = DegreeDayExtension.ComputeTriangleDegreeDays(maxTemp, minTemp, lowerThreshold, upperThreshold);

        // Assert
        await Assert.That(Math.Abs(result - expected) <= 0.01).IsTrue();
    }

    [Test]
    [Arguments(5, 0, 10, 30)]
    public async Task ComputeTriangleDegreeDays_WhenMaxTempBelowLowerThreshold_ReturnsZero(
        double maxTemp,
        double minTemp,
        double lowerThreshold,
        double upperThreshold)
    {
        // Act
        var result = DegreeDayExtension.ComputeTriangleDegreeDays(maxTemp, minTemp, lowerThreshold, upperThreshold);

        // Assert
        await Assert.That(result).IsEqualTo(0d);
    }

    [Test]
    // min < lower < max < upper: headroom=10, span=20 → 10²/(2×20) = 2.5
    [Arguments(20, 0, 10, 30, 2.5)]
    // lower < min < upper < max: aboveLower=(35+15)/2-5=20, aboveUpper=10²/(2×20)=2.5 → 17.5
    [Arguments(35, 15, 5, 25, 17.5)]
    public async Task ComputeTriangleDegreeDays_PartialCrossing_ReturnsExpectedValue(
        double maxTemp,
        double minTemp,
        double lowerThreshold,
        double upperThreshold,
        double expected)
    {
        // Act
        var result = DegreeDayExtension.ComputeTriangleDegreeDays(maxTemp, minTemp, lowerThreshold, upperThreshold);

        // Assert
        await Assert.That(Math.Abs(result - expected) <= 0.01).IsTrue();
    }

    [Test]
    // all temps above upper: aboveLower - aboveUpper = (avg-lower) - (avg-upper) = upper-lower = 25
    [Arguments(40, 35, 5, 30, 25.0)]
    public async Task ComputeTriangleDegreeDays_WhenAllTempsAboveUpperThreshold_ReturnsCappedValue(
        double maxTemp,
        double minTemp,
        double lowerThreshold,
        double upperThreshold,
        double expected)
    {
        // Act
        var result = DegreeDayExtension.ComputeTriangleDegreeDays(maxTemp, minTemp, lowerThreshold, upperThreshold);

        // Assert
        await Assert.That(Math.Abs(result - expected) <= Delta).IsTrue();
    }

    #endregion

    #region ComputeSingleSineDegreeDays

    [Test]
    [Arguments(25, 10, 5, 30)]
    [Arguments(20, 10, 5, 30)]
    public async Task ComputeSingleSineDegreeDays_WithValidTemperatures_ReturnsPositiveValue(
        double maxTemp,
        double minTemp,
        double lowerThreshold,
        double upperThreshold)
    {
        // Act
        var result = DegreeDayExtension.ComputeSingleSineDegreeDays(maxTemp, minTemp, lowerThreshold, upperThreshold);

        // Assert
        await Assert.That(result >= 0).IsTrue();
    }

    [Test]
    [Arguments(5, 0, 10, 30)]
    public async Task ComputeSingleSineDegreeDays_WhenMaxTempBelowLowerThreshold_ReturnsZero(
        double maxTemp,
        double minTemp,
        double lowerThreshold,
        double upperThreshold)
    {
        // Act
        var result = DegreeDayExtension.ComputeSingleSineDegreeDays(maxTemp, minTemp, lowerThreshold, upperThreshold);

        // Assert
        await Assert.That(result).IsEqualTo(0d);
    }

    [Test]
    // min < lower < max < upper, avg==lower: ratio=0, angle=π/2, area=0+10×sin(π/2)=10 → 10/π
    public async Task ComputeSingleSineDegreeDays_PartialCrossingFromBelow_MatchesExpected()
    {
        // Arrange - max=20, min=0, lower=10, upper=30: avg=10=lower, amplitude=10
        var expected = 10.0 / Math.PI;

        // Act
        var result = DegreeDayExtension.ComputeSingleSineDegreeDays(20, 0, 10, 30);

        // Assert
        await Assert.That(Math.Abs(result - expected) <= 1e-9).IsTrue();
    }

    [Test]
    // lower < min < upper < max, avg==upper: aboveLower=avg-lower=20, aboveUpper=10/π → 20-10/π
    public async Task ComputeSingleSineDegreeDays_PartialCrossingFromAbove_MatchesExpected()
    {
        // Arrange - max=35, min=15, lower=5, upper=25: avg=25=upper, amplitude=10
        var expected = 20.0 - (10.0 / Math.PI);

        // Act
        var result = DegreeDayExtension.ComputeSingleSineDegreeDays(35, 15, 5, 25);

        // Assert
        await Assert.That(Math.Abs(result - expected) <= 1e-9).IsTrue();
    }

    [Test]
    // all temps above upper: aboveLower - aboveUpper = (avg-lower) - (avg-upper) = upper-lower = 25
    [Arguments(40, 35, 5, 30, 25.0)]
    public async Task ComputeSingleSineDegreeDays_WhenAllTempsAboveUpperThreshold_ReturnsCappedValue(
        double maxTemp,
        double minTemp,
        double lowerThreshold,
        double upperThreshold,
        double expected)
    {
        // Act
        var result = DegreeDayExtension.ComputeSingleSineDegreeDays(maxTemp, minTemp, lowerThreshold, upperThreshold);

        // Assert
        await Assert.That(Math.Abs(result - expected) <= Delta).IsTrue();
    }

    #endregion

    #region Edge Cases

    [Test]
    [Arguments(20, 20, 10, 30, 10)]
    public async Task ComputeAverageDegreeDays_WhenMaxEqualsMin_ReturnsTemperatureDifference(
        double maxTemp,
        double minTemp,
        double lowerThreshold,
        double upperThreshold,
        double expected)
    {
        // Act
        var result = DegreeDayExtension.ComputeAverageDegreeDays(maxTemp, minTemp, lowerThreshold, upperThreshold);

        // Assert
        await Assert.That(Math.Abs(result - expected) <= Delta).IsTrue();
    }

    [Test]
    [Arguments(20, 20, 10, 30, 10)]
    public async Task ComputeTriangleDegreeDays_WhenMaxEqualsMin_ReturnsTemperatureDifference(
        double maxTemp,
        double minTemp,
        double lowerThreshold,
        double upperThreshold,
        double expected)
    {
        // Act
        var result = DegreeDayExtension.ComputeTriangleDegreeDays(maxTemp, minTemp, lowerThreshold, upperThreshold);

        // Assert
        await Assert.That(Math.Abs(result - expected) <= Delta).IsTrue();
    }

    [Test]
    [Arguments(20, 20, 10, 30, 10)]
    public async Task ComputeSingleSineDegreeDays_WhenMaxEqualsMin_ReturnsTemperatureDifference(
        double maxTemp,
        double minTemp,
        double lowerThreshold,
        double upperThreshold,
        double expected)
    {
        // Act
        var result = DegreeDayExtension.ComputeSingleSineDegreeDays(maxTemp, minTemp, lowerThreshold, upperThreshold);

        // Assert
        await Assert.That(Math.Abs(result - expected) <= Delta).IsTrue();
    }

    [Test]
    public async Task ComputeDegreeDays_WithNegativeTemperatures_ReturnsValidResult()
    {
        // Act
        var result = DegreeDayExtension.ComputeDegreeDays(-5, -10, -15, 0, DegreeDayMethod.Average);

        // Assert
        await Assert.That(result >= 0).IsTrue();
    }

    [Test]
    // flat temperature (min==max): all methods must return max-lower = 5.0
    [Arguments(DegreeDayMethod.Average)]
    [Arguments(DegreeDayMethod.Triangle)]
    [Arguments(DegreeDayMethod.SingleSine)]
    public async Task ComputeDegreeDays_WhenFlatTemperature_AllMethodsReturnSameValue(DegreeDayMethod method)
    {
        // Act
        var result = DegreeDayExtension.ComputeDegreeDays(15, 15, 10, 25, method);

        // Assert
        await Assert.That(Math.Abs(result - 5.0) <= Delta).IsTrue();
    }

    [Test]
    // max and min both strictly below lower threshold
    [Arguments(DegreeDayMethod.Triangle)]
    [Arguments(DegreeDayMethod.SingleSine)]
    public async Task ComputeDegreeDays_WithAllTemperaturesBelowLowerThreshold_ReturnsZero(DegreeDayMethod method)
    {
        // Act
        var result = DegreeDayExtension.ComputeDegreeDays(-5, -10, 0, 30, method);

        // Assert
        await Assert.That(result).IsEqualTo(0d);
    }

    #endregion
}