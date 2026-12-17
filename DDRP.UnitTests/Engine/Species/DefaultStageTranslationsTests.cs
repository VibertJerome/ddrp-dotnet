using DDRP.Engine.Species;

namespace DDRP.UnitTests.Engine.Species;

/// <summary>Verifies how species-specific stage labels override the default stage translations.</summary>
public sealed class DefaultStageTranslationsTests
{
    /// <summary>Without any label, the shared default dictionary is returned.</summary>
    [Test]
    public async Task WithOverrides_NoLabel_ReturnsDefaults()
    {
        var result = DefaultStageTranslations.WithOverrides([(Stages.Pupae, null, " "), (Stages.Adult, null, null)]);

        await Assert.That(ReferenceEquals(result, DefaultStageTranslations.Translations)).IsTrue();
    }

    /// <summary>A label replaces its culture only; the other culture and stages keep their defaults.</summary>
    [Test]
    public async Task WithOverrides_FrenchLabelOnly_KeepsEnglishDefault()
    {
        var result = DefaultStageTranslations.WithOverrides([(Stages.Pupae, " Pré-oviposition ", null)]);

        await Assert.That(result[Stages.Pupae]["fr"]).IsEqualTo("Pré-oviposition");
        await Assert.That(result[Stages.Pupae]["en"]).IsEqualTo("Pupae");
        await Assert.That(result[Stages.Adult]["fr"]).IsEqualTo("Adulte");
        await Assert.That(result["pupae"]["fr"]).IsEqualTo("Pré-oviposition");
    }

    /// <summary>Overriding one configuration never changes the shared defaults used by the other species.</summary>
    [Test]
    public async Task WithOverrides_Labels_LeaveDefaultsUnchanged()
    {
        _ = DefaultStageTranslations.WithOverrides([(Stages.Adult, "Oviposition", "Oviposition")]);

        await Assert.That(DefaultStageTranslations.Translations[Stages.Adult]["fr"]).IsEqualTo("Adulte");
        await Assert.That(DefaultStageTranslations.Translations[Stages.Adult]["en"]).IsEqualTo("Adult");
    }
}
