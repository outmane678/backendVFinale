using backendVFinale.DTOs.Gamme;
using backendVFinale.Models;

namespace backendVFinale.Mappers;

public static class GammeMapper
{
    public static GammeDto ToDto(Gamme g) => new()
    {
        GammeId      = g.GammeId,
        SecteurCode  = g.SecteurCode,
        IdGamme      = g.IdGamme,
        Projet       = g.Projet,
        ArticleIntra1 = g.ArticleIntra1,
        Op           = g.Op,
        Categorie    = g.Categorie,
        Uap          = g.Uap,
        Zap          = g.Zap,
        Cadence      = g.Cadence,
    };
}
