namespace DDRP.WebApi.Catalog;

/// <summary>
/// Rules of the public PMFL model identifier stored in <c>EngineConfiguration.ModelId</c> and received in
/// <c>DdrpSimulationInput.EngineConfigurationId</c>.
/// </summary>
public static class PublicModelId
{
    /// <summary>
    /// Default value of an engine configuration that has no public identifier yet. Several configurations share it,
    /// so it never designates a model.
    /// </summary>
    public const int Unassigned = 0;

    /// <summary>
    /// Tells whether an identifier can expose a model through the API: only identifiers assigned by PMFL (strictly
    /// positive) do; <see cref="Unassigned"/> and negative values never resolve to a configuration.
    /// </summary>
    /// <param name="modelId">Public model identifier received from the caller.</param>
    /// <returns><see langword="true"/> when the identifier may be looked up.</returns>
    public static bool IsExposed(int modelId) => modelId > Unassigned;
}
