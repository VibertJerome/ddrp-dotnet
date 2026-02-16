using Ddrp_Dotnet.Engine.Code;

namespace Ddrp_Dotnet.TUnitTests.Ddrp;

public sealed class CohortDistributionTests
{
    [Test]
    public async Task CalculateCohortDistribution_WithAllZeroYValues_ShouldThrowArgumentException()
    {
        var dist = new List<(double x, double y)> { (1.0, 0.0), (2.0, 0.0), (3.0, 0.0) };

        await Assert.That(ThrowsArgumentException(() => CohortDistribution.CalculateCohortDistribution(dist, 3, 0.8))).IsTrue();
    }

    [Test]
    public async Task CalculateCohortDistribution_WithEmptyDistribution_ShouldThrowArgumentException()
    {
        var dist = new List<(double x, double y)>();

        await Assert.That(ThrowsArgumentException(() => CohortDistribution.CalculateCohortDistribution(dist, 3, 0.8))).IsTrue();
    }

    [Test]
    public async Task CalculateCohortDistribution_WithInvalidPercentage_ShouldThrowArgumentException()
    {
        var dist = new List<(double x, double y)> { (1.0, 0.5), (2.0, 0.5) };

        await Assert.That(ThrowsArgumentException(() => CohortDistribution.CalculateCohortDistribution(dist, 2, 1.5))).IsTrue();
    }

    [Test]
    public async Task CalculateCohortDistribution_WithMultiplePoints_ShouldReturnCorrectMeansAndWeights()
    {
        var (xValues, yValues) = GetTestDistribution(25);
        var dist = xValues.Zip(yValues, (x, y) => (x, y)).ToList();

        var expectedMeans = new[] { 7.353067d, 14.153296d, 20.953525d, 27.753754d, 34.553983d, 41.354211d, 48.154440d };
        var expectedWeights = new[] { 0.09387715d, 0.15049561d, 0.19240580d, 0.19617949d, 0.15952585d, 0.10345260d, 0.05380039d };

        var res = CohortDistribution.CalculateCohortDistribution(dist, 7, 0.95);
        var means = res.Select(m => m.Mean).ToList();
        var weights = res.Select(m => m.Weight).ToList();

        await Assert.That(means.Count).IsEqualTo(expectedMeans.Length);
        await Assert.That(weights.Count).IsEqualTo(expectedWeights.Length);

        for (var i = 0; i < expectedMeans.Length; i++)
        {
            await Assert.That(Math.Abs(means[i] - expectedMeans[i]) <= 1e-6).IsTrue();
            await Assert.That(Math.Abs(weights[i] - expectedWeights[i]) <= 1e-6).IsTrue();
        }
    }

    [Test]
    public async Task CalculateCohortDistribution_WithNegativeXValues_ShouldThrowArgumentException()
    {
        var dist = new List<(double x, double y)> { (1.0, -0.1), (2.0, 0.5) };
        await Assert.That(ThrowsArgumentException(() => CohortDistribution.CalculateCohortDistribution(dist, 3, 0.8))).IsTrue();
    }

    [Test]
    public async Task CalculateCohortDistribution_WithNegativeYValues_ShouldThrowArgumentException()
    {
        var dist = new List<(double x, double y)> { (1.0, 0.1), (2.0, -0.5) };
        await Assert.That(ThrowsArgumentException(() => CohortDistribution.CalculateCohortDistribution(dist, 3, 0.8))).IsTrue();
    }

    [Test]
    public async Task CalculateCohortDistribution_WithNonUniformYValues_ShouldReturnCorrectResults()
    {
        var dist = new List<(double x, double y)>
        {
            (1.0, 0.1),
            (2.0, 0.3),
            (3.0, 0.6)
        };

        var res = CohortDistribution.CalculateCohortDistribution(dist, 3, 0.95);
        var weightSum = res.Sum(r => r.Weight);

        await Assert.That(Math.Abs(weightSum - 0.95) <= 1e-6).IsTrue();
    }

    [Test]
    public async Task CalculateCohortDistribution_WithNullDistribution_ShouldThrowArgumentException()
    {
        List<(double x, double y)>? dist = null;
        await Assert.That(ThrowsArgumentException(() => CohortDistribution.CalculateCohortDistribution(dist!, 3, 0.8))).IsTrue();
    }

    [Test]
    public async Task CalculateCohortDistribution_WithNumberOfCohortsEqualToOne_ShouldReturnSingleCohort()
    {
        var (xValues, yValues) = GetTestDistribution(25);
        var dist = xValues.Zip(yValues, (x, y) => (x, y)).ToList();

        var res = CohortDistribution.CalculateCohortDistribution(dist, 1, 0.95);

        await Assert.That(res.Count).IsEqualTo(1);
    }

    [Test]
    public async Task CalculateCohortDistribution_WithNumberOfCohortsLessThanOne_ShouldThrowArgumentException()
    {
        var dist = new List<(double x, double y)> { (1.0, 0.5), (2.0, 0.5) };
        await Assert.That(ThrowsArgumentException(() => CohortDistribution.CalculateCohortDistribution(dist, 0, 1.0))).IsTrue();
    }

