using backendVFinale.DTOs.Secteur;
using backendVFinale.Models;

namespace backendVFinale.Mappers;

public static class SecteurMapper
{
    public static SecteurDto ToDto(Secteur s, int nbOf) => new()
    {
        SecteurCode    = s.SecteurCode,
        SecteurLibelle = s.SecteurLibelle,
        ActiviteCode   = s.ActiviteCode,
        Activite       = s.Activite?.ActiviteLibelle,
        NbOf           = nbOf,
    };

    public static SecteurDetailDto ToDetailDto(Secteur s, int nbOf, int nbPdc, int nbGamme, int nbSup) => new()
    {
        SecteurCode    = s.SecteurCode,
        SecteurLibelle = s.SecteurLibelle,
        ActiviteCode   = s.ActiviteCode,
        Activite       = s.Activite?.ActiviteLibelle,
        NbOf           = nbOf,
        NbPdc          = nbPdc,
        NbGamme        = nbGamme,
        NbSuperviseur  = nbSup,
    };
}
