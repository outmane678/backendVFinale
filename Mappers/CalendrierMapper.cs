using backendVFinale.DTOs.Calendrier;
using backendVFinale.Models;

namespace backendVFinale.Mappers;

public static class CalendrierMapper
{
    public static CalendrierDto ToDto(Calendrier c) => new()
    {
        DateCalendrier = c.DateCalendrier,
        JourSemaine   = c.JourSemaine,
        TypeJour      = c.TypeJour,
        Semaine       = c.Semaine,
        Mois          = c.Mois,
        Trimestre     = c.Trimestre,
        Annee         = c.Annee,
    };
}
