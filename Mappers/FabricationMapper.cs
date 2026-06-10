using backendVFinale.DTOs.Fabrication;
using backendVFinale.Models;

namespace backendVFinale.Mappers;

public static class FabricationMapper
{
    public static FabricationListDto ToListDto(Fabrication f) => new()
    {
        FabricationId = f.FabricationId,
        SecteurCode   = f.SecteurCode,
        DateCpt       = f.DateCpt,
        NumOf         = f.NumOf,
        Periode       = f.Periode,
        Equipe        = f.Equipe,
        Pdc           = f.PdcNav?.PdcProd,
        Gamme         = f.GammeNav?.IdGamme,
        Superviseur   = f.SuperviseurNav?.NomPrenom,
        Tfonct        = f.Tfonct,
        Tdnet         = f.Tdnet,
        NbRegleur     = f.NbRegleur,
        NbOperateur   = f.NbOperateur,
    };

    public static FabricationListResponseDto ToListResponse(
        List<FabricationListDto> items, int total, FabricationFilterDto filter) => new()
    {
        Total    = total,
        Page     = filter.Page,
        PageSize = filter.PageSize,
        Items    = items,
    };

    public static FabricationStatsDto ToStatsDto(
        string secteur, int nbOf, double? totalTfonct, double? totalTdnet, double? avgOp) => new()
    {
        Secteur      = secteur,
        NbOf         = nbOf,
        TotalTfonct  = totalTfonct,
        TotalTdnet   = totalTdnet,
        AvgOperateur = avgOp,
    };
}
