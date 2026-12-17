// Ignore Spelling: conf

using nietras.SeparatedValues;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using DDRP.Engine.Maps;
using DDRP.Engine.Weather;

namespace DDRP.Engine.Weather;

public class WeatherDataService(GeoHashService geoHashService)
{
    #region Public Methods

    public List<DataRecord> ReadSafranCsvData(
        string csvPath,
        List<CoordinateRecord> conversionLambertData,
        int geohashPrecision,
        DateOnly? startDate = null,
        DateOnly? endDate = null)
    {
        var effectiveStart = startDate ?? DateOnly.MinValue;
        var effectiveEnd = endDate ?? DateOnly.MaxValue;

        var dataRecords = new List<DataRecord>();
        var id = 0;

        var lambertToLatLonMap = conversionLambertData
            .ToDictionary(c => (c.LAMBX, c.LAMBY), c => (c.LAT_DG, c.LON_DG, GeoHash: geoHashService.Encode(c.LAT_DG, c.LON_DG, geohashPrecision)));

        using (var reader = Sep.New(';').Reader((conf) => Configurer(conf)).FromFile(csvPath))
        {
            var lambxIndex = reader.Header.IndexOf("LAMBX");
            var lambyIndex = reader.Header.IndexOf("LAMBY");
            var dateIndex = reader.Header.IndexOf("DATE");
            var t_qIndex = reader.Header.IndexOf("T_Q");
            var tinf_h_qIndex = reader.Header.IndexOf("TINF_H_Q");
            var tsup_h_qIndex = reader.Header.IndexOf("TSUP_H_Q");

            foreach (var readRow in reader)
            {
                var lambx = readRow[lambxIndex].Parse<int>();
                var lamby = readRow[lambyIndex].Parse<int>();
                var date = DateOnly.ParseExact(readRow[dateIndex].ToString(), "yyyyMMdd", CultureInfo.InvariantCulture);

                if (date < effectiveStart || date > effectiveEnd)
                    continue;

                var t_q = readRow[t_qIndex].Parse<float>();
                var tinf_h_q = readRow[tinf_h_qIndex].Parse<float>();
                var tsup_h_q = readRow[tsup_h_qIndex].Parse<float>();

                if (lambertToLatLonMap.TryGetValue((lambx, lamby), out var latLon))
                {
                    dataRecords.Add(new DataRecord(id++, lambx, lamby, date, t_q, tinf_h_q, tsup_h_q, latLon.LAT_DG, latLon.LON_DG, latLon.GeoHash));
                }
            }
        }

        return dataRecords;
    }

    public static List<CoordinateRecord> ReadStationListSafranCsv(string csvPath)
    {
        var dataRecords = new List<CoordinateRecord>();

        using (var reader = Sep.New(';').Reader((conf) => Configurer(conf)).FromFile(csvPath))
        {
            var lambxIndex = reader.Header.IndexOf("LAMBX (hm)");
            var lambyIndex = reader.Header.IndexOf("LAMBY (hm)");
            var latIndex = reader.Header.IndexOf("LAT_DG");
            var lonIndex = reader.Header.IndexOf("LON_DG");

            foreach (var readRow in reader)
            {
                var lambx = readRow[lambxIndex].Parse<int>();
                var lamby = readRow[lambyIndex].Parse<int>();
                var lat = float.Parse(readRow[latIndex].ToString().Replace(',', '.'), CultureInfo.InvariantCulture);
                var lon = float.Parse(readRow[lonIndex].ToString().Replace(',', '.'), CultureInfo.InvariantCulture);

                dataRecords.Add(new CoordinateRecord(lambx, lamby, lat, lon));
            }
        }

        return dataRecords;
    }

    #endregion Public Methods

    #region Private Methods

    private static SepReaderOptions Configurer(SepReaderOptions conf)
    {
        return new SepReaderOptions()
        {
            HasHeader = true,
        };
    }

    #endregion Private Methods
}
