// Encoding changed from Windows-1252 to UTF-8 to preserve French accents.
// Ignore Spelling: perc Longhorned Anoplophora glabripennis Motschulsky Agrilus planipennis leafminer Thaumatotibia leucotreta Parametres Accum
using Ddrp_Dotnet.Engine.Output.Code;
using System;
using System.Collections.Generic;

namespace Ddrp_Dotnet.Engine.Code;

// Location-specific state variables
/// <summary>
/// Classe représentant l'état spécifique à une localisation pour le modèle DDRP.
/// </summary>
public class LocationState
{
    #region Public Constructors

    /// <summary>
    /// Constructeur de la classe LocationState
    /// </summary>
    public LocationState()
    {
        // Initialize state variables
        DdAccum = 0;
        DdTotal = 0;
        LifeStage = 1; // Initial life-stage is OW (overwintering) stage = 1
        NumGen = 0;

        ColdUnitsCum = 0;
        HeatUnitsCum = 0;
        ColdExcl = 0;
        HeatExcl = 0;
        AllExcl = 0;

        DailyResults = [];
        ReachedEvents = [];
    }

    #endregion Public Constructors

    #region Public Properties

    /// <summary>
    /// Overall exclusion flag for the location
    /// </summary>
    public int AllExcl { get; set; }

    /// <summary>
    /// Cold exclusion flag for the location
    /// </summary>
    public int ColdExcl { get; set; }

    /// <summary>
    /// Cold mask value for the location
    /// </summary>
    public double ColdMask { get; set; }

    /// <summary>
    /// Cold stress value for the location
    /// </summary>
    public double ColdStress { get; set; }

    /// <summary>
    /// Cumulative cold units for the location
    /// </summary>
    public double ColdUnitsCum { get; set; }

    /// <summary>
    /// Daily results for the location
    /// </summary>
    public List<DailyResult> DailyResults { get; set; }

    /// <summary>
    /// Degree days accumulated for the current life stage
    /// </summary>
    public double DdAccum { get; set; }

    /// <summary>
    /// Total degree days accumulated
    /// </summary>
    public double DdTotal { get; set; }

    /// <summary>
    /// Heat exclusion flag for the location
    /// </summary>
    public int HeatExcl { get; set; }

    /// <summary>
    /// Heat mask value for the location
    /// </summary>
    public double HeatMask { get; set; }

    /// <summary>
    /// Heat stress value for the location
    /// </summary>
    public double HeatStress { get; set; }

    /// <summary>
    /// Cumulative heat units for the location
    /// </summary>
    public double HeatUnitsCum { get; set; }

    /// <summary>
    /// Current life stage of the pest
    /// </summary>
    public int LifeStage { get; set; }

    /// <summary>
    /// Number of generations completed
    /// </summary>
    public int NumGen { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the biofix threshold has been reached.
    /// </summary>
    public bool BiofixReached { get; set; }

    /// <summary>
    /// Gets or sets the biofix date for the location.
    /// </summary>
    public DateOnly? BiofixDate { get; set; }

    /// <summary>
    /// Dictionary tracking pest events that have been reached with their corresponding dates.
    /// </summary>
    public Dictionary<PestEventParameter, DateOnly> ReachedEvents { get; set; }

    #endregion Public Properties
}