# Modèle DDRP

## Vue d'ensemble

Ceci est un clone et une réécriture en C# du modèle **Degree-Day Risk and Pest Event Mapping System (DDRP)**, un outil de simulation qui modélise le développement des ravageurs et la dynamique des populations à partir de données de température. Le modèle utilise des calculs de degrés-jours pour simuler la progression des stades de vie des ravageurs et l'impact des conditions climatiques sur leurs populations. Il prend en charge les simulations basées sur les cohortes, permettant une analyse détaillée du développement des ravageurs sur plusieurs générations :
<https://github.com/bbarker505/ddrp_v3>

---

## Différence importante par rapport à DDRP v3 d'origine 

> **Note :**
> Dans cette implémentation C#, la progression des générations et des stades de vie, ainsi que l'accumulation des degrés-jours, sont calculées indépendamment pour chaque cohorte. Pour rester compatible avec DDRP v3 (qui publie des résultats basés sur la cohorte "centrale" ou "première"), vous pouvez obtenir des résultats équivalents en récupérant les données de la **première cohorte**.
>
> Cela signifie que, même si le modèle prend en charge une simulation complète par cohortes et produit des sorties pour toutes les cohortes, les résultats de la première cohorte correspondent aux sorties principales de DDRP v3.

---

Le code fourni pour le Degree-Day Risk and Pest Event Mapping System (DDRP) ne modélise pas explicitement la longévité des femelles ni la durée pendant laquelle elles pondent des œufs. Le modèle DDRP est principalement optimisé pour une utilisation sur les premières générations de données, en particulier la génération initiale.

Cet outil est particulièrement utile pour les études agricoles et écologiques, permettant aux utilisateurs de prédire le comportement des ravageurs et d'optimiser les stratégies de gestion des ravageurs.

---

## Caractéristiques

### 1. Intégration des données météorologiques

- Lit les données météorologiques à partir de fichiers CSV (par exemple, données climatiques SAFRAN).
- Prend en charge la conversion des coordonnées Lambert en Latitude/Longitude.
- Calcule le GeoHash pour le regroupement spatial des données météorologiques.
- Regroupe les données météorologiques par GeoHash pour un traitement efficace.

### 2. Calculs des degrés-jours

- Prend en charge deux méthodes de calcul :
  - **Méthode de la moyenne** : calcule les degrés-jours à partir de la température moyenne.
  - **Méthode du triangle** : utilise une approximation triangulaire pour les calculs de degrés-jours.
- Seuils de développement inférieur et supérieur configurables (LDT et UDT) pour chaque stade de vie du ravageur.

### 3. Modélisation basée sur les cohortes

- Simule le développement des ravageurs à travers plusieurs cohortes.
- Les cohortes sont générées en utilisant des **lois de distribution normale** pour représenter la variabilité de l'émergence des ravageurs.
- Chaque cohorte se voit attribuer une moyenne et un poids basés sur le pourcentage spécifié de la population à modéliser.

### 4. Progression des stades de vie

- Suit la progression des ravageurs à travers les stades de vie (par exemple, Œuf, Larve, Pupe, Adulte).
- Prend en charge les stades d'hivernage (par exemple, Œuf d'hivernage, Larve d'hivernage).
- Gère la diapause obligatoire pour les espèces ayant des exigences spécifiques d'hivernage.

### 5. Analyse du stress climatique

- Modélise l'impact du stress dû au froid et à la chaleur sur les populations de ravageurs.
- Calcule les unités de stress cumulées et détermine les niveaux d'exclusion (aucun, modéré, sévère).

### 6. Génération de cartes

- Génère des fichiers GeoJSON pour la visualisation :
  - Cartes ponctuelles pour le développement des ravageurs.
  - Cartes de Voronoï pour les générations de ravageurs et les stades de vie.
- Prend en charge la génération de cartes spécifiques aux cohortes avec des identifiants de cohorte.

### 7. Optimisation des performances

- Optimisé pour les grands ensembles de données en utilisant la mise en cache et les mappages prétraités.
- Prend en charge les optimisations spatiales basées sur GeoHash pour un traitement plus rapide.

---

## Génération de cohortes avec distribution normale

Le modèle DDRP utilise des **lois de distribution normale** pour générer des cohortes, représentant la variabilité de l'émergence des ravageurs. Ce processus garantit que le modèle capture la propagation naturelle du développement des ravageurs au sein d'une population.

### Étapes pour la génération de cohortes

1. **Définir la distribution** :
   - Le modèle utilise une distribution normale caractérisée par :
     - **Moyenne (`DistroMean`)** : le temps biologique moyen d'émergence (degrés-jours).
     - **Variance (`DistroVar`)** : la variabilité du temps biologique d'émergence (degrés-jours).
     - **Borne inférieure (`XDist1`)** : le temps d'émergence minimum en degrés-jours. C'est le point le plus précoce en temps thermique où les premiers individus commencent à émerger du stade d'hivernage.
     - **Borne supérieure (`XDist2`)** : le temps d'émergence maximum en degrés-jours. C'est le point le plus tardif en temps thermique où les derniers individus terminent l'émergence du stade d'hivernage.
   - En option, une distribution normale asymétrique peut être utilisée pour les distributions asymétriques.
   - **Note** : `XDist1` et `XDist2` sont des **valeurs absolues en degrés-jours**, pas des percentiles. Elles représentent l'amplitude biologique de la variation d'émergence au sein de la population. Par exemple, une espèce avec XDist1=50 et XDist2=200 signifie que l'émergence se produit entre 50 et 200 degrés-jours accumulés.

