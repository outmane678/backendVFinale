using System.Text.Json.Serialization;

namespace backendVFinale.DTOs.Merged;

public class MergedDataRowDto
{
    public string? Date     { get; set; }
    public string? Matricule { get; set; }
    public string? Fonction  { get; set; }
    public double? Production { get; set; }
    public string? Equipe    { get; set; }

    [JsonPropertyName("Secteur_Source")]
    public string? SecteurSource { get; set; }

    [JsonPropertyName("UAP")]
    public string? UAP { get; set; }

    public string? Nom    { get; set; }
    public string? Prenom { get; set; }

    [JsonPropertyName("DEPT")]
    public string? DEPT { get; set; }

    public string? Activite { get; set; }

    [JsonPropertyName("Presence_Reelle")]
    public double? PresenceReelle { get; set; }

    public double? OvertimeHours { get; set; }

    [JsonPropertyName("Retard_Brut_Min")]
    public double? RetardBrutMin { get; set; }

    [JsonPropertyName("Retard_Metier_Min")]
    public double? RetardMetierMin { get; set; }

    [JsonPropertyName("Is_Absent")]
    public int? IsAbsent { get; set; }

    [JsonPropertyName("Abs_Non_Justifiee")]
    public double? AbsNonJustifiee { get; set; }

    [JsonPropertyName("Duree_Abs_Non_Justifiee")]
    public double? DureeAbsNonJustifiee { get; set; }

    [JsonPropertyName("Entree_1")]
    public double? Entree1 { get; set; }

    [JsonPropertyName("Sortie_1")]
    public double? Sortie1 { get; set; }

    [JsonPropertyName("Entree_2")]
    public double? Entree2 { get; set; }

    [JsonPropertyName("Sortie_2")]
    public double? Sortie2 { get; set; }

    // ── Nouvelles colonnes production / TRS / rebut ──────────────────
    public double? Tfonct        { get; set; }
    public double? Tppan         { get; set; }

    [JsonPropertyName("NbPannes")]
    public double? NbPannes      { get; set; }

    [JsonPropertyName("NbOperateur")]
    public double? NbOperateur   { get; set; }

    [JsonPropertyName("Objectif")]
    public double? Objectif      { get; set; }

    [JsonPropertyName("ObjectifPdc")]
    public double? ObjectifPdc   { get; set; }

    [JsonPropertyName("Cadence")]
    public double? Cadence       { get; set; }

    [JsonPropertyName("Projet")]
    public string? Projet        { get; set; }

    [JsonPropertyName("Superviseur")]
    public string? Superviseur   { get; set; }

    [JsonPropertyName("TRS")]
    public double? Trs           { get; set; }

    [JsonPropertyName("QuantiteRebut")]
    public double? QuantiteRebut { get; set; }

    [JsonPropertyName("TauxRebut")]
    public double? TauxRebut     { get; set; }

    public double? Chafab        { get; set; }

    [JsonPropertyName("Activite_Code")]
    public string? ActiviteCode  { get; set; }

    [JsonPropertyName("source_id")]
    public int? SourceId { get; set; }
}