    [Test]
    public async Task CalculateCohortDistribution_WithOneCohort_ShouldReturnCorrectMeansAndWeights()
    {
        var distroMean = 25;
        var (xValues, yValues) = GetTestDistribution(distroMean);
        var dist = xValues.Zip(yValues, (x, y) => (x, y)).ToList();

        var res = CohortDistribution.CalculateCohortDistribution(dist, 1, 0.95);

        await Assert.That(res.Count).IsEqualTo(1);
        await Assert.That(Math.Abs(res[0].Mean - distroMean) <= 3).IsTrue();
        await Assert.That(Math.Abs(res[0].Weight - 0.95) <= 1e-3).IsTrue();
    }

    [Test]
    public async Task CalculateCohortDistribution_WithPercCloseToZero_ShouldReturnEmptyResults()
    {
        var (xValues, yValues) = GetTestDistribution(25);
        var dist = xValues.Zip(yValues, (x, y) => (x, y)).ToList();

        await Assert.That(ThrowsArgumentException(() => CohortDistribution.CalculateCohortDistribution(dist, 3, 0.0001))).IsTrue();
    }

    [Test]
    public async Task CalculateCohortDistribution_WithPercEqualToOne_ShouldReturnCorrectResults()
    {
        var (xValues, yValues) = GetTestDistribution(25);
        var dist = xValues.Zip(yValues, (x, y) => (x, y)).ToList();

        var res = CohortDistribution.CalculateCohortDistribution(dist, 3, 1.0);
        var weightSum = res.Sum(r => r.Weight);

        await Assert.That(Math.Abs(weightSum - 1.0) <= 1e-3).IsTrue();
    }

    [Test]
    public async Task CalculateCohortDistribution_WithPercLessThanOne_ShouldFilterDistribution()
    {
        var (xValues, yValues) = GetTestDistribution(3);
        var dist = xValues.Zip(yValues, (x, y) => (x, y)).ToList();

        var expectedMeans = new[] { 8.7810310310310307d, 16.429179179179179d };
        var expectedWeights = new[] { 0.35062315479440059d, 0.24619594863156125d };

        var res = CohortDistribution.CalculateCohortDistribution(dist, 2, 0.6);
        var means = res.Select(m => m.Mean).ToList();
        var weights = res.Select(m => m.Weight).ToList();

        for (var i = 0; i < expectedMeans.Length; i++)
        {
            await Assert.That(Math.Abs(means[i] - expectedMeans[i]) <= 1e-6).IsTrue();
            await Assert.That(Math.Abs(weights[i] - expectedWeights[i]) <= 1e-6).IsTrue();
        }
    }

    [Test]
    public async Task CalculateCohortDistribution_WithSinglePoint_ShouldThrowArgumentException()
    {
        var dist = new List<(double x, double y)> { (5.0, 0.5) };
        await Assert.That(ThrowsArgumentException(() => CohortDistribution.CalculateCohortDistribution(dist, 1, 1.0))).IsTrue();
    }

    [Test]
    public async Task CalculateCohortDistribution_WithYValuesGreaterThanOne_ShouldThrowArgumentException()
    {
        var dist = new List<(double x, double y)> { (1.0, 1.5), (2.0, 0.5) };
        await Assert.That(ThrowsArgumentException(() => CohortDistribution.CalculateCohortDistribution(dist, 2, 1.0))).IsTrue();
    }

    [Test]
    public async Task CalculateCohortDistribution_WithYValuesOutOfRange_ShouldThrowArgumentException()
    {
        var dist = new List<(double x, double y)> { (1.0, -0.1), (2.0, 1.2) };
        await Assert.That(ThrowsArgumentException(() => CohortDistribution.CalculateCohortDistribution(dist, 2, 1.0))).IsTrue();
    }

    [Test]
    public async Task CalculateCohortDistribution_WithZeroPercentage_ShouldThrowArgumentException()
    {
        var dist = new List<(double x, double y)> { (1.0, 0.5), (2.0, 0.5) };
        await Assert.That(ThrowsArgumentException(() => CohortDistribution.CalculateCohortDistribution(dist, 2, 0.0))).IsTrue();
    }

    [Test]
    public async Task CalculateCohortDistribution_WithZeroSumYValues_ShouldThrowArgumentException()
    {
        var dist = new List<(double x, double y)> { (1.0, 0.0), (2.0, 0.0) };
        await Assert.That(ThrowsArgumentException(() => CohortDistribution.CalculateCohortDistribution(dist, 3, 0.8))).IsTrue();
    }

    private static bool ThrowsArgumentException(Action action)
    {
        try
        {
            action();
            return false;
        }
        catch (ArgumentException)
        {
            return true;
        }
    }

    private static (double[] xValues, double[] yValues) GetTestDistribution(int distroMean)
    {
        const double xDist1 = 1.0;
        const double xDist2 = 60.0;
        const double distroVar = 200.0;

        var xValues = Enumerable.Range(0, 1000)
            .Select(i => xDist1 + (i * (xDist2 - xDist1) / 999D))
            .ToArray();

        var yValues = xValues
            .Select(x => MathExtension.NormalDensity(x, distroMean, distroVar))
            .ToArray();

        return (xValues, yValues);
    }
}
