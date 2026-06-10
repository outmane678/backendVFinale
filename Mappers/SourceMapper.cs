using backendVFinale.DTOs.Source;
using backendVFinale.Models;

namespace backendVFinale.Mappers;

public static class SourceMapper
{
    public static SourceDto ToDto(Source s) => new()
    {
        SourceId         = s.SourceId,
        Name             = s.Name,
        Propos           = s.Propos,
        Path             = s.Path,
        Description      = s.Description,
        Archived         = s.Archived,
        SiteId           = s.SiteId,
        SecteurCode      = s.SecteurCode,
        ActiviteCode     = s.ActiviteCode,
        CredentialsCount = s.Credentials?.Count ?? 0,
    };

    public static Source ToEntity(CreateSourceDto dto) => new()
    {
        Name        = dto.Name,
        Propos      = dto.Propos,
        Path        = dto.Path,
        Description = dto.Description,
        Archived    = dto.Archived,
        SiteId      = dto.SiteId,
        SecteurCode = string.IsNullOrEmpty(dto.SecteurCode) ? null : dto.SecteurCode.ToUpper(),
        ActiviteCode = string.IsNullOrEmpty(dto.ActiviteCode) ? null : dto.ActiviteCode.ToUpper(),
    };

    public static void ApplyUpdate(Source entity, UpdateSourceDto dto)
    {
        if (dto.Name is not null)        entity.Name        = dto.Name;
        if (dto.Propos is not null)      entity.Propos      = dto.Propos;
        if (dto.Path is not null)        entity.Path        = dto.Path;
        if (dto.Description is not null) entity.Description = dto.Description;
        if (dto.Archived.HasValue)       entity.Archived    = dto.Archived.Value;
        if (dto.SiteId.HasValue)         entity.SiteId      = dto.SiteId.Value;
        entity.SecteurCode  = string.IsNullOrEmpty(dto.SecteurCode)  ? null : dto.SecteurCode.ToUpper();
        entity.ActiviteCode = string.IsNullOrEmpty(dto.ActiviteCode) ? null : dto.ActiviteCode.ToUpper();
    }
}
