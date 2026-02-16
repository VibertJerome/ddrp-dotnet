// Ignore Spelling: Voronoi lifestage Geohasher geohash

using NetTopologySuite;
using NetTopologySuite.Features;
using NetTopologySuite.Geometries;
using NetTopologySuite.IO;
using NetTopologySuite.Operation.Union;
using NetTopologySuite.Triangulate;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Ddrp_Dotnet.Engine;

namespace Ddrp_Dotnet.Engine.Code;

/// <summary>
/// Service for generating GeoJSON files and Voronoi maps from DDRP model results.
/// </summary>
public class MapService
{

    #region Private Fields

    // Create a static Geohasher instance to reuse
    private readonly GeoHashService geoHashService = new();

    private readonly JsonSerializerOptions options = new() { WriteIndented = true };

    #endregion Private Fields

    #region Public Enums

    ///<summary>
    /// Enum used for GeoJSON generation of country boundaries.
    /// </summary>
    public enum JsonCountry
    {
        /// <summary>
        /// Belgium 
        /// </summary>
        be,
        /// <summary>
        /// Switzerland 
        /// </summary>
        ch,
        /// <summary>
        /// Germany 
        /// </summary>
        de,
        /// <summary>
        /// France 
        /// </summary>
        fr,
        /// <summary>
        /// Other countries
        /// </summary>
        other,
    }

    #endregion Public Enums

    #region Public Methods

    /// <summary>
    /// Loads country boundary geometry from a GeoJSON file.
    /// </summary>
    /// <param name="countryJsonPath"></param>
    /// <returns></returns>
    /// <exception cref="InvalidOperationException"></exception>
    public static Geometry LoadCountryBoundaryGeometry(string countryJsonPath)
    {
        // Load country boundary in geoJson from the file
        var countryGeoJson = File.ReadAllText(countryJsonPath);

        // Create a GeoJsonSerializer instance
        var serializer = GeoJsonSerializer.Create();

        // Deserialize the GeoJSON into a Feature object
        Feature? countryFeature;
        using (var stringReader = new StringReader(countryGeoJson))
        using (var jsonReader = new JsonTextReader(stringReader))
        {
            var featuresCollection = serializer.Deserialize<FeatureCollection>(jsonReader);

            // Safely extract the first feature, handling potential null values
            if (featuresCollection == null || featuresCollection.Count == 0)
            {
                throw new InvalidOperationException("Failed to deserialize country geometry or collection is empty.");
            }
            countryFeature = featuresCollection.FirstOrDefault() as Feature;
        }

        // Extract the geometry from the feature
        if (countryFeature is not null && !countryFeature.Geometry.IsEmpty)
            return countryFeature.Geometry;
        else
            throw new InvalidOperationException("Country geometry failed to load or is empty.");
    }

    /// <summary>
    /// Generates GeoJSON files and Voronoi maps for combined results and cohorts.
    /// </summary>
    public void GenerateMaps(
        DDRPModel model,
        Geometry countryBoundaries,
        int numberOfCohorts,
        int precisionGeoHash,
        bool useSafranOptimization,
        string outputDirectory,
        Dictionary<int, string> lifestageColors,
        Dictionary<int, string> lifestageByIndex)
    {
        // Generate maps for combined results
        var combinedResults = CombineCohortResults(model);
        Dictionary<string, (double Lat, double Lon, int Generation, int LifeStage)> results
            = (from kvp in combinedResults
               let latLon = geoHashService.Decode(kvp.Key)
               select KeyValuePair.Create(kvp.Key,
                                   (
                                        latLon.Lat,
                                           latLon.Lon,
                                        kvp.Value.NumGen,
                                           kvp.Value.LifeStage
                                   ))).ToDictionary();

        GenerateGeoJsonAndVoronoiMaps(
            results,
            countryBoundaries,
            precisionGeoHash,
            useSafranOptimization,
            outputDirectory,
            "combined-cohorts",
            lifestageColors,
            lifestageByIndex
        );

        // Generate maps for each cohort
        for (var cohort = 0; cohort < numberOfCohorts; cohort++)
        {
            var cohortResults = ExtractResultsFromModel(model, cohort);
            GenerateGeoJsonAndVoronoiMaps(
                cohortResults,
                countryBoundaries,
                precisionGeoHash,
                useSafranOptimization,
                outputDirectory,
                $"cohort-{cohort + 1}",
                lifestageColors,
                lifestageByIndex,
                cohort + 1
            );
        }
    }

