namespace backendVFinale.DTOs.Merged;

public class MergedDataFilterDto
{
    public string? StartDate    { get; set; }
    public string? EndDate      { get; set; }
    public string? Equipe       { get; set; }
    public string? Fonction     { get; set; }
    public string? Uap          { get; set; }
    public string? Secteur      { get; set; }
    public string? Departement  { get; set; }
    public string? Superviseur  { get; set; }
    public string? Activite     { get; set; }   // code activité : ASS, EMB…
    public string? Search       { get; set; }   // recherche matricule / département
    public int     Page         { get; set; } = 1;
    public int     Limit        { get; set; } = 100;
}
