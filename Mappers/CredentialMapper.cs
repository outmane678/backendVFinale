using backendVFinale.DTOs.Credential;
using backendVFinale.Models;

namespace backendVFinale.Mappers;

public static class CredentialMapper
{
    public static CredentialDto ToDto(Credential c) => new()
    {
        Id         = c.Id,
        User       = c.User,
        SourceId   = c.SourceId,
        SourceName = c.Source?.Name,
        Type       = c.Type,
    };

    public static Credential ToEntity(CreateCredentialDto dto) => new()
    {
        User     = dto.User,
        Password = dto.Password,
        SourceId = dto.SourceId,
        Type     = dto.Type,
    };

    public static void ApplyUpdate(Credential entity, UpdateCredentialDto dto)
    {
        if (dto.User is not null)     entity.User     = dto.User;
        if (dto.Password is not null) entity.Password = dto.Password;
        if (dto.SourceId.HasValue)    entity.SourceId = dto.SourceId.Value;
        if (dto.Type is not null)     entity.Type     = dto.Type;
    }
}
