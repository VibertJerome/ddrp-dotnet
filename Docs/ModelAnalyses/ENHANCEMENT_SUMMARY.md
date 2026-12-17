# Enhancement Summary: Model Analysis Guidelines

## Overview

The `ReadMe.md` and `LisezMoi.md` files in the Docs/ModelAnalyses directory have been enhanced with additional guidance for extracting and determining key biological and ecological information from literature sources and database records.

## New Sections Added

### 1. Voltinism Determination (Section 9)

**Purpose**: Determine if a species is monovoltine (one generation/year) or multivoltine (multiple generations/year)

**Method**:
- Calculate total cycle degree-days (DD) by summing all life stage requirements
- Apply threshold criteria:
  - **Monovoltine**: Total DD > 2000
  - **Multivoltine**: Total DD < 2000
  - **Facultative**: 1500-2000 DD (climate-dependent)

**Information Sources**:
- Literature abstracts (keywords: "generation", "voltinism", "univoltine", "bivoltine", "multivoltine")
- Field studies reporting observed generations per year
- Climate zone context (tropical vs temperate)

### 2. Larval Substages Identification (Section 10)

**Purpose**: Determine the number of larval instars (L1, L2, L3, etc.)

**Method**:
- Query ThermalRequirement database for fields:
  - Tl1-Tl5 (temperature thresholds)
  - D1-D5 (degree-day requirements)
  - Db1-Db5 (base degree-days)
- Decision rules:
  - Only `Lt` and `Dlt` filled → "No substages"
  - Multiple Tl/D/Db fields filled → Count substages

**Information Sources**:
- Literature abstracts (keywords: "instar", "larval stage", "L1", "L2")
- Development studies describing instar progression
- ThermalRequirement database records

### 3. Host Plant Determination (Section 11)

**Purpose**: Extract comprehensive host plant information

**Method**:
- **From Abstracts**: Search for plant names and phrases like "host plant", "feeds on", "pest of"
- **From Database**: 
  - Check Taxonomy record (via TaxonomyId)
  - Query HostPlantTaxonomy table
  - Review Comments field
- **From DDRP Parameters**: Check `pestof` field in spp_params/*.params files

**Standardization**:
- Use scientific names when available
- Verify against existing HostPlant table (avoid duplicates)
- Categorize by crop type, economic importance, geographic distribution

### 4. Enhanced Overwintering Information (Section 1)

**Added Information Sources**:
- Abstract keyword searches ("overwinter", "diapause", "quiescence", "hibernate", "dormancy")
- Field observation indicators
- Clear distinction between diapause and quiescence

## Updated SUMMARY Section

### New Taxonomic Information Table

A comprehensive table has been added to capture all relevant taxonomic and biological metadata:

| Field | Description |
|-------|-------------|
| Kingdom - Species | Complete taxonomic hierarchy |
| Common name(s) | All known common names |
| EPPO Code | 6-letter standardized code |
| **Voltinism** | Monovoltine/Multivoltine determination |
| **Number of larval instars** | Count and notation (e.g., "5 instars (L1-L5)") |
| **Overwintering stage** | Stage and type (e.g., "Larva (diapause)") |
| **Overwintering type** | Diapause/Quiescence/None |
| **Primary hosts** | 3-5 most important host plants |

Each field includes:
- Value column
- Source column (for traceability)
- Notes column (for additional context)

## Determination Criteria

### Voltinism Thresholds

```
Monovoltine:  Total cycle DD > 2000
Facultative:  1500 ≤ Total cycle DD ≤ 2000
Multivoltine: Total cycle DD < 2000
```

**Rationale**: 
- In temperate climates, growing season typically provides 2000-3000 DD
- Species requiring >2000 DD can typically complete only one generation
- Species requiring <2000 DD can complete multiple generations

### Larval Substage Detection

**Database Fields**:
```sql
-- Temperature thresholds
Tl1, Tl2, Tl3, Tl4, Tl5

-- Degree-day requirements
D1, D2, D3, D4, D5

-- Base degree-days
Db1, Db2, Db3, Db4, Db5
```

**Query Example**:
```sql
SELECT 
    CASE 
        WHEN Tl1 IS NOT NULL THEN 1 ELSE 0 END +
        CASE WHEN Tl2 IS NOT NULL THEN 1 ELSE 0 END +
        CASE WHEN Tl3 IS NOT NULL THEN 1 ELSE 0 END +
        CASE WHEN Tl4 IS NOT NULL THEN 1 ELSE 0 END +
        CASE WHEN Tl5 IS NOT NULL THEN 1 ELSE 0 END AS NumLarvalSubstages
FROM pratique.ThermalRequirementConfiguration
WHERE TaxonomyId = ?
```

### Host Plant Extraction

**Priority Order**:
1. Database HostPlantTaxonomy (most reliable, structured)
2. DDRP `pestof` parameter (curated for models)
3. Literature abstracts (comprehensive but requires parsing)
4. Comments fields (supplementary information)

**Keywords to Search**:
- "host", "host plant", "hosts"
- "feeds on", "feeding"
- "pest of", "attacks"
- Crop names, plant families
- "polyphagous", "monophagous", "oligophagous"

## Implementation Benefits

1. **Completeness**: Ensures all key biological parameters are identified and documented
2. **Traceability**: Each determination includes source information
3. **Consistency**: Standardized thresholds and criteria across all model analyses
4. **Efficiency**: Clear guidance reduces time spent searching for information
5. **Database Integration**: Explicit links to database fields and queries

## Usage Workflow

When analyzing a new species model:

1. **Start with Taxonomy**: Fill basic taxonomic information
2. **Calculate Voltinism**: Sum all stage DDs and apply threshold
3. **Check Database**: Query ThermalRequirement for substages
4. **Extract Hosts**: Search abstract, database, and parameters
5. **Determine Overwintering**: Identify stage and type from literature
6. **Complete Summary Tables**: Fill all fields with sources

## Files Modified

- `ReadMe.md` (English version)
- `LisezMoi.md` (English copy retained at the legacy path)

Both files now include:
- Section 9: Voltinism determination
- Section 10: Larval substages identification
- Section 11: Host plant determination
- Enhanced Section 1: Overwintering information sources
- New comprehensive Taxonomic Information Table in SUMMARY section

## Next Steps

To implement these enhancements in your workflow:

1. Review the new sections in `ReadMe.md` or `LisezMoi.md`
2. When creating new model analyses, use the enhanced Taxonomic Information Table
3. Apply the voltinism threshold criteria to classify species
4. Query the ThermalRequirement database to determine larval substages
5. Extract host plant information from all recommended sources
6. Document all determinations with their sources for traceability