2. **Construire la distribution** :
   - La distribution est discrétisée entre les temps d'émergence minimum (`XDist1`) et maximum (`XDist2`).
   - La fonction de densité de probabilité (`yDist`) est calculée pour chaque point en utilisant la forme de distribution spécifiée :
     - **Normale** : courbe en cloche symétrique.
     - **Log-normale** : distribution asymétrique pour une émergence asymétrique.
     - **Normale asymétrique** : distribution asymétrique personnalisée.

3. **Calculer la fonction de répartition (CDF)** :
   - La fonction de répartition est calculée pour déterminer la proportion de la population qui émerge à un moment donné.

4. **Filtrer la distribution** :
   - La distribution est filtrée pour inclure uniquement le pourcentage spécifié (`perc`) de la population (par exemple, 95 %).
   - Les limites inférieure et supérieure de la distribution filtrée sont déterminées.

5. **Diviser en cohortes** :
   - La distribution filtrée est divisée en `n` cohortes (par exemple, 7 cohortes).
   - Chaque cohorte se voit attribuer :
     - **Moyenne** : le temps d'émergence moyen pour la cohorte.
     - **Poids** : la proportion de la population représentée par la cohorte.

6. **Générer la matrice de degrés-jours** :
   - Une matrice de degrés-jours est créée pour chaque cohorte, précisant les degrés-jours requis pour chaque stade de vie.

---

### Exemple de génération de cohortes

Avec les paramètres suivants :

