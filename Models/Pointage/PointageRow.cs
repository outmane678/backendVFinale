namespace backendVFinale.Models.Pointage;

/// <summary>Ligne brute lue depuis TGPSTA + TGPPER avant la fusion.</summary>
public record PointageRow
{
    public string? Nom                  { get; init; }
    public string? Prenom               { get; init; }
    public string? DEPT                 { get; init; }
    public string? Activite             { get; init; }
    public double? OvertimeHours        { get; init; }
    public double? PresenceReelle       { get; init; }
    public double? RetardBrutMin        { get; init; }
    public double? RetardMetierMin      { get; init; }
    public bool?   IsAbsent             { get; init; }
    public double? AbsNonJustifiee      { get; init; }
    public double? DureeAbsNonJustifiee { get; init; }
    public double? Entree1              { get; init; }
    public double? Sortie1              { get; init; }
    public double? Entree2              { get; init; }
    public double? Sortie2              { get; init; }
}
