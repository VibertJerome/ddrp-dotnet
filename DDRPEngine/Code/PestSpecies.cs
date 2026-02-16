// Encoding changed from Windows-1252 to UTF-8 to preserve French accents.
// Ignore Spelling: perc Longhorned Anoplophora glabripennis Motschulsky Agrilus planipennis leafminer Thaumatotibia leucotreta Parametres Accum

namespace Ddrp_Dotnet.Engine.Code;

/// <summary>
/// Enum representing different pest species modeled in the DDRP system.
/// </summary>
public enum PestSpecies
{
    /// <summary>
    /// ALB, Asian Longhorned Beetle, Anoplophora glabripennis (Motschulsky).
    /// Pest of ash, birch, elm, maple, buckeye, mimosa, poplar, willow, and other trees.
    /// </summary>
    AnoplophoraGlabripennis,

    /// <summary>
    /// EAB, Emerald Ash Borer, Agrilus planipennis.
    /// Pest of ash trees.
    /// </summary>
    AgrilusPlanipennis,

    /// <summary>
    /// TABS, Tomato Leafminer, Tuta absoluta.
    /// Pest of tomato, potato, eggplant, and peppers.
    /// </summary>
    TutaAbsoluta,

    /// <summary>
    /// SUNP, Sunn Pest, Eurygaster integriceps.
    /// Pest of wheat, barley, and corn.
    /// </summary>
    EurygasterIntegriceps,

    /// <summary>
    /// STB, Small Tomato Borer, Neoleucinodes elegantalis.
    /// Pest of tomato, eggplant, and peppers.
    /// </summary>
    NeoleucinodesElegantalis,

    /// <summary>
    /// SLYM, Silver Y Moth, Autographa gamma.
    /// Pest of garden pea, sugar beet, cabbage, and vegetables.
    /// </summary>
    AutographaGamma,

    /// <summary>
    /// SLI, Spodoptera Litura, Common or Cotton Cutworm.
    /// Pest of cotton, soybeans, vegetables, and many crops.
    /// </summary>
    SpodopteraLitura,

    /// <summary>
    /// SLF, Spotted Lanternfly, Lycorma delicatula.
    /// Pest of wine grapes, tree fruits, black walnut, willow, and other plants.
    /// </summary>
    LycormaDelicatula,

    /// <summary>
    /// PTLM, Pine Tree Lappet Moth, Dendrolimus pini.
    /// Pest of pine trees.
    /// </summary>
    DendrolimusPini,

    /// <summary>
    /// OWBW, Old World Bollworm, Helicoverpa armigera.
    /// Pest of corn, grains, cotton, citrus, flowers, vegetables, and other crops.
    /// </summary>
    HelicoverpaArmigera,

    /// <summary>
    /// OAB, Oak Ambrosia Beetle, Platypus quercivorus.
    /// Pest of oak trees.
    /// </summary>
    PlatypusQuercivorus,

    /// <summary>
    /// LBAM, Light Brown Apple Moth, Epiphyas postvittana.
    /// Pest of apple, pear, citrus, grapes, caneberries, and over 500 known hosts.
    /// </summary>
    EpiphyasPostvittana,

    /// <summary>
    /// JPSB, Japanese Pine Sawyer Beetle, Monochamus alternatus.
    /// Pest of pine trees.
    /// </summary>
    MonochamusAlternatus,

    /// <summary>
    /// FCM, False Codling Moth, Thaumatotibia leucotreta.
    /// Pest of citrus, corn, cotton, macadamia, avocado, and stone fruits.
    /// </summary>
    ThaumatotibiaLeucotreta,

    /// <summary>
    /// ECW, Egyptian Cottonworm, Spodoptera littoralis.
    /// Pest of cotton, maize, potato, vegetables, soybean, and many crops.
    /// </summary>
    SpodopteraLittoralis,

    /// <summary>
    /// CGN, Honeydew Moth, Cryptoblabes gnidiella.
    /// Pest of citrus, grapes, avocado, and pomegranate.
    /// </summary>
    CryptoblabesGnidiella,

    /// <summary>
    /// ASRB, Asiatic Rice Borer, Chilo suppressalis.
    /// Pest of rice, grasses, sorghum, and corn.
    /// </summary>
    ChiloSuppressalis

    ,

    /// <summary>
    /// BMSB, Brown Marmorated Stink Bug, Halyomorpha halys.
    /// </summary>
    HalyomorphaHalys
}