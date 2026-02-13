# Lignes directrices générales pour la création d’un nouveau modèle de phénologie et d’adéquation climatique

## Différencier les sources

Distinguez clairement vos sources selon leur objectif :

### Phénologie

Classez chaque source :

* **Étude en laboratoire** : Études menées dans des conditions de laboratoire contrôlées.
* **Étude de terrain** : Études d’observation menées en milieu naturel ou agricole.

### Adéquation climatique

Incluez des sources qui traitent explicitement :

* **Stress dû au froid** (températures seuils et limites de degrés-jours pour la mortalité)
* **Stress dû à la chaleur** (seuils supérieurs et limites de mortalité associées)

## Étapes pour créer le modèle

### 1. Stade d'hivernage

Déterminez le stade d'hivernage.
Cela définira l'ordre des stades dans le modèle.
Du premier individu jusqu'au pic d'émergence : cela permettra de déterminer la forme de la courbe d'émergence (Normale, LogNormale, etc.).

**Sources d'information :**

* Vérifier le résumé des sources de littérature primaires
* Rechercher les mots-clés : "hiverner", "diapause", "quiescence", "hiberner", "dormance"
* Les observations de terrain peuvent indiquer le stade et le comportement d'hivernage

### 2. Déterminer le seuil général inférieur de développement (LDT)

* Consultez plusieurs sources fiables pour identifier le seuil le plus commun.
* Visez la cohérence entre les stades pour simplifier le modèle.

### 3. Récupérer les données brutes et calculer à partir de ces données

POUR CHAQUE référence source, si disponible :

* Extraire la température brute d’origine et la durée de développement.
* Calcul correct des degrés-jours. POUR CHAQUE stade :
  * Tracer la température (**axe x**) en fonction du taux de développement (**1/jours** ; **axe y**).
  * Appliquer une régression linéaire (courbe d’ajustement affine).
  * Déterminer la température de base et le total de degrés-jours.
* Résumer toutes les informations dans un tableau.
* Après les calculs pour TOUTES les sources, utiliser le seuil général inférieur de développement pour mettre à jour les calculs et réviser le résumé pour chaque source.

**Calculs :**

* **Température de base (LDT)** : Déterminée par l’ordonnée à l’origine (**LDT = -a/B**).
* **Total de degrés-jours (DD)** : Calculé comme (**DD = 1/pente**).

### 4. Résumer les seuils et les degrés-jours dans un tableau

Indiquez clairement, pour chaque stade de développement :

* Seuils inférieurs et supérieurs de développement (°C)
* Total de degrés-jours requis
* La référence source

| Stade | Seuil inférieur (°C) | Seuil supérieur (°C) | Degrés-jours (°C) | Source |
| ----- | -------------------- | -------------------- | ----------------- | ------ |
| Œuf   | -                    | -                    | -                 | -      |
| Larve | -                    | -                    | -                 | -      |
| Nymphe| -                    | -                    | -                 | -      |
| Adulte| -                    | -                    | -                 | -      |

### 5. Identifier et retirer les valeurs aberrantes

* Mettre en évidence et indiquer clairement les valeurs aberrantes.
* Fournir une justification pour leur retrait.
* Mettre à jour le tableau récapitulatif en conséquence.

### 6. Calculer les valeurs moyennes

* Après avoir retiré les valeurs aberrantes, calculer les valeurs moyennes pour tous les paramètres.

### 7. Inclure les seuils supérieurs de développement si disponibles

* Indiquer explicitement les seuils supérieurs de développement trouvés dans les sources.
* Préciser leur impact sur le modèle.

### 8. Identifier les valeurs clés dans les données

Ces valeurs sont importantes pour un modèle polyvoltin :

* Préoviposition en degrés-jours.
* Oviposition en degrés-jours : Pour un modèle complet, l'oviposition est nécessaire pour mesurer la période de ponte.
* 50 % de l'oviposition : Cela sera utilisé pour calculer la durée d'une génération.
* Optionnel : Photopériode pour l'émergence du stade d'hivernage.
* Etc.

### 9. Déterminer le voltinisme (Monovoltin vs Multivoltin)

En fonction des degrés-jours totaux du cycle, déterminer si l'espèce est monovoltine ou multivoltine :

**Détermination du seuil :**

* **Monovoltin** : Total DD cycle > 2000 (généralement une seule génération par an possible en climat tempéré)
* **Multivoltin** : Total DD cycle < 2000 (plusieurs générations possibles dans une saison de croissance)
* **Cas limites** : 1500-2000 DD peuvent varier selon le climat local (voltinisme facultatif)

**Calcul :**

* Somme de tous les DD des stades : Total DD = DD Œuf + DD Larve + DD Nymphe + DD Adulte (+ DD Préoviposition le cas échéant)
* Considérer le stade d'hivernage s'il ajoute des exigences DD significatives

