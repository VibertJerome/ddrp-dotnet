using DDRP.WebApi.Catalog;

namespace DDRP.UnitTests.WebApi.Catalog;

/// <summary>
/// The default public model identifier (0) is shared by the engine configurations that PMFL has not published yet:
/// the API must never resolve it to a model.
/// </summary>
public sealed class PublicModelIdTests
{
    /// <summary>Only identifiers assigned by PMFL (strictly positive) expose a model.</summary>
    [Test]
    [Arguments(0, false)]
    [Arguments(-1, false)]
    [Arguments(1, true)]
    [Arguments(40, true)]
    public async Task IsExposed_PublicModelId_RejectsTheDefaultValue(int modelId, bool expected)
    {
        await Assert.That(PublicModelId.IsExposed(modelId)).IsEqualTo(expected);
    }

    /// <summary>The default value stays 0.</summary>
    [Test]
    public async Task Unassigned_DefaultValue_IsZero()
    {
        await Assert.That(PublicModelId.Unassigned).IsEqualTo(0);
    }
}
