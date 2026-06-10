namespace backendVFinale.Models.Production;

/// <summary>Ligne brute lue depuis FACT_FABRICATION + FACT_FAB_MOD avant la fusion.</summary>
public record ProductionRow(
    string  Matricule,
    string  Date,
    string  Fonction,
    double  Production,
    string  Equipe,
    string  SecteurSource,
    string? ActiviteCode,
    int?    SourceId,
    string? UAP,
    // ── Nouvelles colonnes production ─────────────────────
    double? Tfonct,
    double? Tppan,
    double? NbPannes,
    double? NbOperateur,
    double? Objectif,
    double? ObjectifPdc,
    double? Cadence,
    string? Projet,
    string? Superviseur,
    double? Trs,
    double? QuantiteRebut,
    double? TauxRebut,
    double? Chafab
);
