////// Encoding changed from Windows-1252 to UTF-8 to preserve French accents.
////// Ignore Spelling: perc Longhorned Anoplophora glabripennis Motschulsky Agrilus planipennis leafminer Thaumatotibia leucotreta Parametres Accum

////using System;
////using System.Data;
////using System.Linq;

////namespace Ddrp_Dotnet.Engine.Code;

////[Obsolete("Use PestParameters class directly or load parameters from database instead.")]
////public class PestParameterService
////{
////    #region Public Methods

////    /// <summary>
////    /// Loads species parameters from a .params file.
////    /// </summary>
////    /// <param name="filePath">The path to the .params file.</param>
////    /// <returns>A SpeciesParameters object populated with the parameters from the file.</returns>
////    [Obsolete("Use LoadParameters(IEnumerable<PestParameters>) instead.")]
////    public static PestParameters LoadParameters(PestSpecies pest)
////    {
////        //TODO: Use dependency injection to load parameters from database
////        return pest switch
////        {
////            PestSpecies.HalyomorphaHalys => new PestParameters
////            {
////                FullName = "Brown Marmorated Stink Bug",
////                PestOf = [.. "fruit trees, vegetables, ornamentals".Split(',').Select(_ => _.Trim())],
////                StageOrder = [Stages.OverwinteringAdult, Stages.Egg, Stages.Larvae, Stages.Pupae, Stages.Adult],
////                OverwinteringStage = Stages.OverwinteringAdult,
////                // Thresholds and DDs from DDRPConfiguration (EngineConfigurationId=62)
////                EggLDT = 12.97,
////                EggUDT = 34.1,
////                LarvaeLDT = 12.97,
////                LarvaeUDT = 34.1,
////                PupaeLDT = 12.97,
////                PupaeUDT = 34.1,
////                AdultLDT = 12.97,
////                AdultUDT = 34.1,
////                EggDD = 66,
////                LarvaeDD = 489,
////                PupDD = 212,
////                AdultDD = 1224,
////                PreOvipositionDD = 173,
////                PeakOvipositionAdultDD = 249,
////                // Overwintering stage DDs
////                OWAdultDD = 0,
////                OWEggDD = 0,
////                OWLarvaeDD = 0,
////                OWPupaeDD = 0,
////                CalcType = DegreeDayMethod.SingleSine,
////                PEMNumGens = 3,
////                // Photoperiod biofix: start when daylength >= 13.5 h
////                PhotoperiodBiofixHours = 13.5,
////                // Cohort distribution defaults (placeholder until calibrated)
////                DistroMean = 25,
////                DistroVar = 200,
////                XDist1 = 1,
////                XDist2 = 60,
////                DistroShape = "normal",
////                // Climate suitability disabled by default (configure separately when data available)
////                ExclusionsStressUnits = false,
////                ColdStressThreshold = 0,
////                ColdStressUnitsMax1 = 0,
////                ColdStressUnitsMax2 = 0,
////                HeatStressThreshold = 0,
////                HeatStressUnitsMax1 = 0,
////                HeatStressUnitsMax2 = 0
////            },
////            PestSpecies.TutaAbsoluta => new PestParameters
////            {
////                FullName = "Tomato leafminer",
////                PestOf = [.. "tomato, potato, eggplant, peppers".Split(',').Select(_ => _.Trim())],
////                StageOrder = [Stages.OverwinteringAdult, Stages.Egg, Stages.Larvae, Stages.Pupae, Stages.Adult],
////                OverwinteringStage = Stages.OverwinteringAdult,
////                EggLDT = 7.78,
////                EggUDT = 35,
////                LarvaeLDT = 7.78,
////                LarvaeUDT = 35,
////                PupaeLDT = 7.78,
////                PupaeUDT = 35,
////                AdultLDT = 7.78,
////                AdultUDT = 35,
////                EggDD = 75,
////                LarvaeDD = 214,
////                PupDD = 138,
////                AdultDD = 83,
////                OWAdultDD = 25,
////                CalcType = DegreeDayMethod.Triangle,
////                PEMNumGens = 4,
////                EggEventDD = 75,
////                EggEventLabel = "egg hatch",
////                LarvaeEventDD = 107,
////                LarvaeEventLabel = "larval development",
////                PupaeEventDD = 138,
////                PupaeEventLabel = "adult emergence",
////                AdultEventDD = 25,
////                AdultEventLabel = "egg laying",
////                OWEventP = 1,
////                OWEventLabel = "adult emergence",
////                ColdStressThreshold = 2,
////                ColdStressUnitsMax1 = 300,
////                ColdStressUnitsMax2 = 515,
////                HeatStressThreshold = 37,
////                HeatStressUnitsMax1 = 600,
////                HeatStressUnitsMax2 = 950,
////                DistroMean = 25,
////                DistroVar = 200,
////                XDist1 = 1,
////                XDist2 = 60,
////                DistroShape = "normal"
////            },
////            _ => throw new NotImplementedException("Add here parameter to other model from database"),
////        };
////    }

////    #endregion Public Methods
////}