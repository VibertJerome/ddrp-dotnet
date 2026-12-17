using System;
using System.Collections.Generic;
using DDRP.Engine.Output;
using DDRP.Engine.Simulation;
using DDRP.Engine.Species;

namespace DDRP.Engine.Simulation;

// Location-specific state variables
/// <summary>
/// Represents the location-specific state of the DDRP model.
/// </summary>
public class LocationSimulationState
{
    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="LocationSimulationState"/> class with default values for all state variables.
    /// </summary>
    public LocationSimulationState()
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
    /// Pest events reached, per generation, with their dates.
    /// </summary>
    public Dictionary<PestEventOccurrence, DateOnly> ReachedEvents { get; set; }

    #endregion Public Properties
}