namespace backendVFinale.Models.Pointage;

/// <summary>
/// Modèle interne représentant une ligne fusionnée Production + Pointage RH.
/// Utilisé pour les calculs analytiques en mémoire.
/// </summary>
public class MergedRow
{
    public string? Date            { get; set; }
    public string? Matricule       { get; set; }
    public string? Fonction        { get; set; }
    public double? Production      { get; set; }
    public string? Equipe          { get; set; }
    public string? SecteurSource   { get; set; }
    public string? ActiviteCode    { get; set; }
    public int?    SourceId        { get; set; }
    public string? UAP             { get; set; }
    public string? Nom             { get; set; }
    public string? Prenom          { get; set; }
    public string? DEPT            { get; set; }
    public string? Activite        { get; set; }

    // KPIs RH (Pointage)
    public double? PresenceReelle        { get; set; }
    public double? OvertimeHours         { get; set; }
    public double? RetardBrutMin         { get; set; }
    public double? RetardMetierMin       { get; set; }
    public bool?   IsAbsent              { get; set; }
    public double? AbsNonJustifiee       { get; set; }
    public double? DureeAbsNonJustifiee  { get; set; }
    public double? Entree1               { get; set; }
    public double? Sortie1               { get; set; }
    public double? Entree2               { get; set; }
    public double? Sortie2               { get; set; }

    // ── Nouvelles colonnes production / TRS / rebut ───────
    public double? Tfonct        { get; set; }
    public double? Tppan         { get; set; }
    public double? NbPannes      { get; set; }
    public double? NbOperateur   { get; set; }
    public double? Objectif      { get; set; }
    public double? ObjectifPdc   { get; set; }
    public double? Cadence       { get; set; }
    public string? Projet        { get; set; }
    public string? Superviseur   { get; set; }
    public double? Trs           { get; set; }
    public double? QuantiteRebut { get; set; }
    public double? TauxRebut     { get; set; }
    public double? Chafab        { get; set; }
}
