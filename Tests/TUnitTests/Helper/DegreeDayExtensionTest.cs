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

    #endregion
}