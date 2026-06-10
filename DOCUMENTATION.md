# Documentation Backend — GMD_PROJECT

## Table des matières

1. [Vue d'ensemble](#1-vue-densemble)
2. [Architecture](#2-architecture)
3. [Schéma de base de données](#3-schéma-de-base-de-données)
4. [Pipeline d'import Access → SQL Server](#4-pipeline-dimport-access--sql-server)
5. [API REST — Endpoints](#5-api-rest--endpoints)
6. [Configuration](#6-configuration)
7. [Démarrage rapide](#7-démarrage-rapide)

---

## 1. Vue d'ensemble

Le backend **GMD_PROJECT** est une API ASP.NET Core 9 qui :

- **Importe automatiquement** les données depuis des fichiers Access (`.accdb`) vers SQL Server toutes les 24h
- **Expose une API REST** pour consulter les données du schéma en étoile
- **Suit la progression** des imports en temps réel et garde un historique

**Technologies :** ASP.NET Core 9 · Entity Framework Core 9 · OleDb (lecture Access) · SqlBulkCopy · Swagger

---

## 2. Architecture

```
backendVFinale/
├── Program.cs                  # Point d'entrée, configuration des services
├── appsettings.json            # Connexions DB, config scheduler
├── Controllers/
│   ├── ImportController.cs     # Gestion des imports (lancer, status, historique)
│   ├── FabricationController.cs
│   ├── SecteursController.cs
│   ├── CalendrierController.cs
│   ├── PdcController.cs
│   └── GammeController.cs
├── Services/
│   ├── AccessImportService.cs  # Lecture Access + écriture SQL Server (bulk)
│   └── ImportSchedulerService.cs # BackgroundService — déclenche l'import à 2h00
├── Data/
│   └── GmdDbContext.cs         # EF Core DbContext (mapping tables ↔ modèles)
├── Models/                     # Entités C# (une par table)
└── Scripts/
    ├── create-test-db.sql      # Crée la base GMD_PROJECT_TEST
    └── patch-test-db.sql       # Met à jour une base existante
```

### Flux de données

```
Fichiers .accdb (Access)
        │
        ▼  (OleDb — lecture)
AccessImportService
        │
        ▼  (SqlBulkCopy — écriture en masse)
SQL Server GMD_PROJECT (ou GMD_PROJECT_TEST)
   ├── DIM_ACTIVITE
   ├── DIM_SECTEUR
   ├── DIM_CALENDRIER
   ├── DIM_PDC
   ├── DIM_GAMME
   ├── DIM_SUPERVISEUR
   ├── FACT_FABRICATION
   ├── FACT_FAB_REFERENCE
   ├── FACT_FAB_REBUT
   ├── FACT_FAB_MOD
   └── IMPORT_LOG
```

---

## 3. Schéma de base de données

### Tables de dimension (DIM_*)

| Table | Clé primaire | Description |
|-------|-------------|-------------|
| `DIM_ACTIVITE` | `Activite_Code` (ASS / EMB) | 2 activités : Assemblage, Emballage |
| `DIM_SECTEUR` | `Secteur_Code` (PLT, PSE…) | Secteurs de production (9 secteurs) |
| `DIM_CALENDRIER` | `Date_Calendrier` | Calendrier de production |
| `DIM_PDC` | `PDC_ID` | Plan De Charge par secteur |
| `DIM_GAMME` | `Gamme_ID` | Gammes de fabrication |
| `DIM_SUPERVISEUR` | `Superviseur_ID` | Superviseurs par secteur |

### Tables de faits (FACT_*)

| Table | Clé primaire | Description |
|-------|-------------|-------------|
| `FACT_FABRICATION` | `Fabrication_ID` | Ordres de fabrication (OF) — table centrale |
| `FACT_FAB_REFERENCE` | `Reference_ID` | Références produites par OF (Ref1..Ref5) |
| `FACT_FAB_REBUT` | `Rebut_ID` | Rebuts par OF et par référence (RE01_1..RE12_5) |
| `FACT_FAB_MOD` | `Mod_ID` | Main d'œuvre directe (MOD) par OF |

### Table de suivi

| Table | Description |
|-------|-------------|
| `IMPORT_LOG` | Historique de chaque exécution d'import |

### Secteurs disponibles

| Code | Libellé | Activité |
|------|---------|---------|
| PLT | Platinage | ASS |
| PSE | Presse | ASS |
| PRP | Préparation | ASS |
| MAN | Manuel | ASS |
| MAG | Magasin | ASS |
| EZ1 | EZ1 | ASS |
| AUT | Automatique | EMB |
| REP | Reprise | EMB |
| LAZ | Laser | EMB |

---

## 4. Pipeline d'import Access → SQL Server

### Déclenchement

L'import se déclenche de deux façons :

1. **Automatique** : tous les jours à **2h00** via `ImportSchedulerService` (BackgroundService)
2. **Manuel** : via l'endpoint `POST /api/Import` depuis Swagger

### Fichiers Access attendus

Les fichiers `.accdb` doivent être dans le dossier configuré (`AccessFolder`). Nommage attendu :

```
DATA_SECTEUR_ASS01_PLT_2026_V0.accdb
DATA_SECTEUR_ASS02_PSE_2026_V0.accdb
...
DATA_SECTEUR_EMB01_AUTO_2026_V0.accdb
```

### Tables lues dans chaque fichier Access

| Table Access | → SQL Server | Description |
|-------------|-------------|-------------|
| `T00_PDC` | `DIM_PDC` | Plan de charge |
| `T00_SUPERVISEUR` | `DIM_SUPERVISEUR` | Superviseurs (colonne : `Nom prenom`) |
| `IMPORT_GAMME` | `DIM_GAMME` | Gammes |
| `T01_FAB` | `FACT_FABRICATION` + `FACT_FAB_REFERENCE` + `FACT_FAB_REBUT` | OFs, références, rebuts |
| `T02_FAB_MOD` | `FACT_FAB_MOD` | Main d'œuvre directe |

### Ordre d'exécution par secteur

```
1. DIM_PDC          ← T00_PDC
2. DIM_SUPERVISEUR  ← T00_SUPERVISEUR
3. DIM_GAMME        ← IMPORT_GAMME
4. Chargement FK en mémoire (pdcMap, gammeMap, supMap)
5. FACT_FABRICATION ← T01_FAB  (SqlBulkCopy, résolution FK in-memory)
6. FACT_FAB_REFERENCE ← T01_FAB (unpivot Ref1..Ref5 / Qte1..Qte5)
7. FACT_FAB_REBUT   ← T01_FAB  (unpivot RE01_1..RE12_5)
8. FACT_FAB_MOD     ← T02_FAB_MOD
```

### Colonnes de rebut dans Access

Les rebuts sont encodés dans 60 colonnes de `T01_FAB` :
- Format : `RE{XX}_{Y}` avec `XX` = type de rebut (01 à 12), `Y` = numéro de référence (1 à 5)
- Exemple : `RE03_2` = rebut de type 3 pour la référence 2

### Journalisation des imports

Chaque import (automatique ou manuel) est enregistré dans `IMPORT_LOG` avec :
- Durée, statut (`success` / `partial` / `error`), nombre de lignes insérées
- Le log est écrit dans la **même base** que les données (test ou production)

---

## 5. API REST — Endpoints

### Import

| Méthode | URL | Description |
|---------|-----|-------------|
| `POST` | `/api/Import` | Lancer un import immédiat |
| `GET` | `/api/Import/status` | Progression en temps réel |
| `GET` | `/api/Import/history` | Historique des imports passés |
| `GET` | `/api/Import/next` | Prochain import automatique planifié |

#### POST /api/Import
```json
// Corps optionnel :
{
  "folder": "C:\\Users\\o.elkairi\\Downloads",
  "sector": null
}
```
Réponse `202` :
```json
{ "success": true, "message": "Pipeline lance (import + transform)", "folder": "..." }
```

#### GET /api/Import/status
```json
{
  "running": true,
  "status": "running",
  "currentSector": "PSE",
  "currentTable": "FACT_FABRICATION",
  "sectorsDone": 1,
  "sectorsTotal": 3,
  "totalRows": 4500,
  "startedAt": "2026-06-03T12:00:00Z",
  "finishedAt": null,
  "lastError": null
}
```

#### GET /api/Import/history?limit=20
```json
{
  "total": 5,
  "logs": [
    {
      "id": 3,
      "startedAt": "2026-06-03T01:00:00Z",
      "durationFormatted": "45s",
      "status": "success",
      "sectorsProcessed": 3,
      "totalRowsInserted": 12847,
      "trigger": "scheduler"
    }
  ]
}
```

#### GET /api/Import/next
```json
{
  "enabled": true,
  "nextRun": "2026-06-04T02:00:00",
  "inHours": 13.5,
  "folder": "C:\\Users\\o.elkairi\\Downloads"
}
```

---

### Données

#### Fabrication — `GET /api/Fabrication`

| Paramètre | Type | Description |
|-----------|------|-------------|
| `secteur` | string | Filtrer par code secteur (ex: `PSE`) |
| `activite` | string | Filtrer par activité (`ASS` ou `EMB`) |
| `dateFrom` | date | Date de début (format `YYYY-MM-DD`) |
| `dateTo` | date | Date de fin |
| `page` | int | Page (défaut: 1) |
| `pageSize` | int | Taille page (défaut: 50) |

**GET /api/Fabrication/{id}** — Détail complet d'un OF avec références, rebuts et MOD

**GET /api/Fabrication/stats** — Statistiques agrégées par secteur

#### Autres endpoints

| Endpoint | Description |
|----------|-------------|
| `GET /api/Secteurs` | Liste des secteurs avec leur activité |
| `GET /api/Calendrier` | Données du calendrier |
| `GET /api/Pdc?secteur=PSE` | Plans de charge par secteur |
| `GET /api/Gamme?secteur=PSE` | Gammes par secteur |
| `GET /health` | Vérification que le serveur est actif |

---

## 6. Configuration

Fichier `appsettings.json` :

```json
{
  "ConnectionStrings": {
    "GmdProject": "Server=...;Database=GMD_PROJECT;...",
    "GmdTest":    "Server=...;Database=GMD_PROJECT_TEST;..."
  },
  "ImportScheduler": {
    "Enabled":      true,
    "RunAtHour":    2,
    "IntervalHours": 24,
    "AccessFolder": "C:\\Users\\o.elkairi\\Downloads",
    "UseTestDb":    true
  }
}
```

| Paramètre | Description |
|-----------|-------------|
| `Enabled` | Active/désactive le scheduler automatique |
| `RunAtHour` | Heure de déclenchement (2 = 2h00 du matin) |
| `AccessFolder` | Dossier contenant les fichiers `.accdb` |
| `UseTestDb` | `true` → import dans `GMD_PROJECT_TEST`, `false` → `GMD_PROJECT` |

---

## 7. Démarrage rapide

### Prérequis

- .NET 9 SDK
- SQL Server avec les bases `GMD_PROJECT` et/ou `GMD_PROJECT_TEST`
- Microsoft Access Database Engine (pour lire les `.accdb`)
- Fichiers Access dans le dossier configuré

### Créer la base de test

```sql
-- Exécuter dans SQL Server Management Studio :
-- Scripts/create-test-db.sql
```

### Lancer le serveur

```powershell
cd backendVFinale
dotnet run
```

Le serveur démarre sur `http://localhost:5185`.  
Swagger disponible sur `http://localhost:5185/swagger`.

### Tester un import via Swagger

1. Ouvrir `http://localhost:5185/swagger`
2. `POST /api/Import` → Execute (laisser le corps vide ou spécifier un `folder`)
3. `GET /api/Import/status` → Suivre la progression
4. `GET /api/Import/history` → Voir le résultat final