- `DistroMean = 25` (temps d'émergence moyen en degrés-jours depuis le début du stade d'hivernage).
- `DistroVar = 200` (variance du temps d'émergence).
- `DistroShape = "normal"` (distribution normale).
- `XDist1 = 50` (émergence minimum à 50 degrés-jours accumulés).
- `XDist2 = 200` (émergence maximum à 200 degrés-jours accumulés).
- `numberOfCohorts = 7` (nombre de cohortes).
- `perc = 0,95` (95 % de la population).

Le modèle va :

1. Générer une distribution normale avec moyenne=25 et variance=200.
2. Calculer la densité de probabilité entre 50 DJ et 200 DJ.
3. Filtrer la distribution pour inclure 95 % de la population.
4. Diviser la distribution filtrée en 7 cohortes.
5. Attribuer à chaque cohorte un temps d'émergence moyen (en DJ) et un poids (proportion de la population) basés sur la distribution filtrée.

---

## Données d'entrée

### 1. Données météorologiques

- Fichier CSV contenant des données météorologiques quotidiennes.
- Colonnes requises :
  - `LAMBX` : coordonnée Lambert X.
  - `LAMBY` : coordonnée Lambert Y.
  - `DATE` : date au format `yyyyMMdd`.
  - `T_Q` : température moyenne.
  - `TINF_H_Q` : température minimale.
  - `TSUP_H_Q` : température maximale.

### 2. Conversion Lambert en Lat/Lon

- Fichier CSV mappant les coordonnées Lambert aux coordonnées Latitude/Longitude.
- Colonnes requises :
  - `LAMBX (hm)` : coordonnée Lambert X.
  - `LAMBY (hm)` : coordonnée Lambert Y.
  - `LAT_DG` : latitude en degrés.
  - `LON_DG` : longitude en degrés.

---

## Données de sortie

### 1. Fichiers GeoJSON

- Cartes ponctuelles :
  - Contiennent des données de développement des ravageurs pour chaque emplacement.
  - Incluent des propriétés telles que génération, stade de vie et identifiant de cohorte.
- Cartes de Voronoï :
  - Visualisent les générations de ravageurs et les stades de vie sous forme de polygones.

### 2. Fichiers CSV

- Résultats exportés pour chaque emplacement, incluant :
  - Degrés-jours totaux.
  - Stade de vie actuel.
  - Nombre de générations.
  - Unités de stress cumulées dues au froid et à la chaleur.

---

## Configuration

### Paramètres du modèle

- **Paramètres d'espèces** :
  - Seuils des stades de vie (LDT, UDT, degrés-jours).
  - Stade d'hivernage.
  - Paramètres de distribution d'émergence (moyenne, variance, forme).
- **Configuration du modèle** :
  - Jour de début de l'année.
  - Jours d'échantillonnage pour la sortie.
  - Paramètres d'exclusion du stress climatique.

### Paramètres de cohorte

- Nombre de cohortes (`numberOfCohorts`).
- Pourcentage de la population à modéliser (`cohortPerc`).

---

## Organisation

```mermaid
classDiagram
    class DDRPModel {
        +List~string~ LocationIds
        +CohortData ModelCohortData
        +SpeciesParameters SpeciesParams
        +AddClimateData(locationId, date, tMax, tMin)
        +AddLocation(locationId)
        +ExportResultsToCSV(filePath)
        +GetLocationResults(locationId, cohort) LocationState
        +GetLocationResults(locationId) LocationState
        +RunModelForCohort(cohort, cohortStageDD)
    }
    class CohortData {
        +int NumCohorts
        +List~double~ Means
        +List~double~ Weights
    }
    class DailyResult {
        +DateOnly Date
        +double TMax
        +double TMin
        +double DdAccum
        +double DdTotal
        +int LifeStage
        +int NumGen
        +double ColdStress
        +double HeatStress
    }
    class LocationState {
        +double DdAccum
        +double DdTotal
        +int Lifestage
        +int NumGen
        +double ColdUnitsCum
        +double HeatUnitsCum
        +int ColdExcl
        +int HeatExcl
        +int AllExcl
        +List~DailyResult~ DailyResults
    }
    class SpeciesParameters {
        +double EggLDT
        +double EggUDT
        +double LarvaeLDT
        +double LarvaeUDT
        +double PupaeLDT
        +double PupaeUDT
        +double AdultLDT
        +double AdultUDT
        +double EggDD
        +double LarvaeDD
        +double PupDD
        +double AdultDD
        +bool ObligateDiapause
        +string OverwinteringStage
        +List~string~ StageOrder
    }
    class ClimateData {
        +Dictionary~DateOnly, DailyWeather~ WeatherRecords
        +AddDailyData(date, tMax, tMin)
    }
    class SpeciesParameterService {
        +static LoadParameters(pest) SpeciesParameters
    }

    DDRPModel --> CohortData : utilise
    DDRPModel --> LocationState : gère
    DDRPModel --> ClimateData : stocke
    DDRPModel --> SpeciesParameters : configure
    DDRPModel --> SpeciesParameterService : charge
    LocationState --> DailyResult : contient
    ClimateData --> DailyWeather : contient
```

## Utilisation

### 1. Initialiser et configurer le modèle

```csharp
// Initialiser le modèle avec une espèce de ravageur spécifique, un nombre de cohortes et un pourcentage de population
var model = new DDRPModel(DDRPModel.PestSpecies.TutaAbsoluta, numberOfCohorts: 7, cohortPerc: 0.95);

// Ou utiliser le DDRPModelService pour une approche simplifiée
var ddrpModelService = new DDRPModelService();
var model = ddrpModelService.InitializeAndRunDDRPModel(
    groupedSafranData,    // Dictionary<string, List<DataRecord>> contenant des données météorologiques
    DDRPModel.PestSpecies.TutaAbsoluta,
    numberOfCohorts: 7,
    cohortPerc: 0.95
);
```

### 2. Ajouter des emplacements et des données climatiques

```csharp
// Ajouter des emplacements au modèle
model.AddLocation("emplacement1");

// Ajouter des données météorologiques quotidiennes pour chaque emplacement
model.AddClimateData(
    "emplacement1",
    new DateOnly(2023, 5, 1),
    tMax: 25.5,  // Température maximale en °C
    tMin: 15.2   // Température minimale en °C
);
```

### 3. Exécuter le modèle et récupérer les résultats

```csharp
// Exécuter le modèle pour toutes les cohortes
for (int cohort = 0; cohort < model.ModelCohortData.NumCohorts; cohort++)
{
    model.RunModelForCohort(cohort, cohortStageDD); // cohortStageDD est un tableau de degrés-jours pour chaque stade
}

// Obtenir les résultats pour un emplacement spécifique (combinés sur toutes les cohortes)
var locationResults = model.GetLocationResults("emplacement1");
Console.WriteLine($"Degrés-jours totaux : {locationResults.DdTotal}");
Console.WriteLine($"Nombre de générations : {locationResults.NumGen}");
Console.WriteLine($"Stade de vie actuel : {locationResults.Lifestage}");

// Ou obtenir les résultats pour une cohorte spécifique
var cohortResults = model.GetLocationResults("emplacement1", cohort: 0);

// Combiner les résultats de toutes les cohortes
var combinedResults = DDRPModelService.CombineCohortResults(model);

// Exporter les résultats en CSV
model.ExportResultsToCSV("resultats_ddrp.csv");
```

### 4. Exemple complet avec traitement des données météorologiques

```csharp
// Lire et traiter les données météorologiques
var safranData = ReadSafranCsvData("donnees_climatiques.csv", conversionLambertData);

// Regrouper par GeoHash pour le regroupement spatial
var groupedSafranData = safranData
    .GroupBy(record => record.GeoHash)
    .ToDictionary(group => group.Key, group => group.ToList());

// Initialiser et exécuter le modèle
var model = InitializeAndRunDDRPModel(groupedSafranData, numberOfCohorts: 7, cohortPerc: 0.95);

// Analyser les résultats
foreach (var locationId in model.LocationIds)
{
    var result = model.GetLocationResults(locationId);
    Console.WriteLine($"Emplacement {locationId} : {result.NumGen} générations, Stade de vie : {result.Lifestage}");
}
```
