using DDRP.Engine.Cohorts;
using DDRP.Engine.Species;

namespace DDRP.UnitTests.Engine.Cohorts;

public sealed class DDRPExtensionTests
{
    [Test]
    [Arguments(4)]
    [Arguments(29)]
    public async Task BoundedLogNormal_PreservesHistoricalCohorts(int configurationId)
    {
        var means = configurationId == 4
            ? new[] { 87.2458172458172, 124.320034320034, 161.394251394251, 198.468468468468,
                235.542685542686, 272.616902616903, 309.69111969112 }
            : [76.971256971257, 83.005863005863, 89.040469040469, 95.0750750750751,
                101.109681109681, 107.144287144287, 113.178893178893];
        var weights = configurationId == 4
            ? new[] { 0.167122985005997, 0.20586959424602, 0.185812280460109, 0.145887846023863,
                0.10933115508593, 0.0787912705738655, 0.0560214594567955 }
            : [0.0822788677176769, 0.146960028742483, 0.190129224895456, 0.194440883949807,
                0.158872787428457, 0.11096680147152, 0.0663245504366052];
        var result = DDRPExtension.ComputeCohortDegreeDayParameters(
            configurationId == 4 ? 60 : 70, configurationId == 4 ? 350 : 120,
            configurationId == 4 ? 200 : 95, configurationId == 4 ? 15000 : 169,
            "lognormal", 1.5, 7, 0.95,
            new PestParameters { StageOrder = [Stages.OverwinteringAdult, Stages.Egg], EggDD = 66 });
        for (var i = 0; i < 7; i++)
        {
            await Assert.That(Math.Abs(result.Means[i] - means[i]) < 1e-10).IsTrue();
            await Assert.That(Math.Abs(result.Weights[i] - weights[i]) < 1e-12).IsTrue();
        }
    }

    [Test]
    [Arguments(1d, 60d, 25d, 200d, "normal", 1.5d, 7, 0.95d)]
    public async Task ComputeCohortDegreeDayParameters_ShouldReturnExpectedValues(
        double xDist1,
        double xDist2,
        double distroMean,
        double distroVar,
        string distroShape,
        double distroXi,
        int numberOfCohorts,
        double perc)
    {
        var speciesParams = new PestParameters
        {
            OWAdultDD = 25,
            EggDD = 75,
            LarvaeDD = 214,
            PupDD = 138,
            AdultDD = 83,
            StageOrder =
            [
                Stages.OverwinteringAdult,
                Stages.Egg,
                Stages.Larvae,
                Stages.Pupae,
                Stages.Adult
            ]
        };

        var expectedMeans = new[] { 7.3530d, 14.153296d, 20.9535d, 27.7537d, 34.55398d, 41.3542d, 48.1544d };
        var expectedWeights = new[] { 0.0939d, 0.1505d, 0.1924d, 0.19618d, 0.15952d, 0.10345d, 0.0538d };
        var expectedStageDD = new[] { 25d, 75d, 214d, 138d, 83d };

        double[,] expectedDDMatrix =
        {
            { 7.353067, 75, 214, 138, 83 },
            { 14.1533, 75, 214, 138, 83 },
            { 20.95352, 75, 214, 138, 83 },
            { 27.7538, 75, 214, 138, 83 },
            { 34.553982, 75, 214, 138, 83 },
            { 41.35421, 75, 214, 138, 83 },
            { 48.15444, 75, 214, 138, 83 }
        };

        var (means, weights, ddMatrix, stageDD) = DDRPExtension.ComputeCohortDegreeDayParameters(
            xDist1, xDist2, distroMean, distroVar, distroShape, distroXi, numberOfCohorts, perc, speciesParams);

        await Assert.That(means.Count).IsEqualTo(expectedMeans.Length);
        await Assert.That(weights.Count).IsEqualTo(expectedWeights.Length);
        await Assert.That(stageDD.Count).IsEqualTo(expectedStageDD.Length);

        for (var i = 0; i < expectedMeans.Length; i++)
        {
            await Assert.That(Math.Abs(means[i] - expectedMeans[i]) <= 1e-4).IsTrue();
            await Assert.That(Math.Abs(weights[i] - expectedWeights[i]) <= 1e-4).IsTrue();
        }

        for (var i = 0; i < expectedStageDD.Length; i++)
        {
            await Assert.That(stageDD[i]).IsEqualTo(expectedStageDD[i]);
        }

        for (var i = 0; i < expectedDDMatrix.GetLength(0); i++)
        {
            for (var j = 0; j < expectedDDMatrix.GetLength(1); j++)
            {
                await Assert.That(Math.Abs(ddMatrix[i, j] - expectedDDMatrix[i, j]) <= 1e-4).IsTrue();
            }
        }
    }
}