    /// <summary>
    /// Groups Voronoi cells by their geohash based on the centroid of each cell.
    /// </summary>
    /// <param name="geometries">A collection of geometries representing Voronoi cells.</param>
    /// <param name="precision">The precision of the geohash used for grouping.</param>
    /// <returns>
    /// A dictionary where the key is the geohash and the value is a list of polygons
    /// corresponding to the Voronoi cells that fall within that geohash.
    /// </returns>
    public Dictionary<string, List<Polygon>> GroupVoronoiCellsByGeoHash(
        IEnumerable<Geometry> geometries, int precision)
    {
        return geometries
            .OfType<Polygon>()
            .GroupBy(cell => geoHashService.Encode(cell.Centroid.Y, cell.Centroid.X, precision))
            .ToDictionary(group => group.Key, group => group.ToList());
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Combines cohort results into a single weighted result for each location.
    /// </summary>
    private static Dictionary<string, LocationState> CombineCohortResults(DDRPModel model)
    {
        var combinedResults = new Dictionary<string, LocationState>();

        foreach (var locationId in model.LocationIds)
        {
            var combinedState = new LocationState();
            double lifeStage = 0;
            double numGen = 0;

            for (var cohort = 0; cohort < model.ModelCohortData.NumCohorts; cohort++)
            {
                var cohortState = model.GetLocationResults(locationId, cohort);
                var weight = model.ModelCohortData.Weights[cohort];

                // Combine results using weights
                combinedState.DdAccum += cohortState.DdAccum * weight;
                combinedState.DdTotal += cohortState.DdTotal * weight;
                combinedState.ColdUnitsCum += cohortState.ColdUnitsCum * weight;
                combinedState.HeatUnitsCum += cohortState.HeatUnitsCum * weight;
                lifeStage += cohortState.LifeStage * weight;
                numGen += cohortState.NumGen * weight;
            }
            combinedState.LifeStage = (int)Math.Round(lifeStage);
            combinedState.NumGen = (int)Math.Round(numGen);

            combinedResults[locationId] = combinedState;
        }

        return combinedResults;
    }

    private static (float Lat, float Lon, string GeoHash) GetLatLonAndGeoHash(
        int lambx, int lamby, Dictionary<(int, int), (float Lat, float Lon, string GeoHash)> lambertToLatLonMap)
    {
        if (lambertToLatLonMap.TryGetValue((lambx, lamby), out var latLon))
        {
            return latLon;
        }
        return (0, 0, string.Empty); // Default for invalid coordinates
    }

    /// <summary>
    /// Interpolates between two colors.
    /// </summary>
    private static string InterpolateColor(string startColor, string endColor, double fraction)
    {
        var r1 = Convert.ToInt32(startColor.Substring(1, 2), 16);
        var g1 = Convert.ToInt32(startColor.Substring(3, 2), 16);
        var b1 = Convert.ToInt32(startColor.Substring(5, 2), 16);

        var r2 = Convert.ToInt32(endColor.Substring(1, 2), 16);
        var g2 = Convert.ToInt32(endColor.Substring(3, 2), 16);
        var b2 = Convert.ToInt32(endColor.Substring(5, 2), 16);

        var r = (int)(r1 + (r2 - r1) * fraction);
        var g = (int)(g1 + (g2 - g1) * fraction);
        var b = (int)(b1 + (b2 - b1) * fraction);

        return $"#{r:X2}{g:X2}{b:X2}";
    }

    /// <summary>
    /// Extracts results for a specific cohort.
    /// </summary>
    private Dictionary<string, (double Lat, double Lon, int Generation, int LifeStage)> ExtractResultsFromModel(DDRPModel model, int cohort)
    {
        return model.LocationIds.ToDictionary(
            locationId => locationId,
            locationId =>
            {
                var locationState = model.GetLocationResults(locationId, cohort);
                var (latitude, longitude) = geoHashService.Decode(locationId);
                return (latitude, longitude, locationState.NumGen, locationState.LifeStage);
            });
    }

    private Polygon? FindContainingCell(
                    Dictionary<string, List<Polygon>> cellGroups,
        Point site,
        int precision)
    {
        var siteGeoHash = geoHashService.Encode(site.Y, site.X, precision);
        if (cellGroups.TryGetValue(siteGeoHash, out var candidateCells))
        {
            return candidateCells.FirstOrDefault(cell => cell.Contains(site));
        }
        return null;
    }

    /// <summary>
    /// Generates a GeoJSON file from the results.
    /// </summary>
    private void GenerateGeoJson(Dictionary<string, (double Lat, double Lon, int Generation, int LifeStage)> results,
        string filePath,
        int? cohort = null)
    {
        var features = results.Select(result =>
        {
            var (lat, lon, generation, lifeStage) = result.Value;
            var point = new GeoJSON.Text.Geometry.Point(new GeoJSON.Text.Geometry.Position(lat, lon));
            var properties = new Dictionary<string, object>
            {
                { "geoHash", result.Key },
                { "generation", generation },
                { "lifeStage", lifeStage },
                { "color", GetColorForGeneration(generation) },
                { "radius", 400 }
            };
            // Add cohort identifier if provided
            if (cohort.HasValue)
            {
                properties.Add("cohort", cohort.Value);
            }

            return new GeoJSON.Text.Feature.Feature(point, properties);
        }).ToList();

        var featureCollection = new GeoJSON.Text.Feature.FeatureCollection(features);
        // Use the cached options instance instead of creating a new one
        var geoJson = System.Text.Json.JsonSerializer.Serialize(featureCollection, options);

        // Write to file
        File.WriteAllText(filePath, geoJson);
    }

    /// <summary>
    /// Generates GeoJSON and Voronoi maps for a given set of results.
    /// </summary>
    private void GenerateGeoJsonAndVoronoiMaps(
        Dictionary<string, (double Lat, double Lon, int Generation, int LifeStage)> results,
        Geometry countryBoundaries,
        int precisionGeoHash,
        bool useSafranOptimization,
        string outputDirectory,
        string mapName,
        Dictionary<int, string> lifestageColors,
        Dictionary<int, string> lifestageByIndex,
        int? cohort = null)
    {
        // Generate GeoJSON file
        var geoJsonFilePath = Path.Combine(outputDirectory, $"{mapName}-generation-points.geojson");
        GenerateGeoJson(results, geoJsonFilePath);

        // Generate Voronoi map for generations
        var generationMapPath = Path.Combine(outputDirectory, $"{mapName}-generation-shapes.geojson");
        GenerateVoronoiGeoJson(
            results,
            r => r.Generation,
            GetColorForGeneration,
            null,
            countryBoundaries,
            generationMapPath,
            precisionGeoHash,
            useSafranOptimization,
            "generation",
            "generation",
            cohort
        );

        // Generate Voronoi map for life stages
        var lifeStageMapPath = Path.Combine(outputDirectory, $"{mapName}-lifestage-shapes.geojson");
        GenerateVoronoiGeoJson(
            results,
            r => r.LifeStage,
            lifeStage => lifestageColors.TryGetValue(lifeStage, out var value) ? value : "#CCCCCC",
            lifeStage => lifestageByIndex.TryGetValue(lifeStage, out var value) ? value : "Unknown",
            countryBoundaries,
            lifeStageMapPath,
            precisionGeoHash,
            useSafranOptimization,
            "lifeStageName",
            "lifeStage",
            cohort
        );
    }

    private void GenerateVoronoiGeoJson<T>(
            Dictionary<string, (double Lat, double Lon, int Generation, int LifeStage)> results,
    Func<(double Lat, double Lon, int Generation, int LifeStage), T> valueSelector,
    Func<T, string> colorSelector,
    Func<T, string>? labelSelector,
    Geometry countryGeometry,
    string filePath,
    int precisionGeoHash,
    bool useSafranOptimization,
    string labelPropertyName = "label",
    string valuePropertyName = "value"
)
    {
        var geometryFactory = NtsGeometryServices.Instance.CreateGeometryFactory(srid: 4326);
        var pointGeometries = results
            .Select(p => geometryFactory.CreatePoint(new Coordinate(p.Value.Lon, p.Value.Lat)))
            .ToArray();

        var voronoiBuilder = new VoronoiDiagramBuilder { Tolerance = 0.01 };
        voronoiBuilder.SetSites(new GeometryCollection(pointGeometries, geometryFactory));
        var voronoiDiagram = voronoiBuilder.GetDiagram(geometryFactory);

        // Assign Voronoi Cells by Value
        var cellValueMap = new Dictionary<Polygon, T>();
        if (useSafranOptimization)
        {
            // Faster : Precompute GeoHash for each Voronoi cell's centroid
            // The precision of the GeoHash determines the size of the grouped regions:
            // - Precision 4: ~20 km Ãƒâ€” 20 km, will be used for Meteo-France SAFRAN (~8 km x 8 km)
            // - Precision 5: ~5 km Ãƒâ€” 5 km
            // - Precision 6: ~1.2 km Ãƒâ€” 0.6 km
            var cellGroups = GroupVoronoiCellsByGeoHash(voronoiDiagram.Geometries, precisionGeoHash);
            var resultValues = results.Values.ToArray();
            for (var i = 0; i < pointGeometries.Length; i++)
            {
                var site = pointGeometries[i];
                var cell = FindContainingCell(cellGroups, site, precisionGeoHash);
                var value = valueSelector(resultValues[i]);
                if (cell is not null)
                    cellValueMap[cell] = value;
            }
        }
        else
        {
            var cells = voronoiDiagram.Geometries.Cast<Polygon>();
            var resultValues = results.Values.ToArray();
            for (var i = 0; i < pointGeometries.Length; i++)
            {
                var site = pointGeometries[i];
                var value = valueSelector(resultValues[i]);
                var cell = cells.FirstOrDefault(p => p.Contains(site));
                if (cell != null)
                    cellValueMap[cell] = value;
            }
        }

        // Merge adjacent cells with the same value
        var mergedPolygons = cellValueMap
            .GroupBy(kvp => kvp.Value!)
            .ToDictionary(
                g => g.Key,
                g => UnaryUnionOp.Union(g.Select(x => x.Key).ToArray()) as Geometry
            );

        // Clip polygons to country boundary and create feature collection
        var featureCollection = new FeatureCollection();
        foreach (var (value, geometry) in mergedPolygons)
        {
            if (geometry is null) continue;
            var clipped = geometry.Intersection(countryGeometry);
            if (clipped is null || clipped.IsEmpty) continue;

            var attributes = new AttributesTable
        {
            { "color", colorSelector(value) },
            { valuePropertyName, value }
        };
            if (labelSelector != null)
                attributes.Add(labelPropertyName, labelSelector(value));

            var feature = new Feature(clipped, attributes);
            featureCollection.Add(feature);
        }

        // Write the GeoJSON file
        var geoJsonWriter = new GeoJsonWriter();
        var geoJsonFinal = geoJsonWriter.Write(featureCollection);
        File.WriteAllText(filePath, geoJsonFinal);
    }

    /// <summary>
    /// Generates a Voronoi GeoJSON map.
    /// </summary>
    private void GenerateVoronoiGeoJson<T>(
        Dictionary<string, (double Lat, double Lon, int Generation, int LifeStage)> results,
        Func<(double Lat, double Lon, int Generation, int LifeStage), T> valueSelector,
        Func<T, string> colorSelector,
        Func<T, string>? labelSelector,
        Geometry countryGeometry,
        string filePath,
        int precisionGeoHash,
        bool useSafranOptimization,
        string labelPropertyName,
        string valuePropertyName,
        int? cohort = null)
    {
        var geometryFactory = NtsGeometryServices.Instance.CreateGeometryFactory(srid: 4326);
        var pointGeometries = results
            .Select(p => geometryFactory.CreatePoint(new Coordinate(p.Value.Lon, p.Value.Lat)))
            .ToArray();

        var voronoiBuilder = new VoronoiDiagramBuilder { Tolerance = 0.01 };
        voronoiBuilder.SetSites(new GeometryCollection(pointGeometries, geometryFactory));
        var voronoiDiagram = voronoiBuilder.GetDiagram(geometryFactory);

        // Compute Voronoi cell groups once
        var cellGroups = GroupVoronoiCellsByGeoHash(voronoiDiagram.Geometries, precisionGeoHash);

        // Assign Voronoi Cells by Value
        var cellValueMap = new Dictionary<Polygon, T>();
        if (useSafranOptimization)
        {
            // Faster : Precompute GeoHash for each Voronoi cell's centroid
            // The precision of the GeoHash determines the size of the grouped regions:
            // - Precision 4: ~20 km Ãƒâ€” 20 km, will be used for Meteo-France SAFRAN (~8 km x 8 km)
            // - Precision 5: ~5 km Ãƒâ€” 5 km
            // - Precision 6: ~1.2 km Ãƒâ€” 0.6 km
            var resultValues = results.Values.ToArray();
            for (var i = 0; i < pointGeometries.Length; i++)
            {
                var site = pointGeometries[i];
                var cell = FindContainingCell(cellGroups, site, precisionGeoHash);
                var value = valueSelector(resultValues[i]);
                if (cell is not null)
                    cellValueMap[cell] = value;
            }
        }
        else
        {
            var cells = voronoiDiagram.Geometries.Cast<Polygon>();
            var resultValues = results.Values.ToArray();
            for (var i = 0; i < pointGeometries.Length; i++)
            {
                var site = pointGeometries[i];
                var value = valueSelector(resultValues[i]);
                var cell = cells.FirstOrDefault(p => p.Contains(site));
                if (cell != null)
                    cellValueMap[cell] = value;
            }
        }

        // Merge adjacent cells with the same value
        var mergedPolygons = cellValueMap
            .GroupBy(kvp => kvp.Value)
            .ToDictionary(
                g => g.Key,
                g => UnaryUnionOp.Union(g.Select(x => x.Key).ToArray()) as Geometry
            );

        // Clip polygons to country boundary and create feature collection
        var featureCollection = new FeatureCollection();
        foreach (var (value, geometry) in mergedPolygons)
        {
            if (geometry is null) continue;
            var clipped = geometry.Intersection(countryGeometry);
            if (clipped is null || clipped.IsEmpty) continue;

            var attributes = new AttributesTable
            {
                { "color", colorSelector(value) },
                { valuePropertyName, value }
            };

            // Add cohort identifier if provided
            if (cohort.HasValue)
            {
                attributes.Add("cohort", cohort.Value);
            }

            if (labelSelector != null)
                attributes.Add(labelPropertyName, labelSelector(value));

            var feature = new Feature(clipped, attributes);
            featureCollection.Add(feature);
        }

        // Write the GeoJSON file
        var geoJsonWriter = new GeoJsonWriter();
        var geoJsonFinal = geoJsonWriter.Write(featureCollection);
        File.WriteAllText(filePath, geoJsonFinal);
    }

    /// <summary>
    /// Gets a color for a generation based on a gradient.
    /// </summary>
    private string GetColorForGeneration(int generation)
    {
        // Define the gradient colors
        var startColor = "#2CA02C"; // Green
        var midColor = "#FF7F0E";  // Orange
        var endColor = "#D62728";  // Red

        // Define the maximum generation for the gradient
        var maxGeneration = 9;

        // Handle out-of-range generations
        if (generation < 0) return "#000000"; // Black for invalid generation
        if (generation > maxGeneration) return "#000000"; // Black for out-of-range generation

        // Calculate the fraction for interpolation
        var fraction = (double)generation / maxGeneration;

        // Interpolate between green and orange for the first half of the gradient
        if (fraction <= 0.5)
        {
            var adjustedFraction = fraction / 0.5; // Normalize to 0-1 for the first half
            return InterpolateColor(startColor, midColor, adjustedFraction);
        }
        else
        {
            // Interpolate between orange and red for the second half of the gradient
            var adjustedFraction = (fraction - 0.5) / 0.5; // Normalize to 0-1 for the second half
            return InterpolateColor(midColor, endColor, adjustedFraction);
        }
    }

    private string GetGeoHash(double latitude, double longitude, int precision = 4)
    {
        return geoHashService.Encode(latitude, longitude, precision);
    }

    #endregion Private Methods
}