using backendVFinale.DTOs.Pdc;
using backendVFinale.Models;

namespace backendVFinale.Mappers;

public static class PdcMapper
{
    public static PdcDto ToDto(Pdc p) => new()
    {
        PdcId       = p.PdcId,
        SecteurCode = p.SecteurCode,
        PdcProd     = p.PdcProd,
        PdcSap      = p.PdcSap,
        Uap         = p.Uap,
        Zap         = p.Zap,
        Designation = p.Designation,
        Qte         = p.Qte,
        Taux        = p.Taux,
        Objectif    = p.Objectif,
    };
}
