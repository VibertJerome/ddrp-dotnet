# DDRP Proof of Concept (POC)

This proof of concept demonstrates the integration of SAFRAN weather data with the DDRP (Degree-Days Risk Prediction) model to generate pest development maps using geospatial visualization.

## Overview

The application:

- Processes weather station data from Météo-France SAFRAN dataset
- Runs insect development models based on temperature data
- Generates interactive GeoJSON maps showing pest generations and life stages
- Uses Voronoi diagrams for spatial interpolation

### Key Directories

| Purpose | Location |
| --------- | ---------- |
| **Input Data** | `%TEMP%\DDRP\Data\` |
| **Output Maps** | `%TEMP%\DDRP\Output\` |
| **View Maps** | [geojson.tools](https://geojson.tools/) (drag & drop) |

## Requirements

- .NET 10.0 SDK or later
- SAFRAN weather data files from Météo-France (see Data Requirements below)
- Country boundary GeoJSON file for your region (see Data Requirements below)

## Running the Application

### Quick Start

Run the application with the default country (France):

```powershell
dotnet run --file app.cs
```

Or using the shorthand:

```powershell
dotnet app.cs
```

Run for a specific country:

```powershell
dotnet run --file app.cs ch    # Switzerland
dotnet app.cs ch               # Shorthand for Switzerland
dotnet app.cs de               # Germany
dotnet app.cs be               # Belgium
```

### Supported Countries

- `fr` - France (default)
- `ch` - Switzerland
- `de` - Germany
- `be` - Belgium

## Data Requirements

### Data Directory Location

All input data files must be placed in: **`%TEMP%\DDRP\Data\`**

On Windows, this typically resolves to:

``` cmd
C:\Users\<YourUsername>\AppData\Local\Temp\DDRP\Data\
```

You can quickly navigate there by:

1. Press `Win + R`
2. Type `%TEMP%\DDRP\Data`
3. Press Enter

### Required Files

The application requires the following files from Météo-France:

### 1. Station Coordinates File

**File**: `coordonnees_grille_safran_lambert-2-etendu.csv`

**Download from**: <https://object.files.data.gouv.fr/meteofrance/data/synchro_ftp/REF_CC/SIM/coordonnees_grille_safran_lambert-2-etendu.csv>

This file contains the Lambert coordinates to Lat/Lon conversion data for SAFRAN grid points.

### 2. Weather Data File

**File**: `QUOT_SIM2_previous-2020-202601.csv`

**Download from**: <https://object.files.data.gouv.fr/meteofrance/data/synchro_ftp/REF_CC/SIM/QUOT_SIM2_previous-2020-202601.csv.gz> (compressed)

This file contains the daily SAFRAN climate data including temperature records.

### 3. Country Boundary Files

Boundaries are required to generate Voronoi diagrams and limit the analysis to the country of interest. You can obtain GeoJSON boundary files from sites like: <https://geojson-maps.kyd.au/>

**Files**: `fr.json`, `ch.json`, `be.json`

Place the GeoJSON country boundary files for your region in the same data directory (`%TEMP%\DDRP\Data\`):

- `fr.json` - France boundaries
- `ch.json` - Switzerland boundaries

**Note**: You only need the boundary file for the country you want to analyze.

### Complete File Checklist

After downloading and placing files, your data directory should contain:

``` text
%TEMP%\DDRP\Data\
├── coordonnees_grille_safran_lambert-2-etendu.csv
├── QUOT_SIM2_previous-2020-202601.csv
└── fr.json (or ch.json, de.json, be.json)
```

## Output

### Output Location

The application generates GeoJSON files in: **`%TEMP%\DDRP\Output\`**

On Windows, this typically resolves to:

``` cmd
C:\Users\<YourUsername>\AppData\Local\Temp\DDRP\Output\
```

The exact path is displayed in the console when the application completes.

### Generated Maps

For each analysis, the following maps are created:

#### Combined Cohorts

- `combined-cohorts-generation-points.geojson` - Point map of pest generations
- `combined-cohorts-generation-shapes.geojson` - Voronoi regions colored by generation
- `combined-cohorts-lifestage-shapes.geojson` - Voronoi regions colored by life stage

#### Individual Cohorts

For each cohort (1-7):

- `cohort-N-generation-points.geojson`
- `cohort-N-generation-shapes.geojson`
- `cohort-N-lifestage-shapes.geojson`

### Viewing the Maps

#### Quick View (Recommended)

##### Drag and Drop with GeoJSON.tools

1. Open [https://geojson.tools/](https://geojson.tools/) in your web browser
2. Navigate to `%TEMP%\DDRP\Output\` in Windows Explorer
3. Drag and drop any `.geojson` file onto the browser window
4. Interact with the map - zoom, pan, and click features to explore data

**Why GeoJSON.tools?**

- No installation required
- Instant visualization
- Works offline after initial load
- Supports multiple files
- Interactive feature inspection

#### Desktop GIS Applications

The GeoJSON files can also be opened in:

- **QGIS** (free, open-source)
- **ArcGIS**
- [geojson.io](https://geojson.io) (alternative online viewer)
- Any GIS software supporting GeoJSON format

## Configuration

You can modify the following parameters in [app.cs](app.cs):

```csharp
var pest = DDRPModel.PestSpecies.TutaAbsoluta;  // Pest species
var numberOfCohorts = 7;                        // Number of cohorts
var cohortPerc = 0.95;                         // Cohort percentage
var precisionGeoHash = 4;                      // Voronoi optimization precision
var locationGeoHashPrecision = 6;              // Location grouping precision
var year = 2025;                               // Analysis year
```

## Architecture

### Key Components

- **WeatherDataService**: Handles SAFRAN data loading and coordinate conversion
- **GeoHashService**: Manages geohash encoding for spatial optimization
- **DDRPModelService**: Executes the pest development model
- **MapGenerationService**: Creates GeoJSON outputs and Voronoi diagrams

### Data Flow

``` text
SAFRAN Weather Data → GeoHash Mapping → DDRP Model → Voronoi Generation → GeoJSON Output
```

## Performance Optimization

The application uses GeoHash-based spatial indexing to optimize Voronoi diagram generation for large datasets. You can adjust the `precisionGeoHash` parameter to balance between accuracy and performance:

- Lower precision (3-4): Faster processing, coarser resolution
- Higher precision (5-6): Slower processing, finer resolution

## Pest Species

Currently configured for **Tuta absoluta** (Tomato leaf miner). The model can be adapted for other species by modifying the `pest` parameter and providing appropriate species parameters.

## Dependencies

The application automatically downloads the following NuGet packages:

| Package | Version | License | Purpose |
| --------- | --------- | --------- | --------- |
| `geohash-dotnet` | 2.3.0 | MIT | GeoHash encoding/decoding |
| `GeoJSON.Text` | 1.1.0 | MIT | GeoJSON serialization |
| `NetTopologySuite` | 2.6.0 | BSD-3-Clause | Geometric operations |
| `NetTopologySuite.IO.GeoJSON` | 4.0.0 | BSD-3-Clause | GeoJSON I/O |
| `Newtonsoft.Json` | 13.0.4 | MIT | JSON processing |
| `Sep` | 0.12.2 | MIT | CSV parsing |

### License Compatibility

All dependencies use permissive open-source licenses (**MIT** and **BSD-3-Clause**) that are **fully compatible with GPLv3**:

- **MIT License**: Very permissive, allows use, modification, and distribution under GPLv3
- **BSD-3-Clause**: Also permissive, can be combined with GPLv3 code without conflicts

### Checking Licenses

To verify dependency licenses in any .NET project, you can use:

```powershell
# Install the license checker tool (one-time)
dotnet tool install --global dotnet-project-licenses