**Sources d'information :**

* Vérifier les résumés pour les mentions de "génération", "voltinisme", "univoltin", "bivoltin", "multivoltin"
* Les études de terrain rapportent souvent le nombre de générations observées par an
* La zone climatique du lieu d'étude (tropical vs tempéré) peut fournir un contexte

### 10. Déterminer le nombre de sous-stades larvaires

Examiner les enregistrements de la base de données ThermalRequirement pour identifier si des sous-stades sont définis :

**Champs de base de données à vérifier :**

* Tl1, D1, Db1 : Sous-stade larvaire 1
* Tl2, D2, Db2 : Sous-stade larvaire 2
* Tl3, D3, Db3 : Sous-stade larvaire 3
* Tl4, D4, Db4 : Sous-stade larvaire 4
* Tl5, D5, Db5 : Sous-stade larvaire 5

**Règles de décision :**

* Si seuls les champs `Lt` et `Dlt` sont remplis → Stade larvaire unique (pas de sous-stades)
* Si `Tl1`, `Tl2`, etc. sont remplis → Compter le nombre de sous-stades remplis
* Rapporter comme : "L1, L2, L3" (pour 3 sous-stades) ou "Pas de sous-stades" (stade unique)

**Sources d'information :**

* Les résumés peuvent mentionner "instar", "stade larvaire", "L1", "L2", etc.
* Les études de développement décrivent généralement le nombre d'instars

### 11. Déterminer les plantes hôtes

Extraire les informations sur les plantes hôtes à partir de plusieurs sources :

**À partir du résumé :**

* Rechercher les noms de plantes (scientifiques et communs)
* Rechercher les phrases : "plante hôte", "se nourrit de", "ravageur de", "attaque"
* Noter les noms de cultures, plantes ornementales, hôtes sauvages

**À partir des enregistrements ThermalRequirement :**

* Vérifier l'enregistrement Taxonomy lié (via TaxonomyId)
* Interroger la table HostPlantTaxonomy pour les hôtes associés
* Examiner le champ Comments pour les mentions d'hôtes

**À partir des fichiers de paramètres DDRP :**

* Vérifier le paramètre `pestof` dans les fichiers spp_params/*.params
* Ce champ liste les hôtes connus pour chaque modèle d'espèce

**Standardisation :**

* Utiliser les noms scientifiques lorsque disponibles
* Vérifier par rapport à la table HostPlant existante pour éviter les doublons
* Catégoriser par : type de culture, importance économique, distribution géographique

## Recommandations pour l'adéquation climatique

Inclure des descriptions claires si elles sont trouvées dans vos sources :

* **Stress dû au froid** : Seuils de degrés-jours pour la mortalité partielle et complète.
* **Stress dû à la chaleur** : Seuils de degrés-jours au-delà desquels la mortalité augmente significativement.

| Type de stress | Seuil (°C) | Limites de degrés-jours (Mortalité partielle) | Limites de degrés-jours (Mortalité complète) |
| -------------- | ---------- | --------------------------------------------- | -------------------------------------------- |
| Froid          | -          | -                                           | -                                            |
| Chaleur        | -          | -                                           | -                                            |

## Notes importantes

* Utilisez systématiquement les °C dans tous les calculs et présentations.
* Convertissez toute valeur en °F en °C avant l’inclusion.
* Validez régulièrement votre modèle avec des données de terrain lorsque disponibles pour garantir sa robustesse.

## Schema DDRP

```mermaid
graph TD
    subgraph Entrées
        A[Données espèces] --> B[Données de température rasters quotidiens Tmin et Tmax]
        A --> C[Cohortes et degrés-jours]
    end

    B --> D[Recadrage à la zone focale]

    subgraph "Pas de temps journalier"
        D --> E[Phénologie]
        D --> F[Aptitude climatique]

        E --> G[LDT ≤ Tmin, UDT ≥ Tmax]
        G --> H[Degrés-jours]
        H --> I[Cycle de vie : Œuf → Larve → Nymphe → Adulte → Œuf]
        I --> J[Nombre de générations]

        F --> K[Tmin < CST : Unités de stress froid CSU]
        F --> L[Tmax > HST : Unités de stress chaud HSU]
        K --> M[Exclusion par stress froid]
        L --> N[Exclusion par stress chaud]
        M --> O[Exclusion totale par stress]
        N --> O
    end

    subgraph "Traitement après le pas de temps"
        P[Génération : pondérée par cohorte]
        Q[Stade de vie : pondéré par cohorte]
        R[Cartes des événements phénologiques : moyenne et premiers événements par cohorte]
        S[Aptitude climatique : unités de stress et exclusions]
        T[Accumulation des degrés-jours : toutes les cohortes]
        U[Génération et stade : toutes les cohortes]
    end

    J --> P
    J --> Q
    J --> R
    O --> S
    H --> T
    J --> U
```
