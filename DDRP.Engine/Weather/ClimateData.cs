// Ignore Spelling: perc Longhorned Anoplophora glabripennis Motschulsky Agrilus planipennis leafminer Thaumatotibia leucotreta Parametres Accum

using System;
using System.Collections.Generic;
using DDRP.Engine.Weather;

namespace DDRP.Engine.Weather;

// Climate data for a specific location
public record class ClimateData
{
    public Dictionary<DateOnly, DailyWeather> WeatherRecords { get; set; }

    public ClimateData()
    {
        WeatherRecords = [];
    }

    public void AddDailyData(DateOnly date, double tMax, double tMin)
    {
        WeatherRecords[date] = new DailyWeather
        {
            TMax = tMax,
            TMin = tMin
        };
    }
}