# Check licenses (requires a .csproj file)
dotnet-project-licenses --input . -f table
```

**Note**: Since this project uses C# script format (`.cs`), you would need to create a temporary console project and add the packages to check their licenses using this tool.

## Troubleshooting

### File Not Found Errors

If you see errors about missing data files:

1. Verify all required files are in `%TEMP%\DDRP\Data\` (see Complete File Checklist above)
2. Check that the country boundary JSON file (e.g., `fr.json`) exists in the data directory
3. Ensure file names match exactly (case-sensitive on some systems)
4. The application will display the exact path it's looking for in error messages

### Quick Check

To verify your data directory setup, run in PowerShell:

```powershell
ls "$env:TEMP\DDRP\Data"
```

You should see the two CSV files and at least one country JSON file.

### Memory Issues

For large datasets, the application may require significant memory. Monitor memory usage and consider:

- Reducing the date range in the data files
- Increasing the `precisionGeoHash` value (reduces points)
- Processing smaller geographic regions

## License

This project is licensed under the GPLv3 License. See [LICENSE](../LICENSE) file in the repository root.

All third-party dependencies use permissive licenses (MIT, BSD-3-Clause) that are fully compatible with GPLv3. See the [Dependencies](#dependencies) section for details.

## Further Information

For more details about the DDRP model and analyses, see [Docs/ModelAnalyses](../Docs/ModelAnalyses) directory.

## Contact

For questions or issues, please open an issue in the GitHub repository.
