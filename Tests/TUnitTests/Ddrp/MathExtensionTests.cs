using Ddrp_Dotnet.Engine.Code;

namespace Ddrp_Dotnet.TUnitTests.Ddrp;

public sealed class MathExtensionTests
{
    [Test]
    [Arguments(0.5d, 0.0d)]
    [Arguments(0.8413447460685429d, 1.0d)]
    [Arguments(0.15865525393145707d, -1.0d)]
    [Arguments(0.0013498980316300933d, -3.0d)]
    [Arguments(0.9986501019683699d, 3.0d)]
    [Arguments(0.0000000000000001d, double.NegativeInfinity)]
    [Arguments(0.9999999999999999d, double.PositiveInfinity)]
    public async Task InverseNormalCDF_ShouldReturnExpectedValue(double p, double expectedValue)
    {
        var result = MathExtension.InverseNormalCDF(p);

        if (double.IsInfinity(expectedValue))
        {
            await Assert.That(double.IsInfinity(result)).IsTrue();
            await Assert.That(Math.Sign(result)).IsEqualTo(Math.Sign(expectedValue));
            return;
        }

        await Assert.That(Math.Abs(result - expectedValue) <= 1e-6).IsTrue();
    }

    [Test]
    [Arguments(1.0d, 0.8427007929497149d)]
    [Arguments(-1.0d, -0.8427007929497149d)]
    [Arguments(0.0d, 0.0d)]
    public async Task Erf_ShouldReturnExpectedValue(double x, double expectedErf)
    {
        var result = MathExtension.Erf(x);
        await Assert.That(Math.Abs(result - expectedErf) <= 1e-6).IsTrue();
    }

    [Test]
    [Arguments(25d, 3.1780538303479458d, 0.1980422004353651d, 0.078883472535428184d)]
    [Arguments(10d, 2.2072749131897207d, 0.22314355131420976d, 0.16319630070295421d)]
    public async Task LogNormalDensity_ShouldReturnExpectedValue(double x, double meanLog, double sdLog, double expectedDensity)
    {
        var result = MathExtension.LogNormalDensity(x, meanLog, sdLog);
        await Assert.That(Math.Abs(result - expectedDensity) <= 1e-6).IsTrue();
    }

    [Test]
    [Arguments(1.0d, 0.8413447460685429d)]
    [Arguments(-1.0d, 0.15865525393145707d)]
    [Arguments(0.0d, 0.5d)]
    public async Task NormalCDF_ShouldReturnExpectedValue(double x, double expectedCdf)
    {
        var result = MathExtension.NormalCDF(x);
        await Assert.That(Math.Abs(result - expectedCdf) <= 1e-6).IsTrue();
    }

    [Test]
    [Arguments(1d, 25d, 200d, 0.00668360867508848d)]
    [Arguments(25d, 25d, 200d, 0.028209382437227298d)]
    [Arguments(30.47047047047047d, 25d, 200d, 0.02617599958543462d)]
    [Arguments(60d, 25d, 200d, 0.0013193748982537595d)]
    public async Task NormalDensity_ShouldReturnExpectedValue(double x, double mean, double distroVar, double expectedDensity)
    {
        var result = MathExtension.NormalDensity(x, mean, distroVar);
        await Assert.That(Math.Abs(result - expectedDensity) <= 1e-6).IsTrue();
    }

    [Test]
    [Arguments(25d, 200d, 3.0800599565690612d, 0.52690771165193584d)]
    [Arguments(10d, 50d, 2.0998525389399636d, 0.63676142165505312d)]
    public async Task NormalToLogNormal_ShouldReturnExpectedValues(double mean, double variance, double expectedMeanLog, double expectedSdLog)
    {
        var sd = Math.Sqrt(variance);
        var (meanLog, sdLog) = MathExtension.NormalToLogNormal(mean, sd);

        await Assert.That(Math.Abs(meanLog - expectedMeanLog) <= 1e-6).IsTrue();
        await Assert.That(Math.Abs(sdLog - expectedSdLog) <= 1e-6).IsTrue();
    }
}
