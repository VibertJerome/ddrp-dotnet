# Species Parameter Files (`spp_params`)

This directory contains parameter files for pest species used in DDRP (Degree-Days Risk Prediction Platform) model backward compatibility for the model of Brittany Barker <https://github.com/bbarker505/ddrp_v3>

## Purpose

Each `.params` file provides the biological and climatic parameters required to run DDRP or similar phenology models for a specific pest species. These files allow the DDRP engine to reproduce or compare results with previous model versions or external datasets.

## File Format

- Each file is a plain text file, using R-style assignment (`<-`) and comments (`#`).
- Parameters include stage order, degree-day thresholds, lower/upper developmental thresholds, event labels, and climate suitability values.
- Files are exported from the PMFL database for DDRP v3 compatibility.

## Example Parameters
- `fullname`: Scientific/common name of the pest
- `stgorder`: Life stage order (e.g., eggs, larvae, pupae, adults)
- `eggLDT`, `eggUDT`: Lower/upper developmental thresholds for eggs (°C)
- `larvaeDD`, `pupDD`, `adultDD`: Degree-days required for each stage
- `calctype`: Calculation method (e.g., singleSine)
- `coldstress_threshold`, `heatstress_threshold`: Climate suitability parameters
- `distro_mean`, `distro_var`: Overwintering emergence distribution

## Usage

- These files are used by DDRP for backward compatibility and validation.
- To add a new species, export the parameters from the PMFL database or follow the format of existing files.
- Do not edit these files unless you are updating species parameters for scientific reasons.

## File List

- BrownMarmoratedStinkBug.params
- CarrotRustFly_1.params
- CarrotRustFly_2.params
- EuropeanEarwig_1.params
- EuropeanEarwig_2.params
- GreenCitrusAphid.params
- PlumFruitMoth.params
- PlumSawfly.params
- RhodesianTobaccoCapsid.params
- RosyAppleAphid.params
- WhitePeachScale.params

## License

Parameter files are provided for scientific and research use. See the main repository license for details.
