namespace backendVFinale.DTOs.Calendrier;

public class CalendrierDto
{
    public DateOnly DateCalendrier { get; set; }
    public string?  JourSemaine   { get; set; }
    public string?  TypeJour      { get; set; }
    public string?  Semaine       { get; set; }
    public string?  Mois          { get; set; }
    public string?  Trimestre     { get; set; }
    public string?  Annee         { get; set; }
}

public class CalendrierFilterDto
{
    public string? Mois     { get; set; }
    public string? TypeJour { get; set; }
}
