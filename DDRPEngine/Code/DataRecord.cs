using System;

namespace Ddrp_Dotnet.Engine.Code;
#pragma warning disable IDE1006 // Naming Styles
public readonly record struct DataRecord(int Id, int LAMBX, int LAMBY, DateOnly DATE, float T_Q, float TINF_H_Q, float TSUP_H_Q, float Lat, float Lon, string GeoHash);
#pragma warning restore IDE1006 // Naming Styles