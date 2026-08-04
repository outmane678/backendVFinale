using backendVFinale.DTOs;
using backendVFinale.Models;

namespace backendVFinale.Mappers;

public static class DataDictionaryMapper
{
    public static DataDictionaryDto ToDto(DataDictionary d) => new()
    {
        DataDictionaryID = d.DataDictionaryID,
        EntryDate        = d.EntryDate,
        EntryBy          = d.EntryBy,
        PlantCode        = d.PlantCode,
        Purpose          = d.Purpose,
        SourceSystem     = d.SourceSystem,
        SourceValue      = d.SourceValue,
        DepartmentName   = d.DepartmentName,
        IsActive         = d.IsActive,
        Notes            = d.Notes,
        UpdatedDate      = d.UpdatedDate,
    };

    public static DataDictionary ToEntity(CreateDataDictionaryDto dto) => new()
    {
        EntryDate      = dto.EntryDate,
        EntryBy        = dto.EntryBy,
        PlantCode      = dto.PlantCode,
        Purpose        = dto.Purpose,
        SourceSystem   = dto.SourceSystem,
        SourceValue    = dto.SourceValue,
        DepartmentName = dto.DepartmentName,
        IsActive       = dto.IsActive,
        Notes          = dto.Notes,
    };

    public static void ApplyUpdate(DataDictionary entity, UpdateDataDictionaryDto dto)
    {
        if (dto.EntryDate.HasValue)      entity.EntryDate      = dto.EntryDate.Value;
        if (dto.EntryBy is not null)     entity.EntryBy        = dto.EntryBy;
        if (dto.PlantCode is not null)   entity.PlantCode      = dto.PlantCode;
        if (dto.Purpose is not null)     entity.Purpose        = dto.Purpose;
        if (dto.SourceSystem is not null) entity.SourceSystem  = dto.SourceSystem;
        if (dto.SourceValue is not null) entity.SourceValue    = dto.SourceValue;
        if (dto.DepartmentName is not null) entity.DepartmentName = dto.DepartmentName;
        if (dto.IsActive.HasValue)       entity.IsActive       = dto.IsActive.Value;
        if (dto.Notes is not null)       entity.Notes          = dto.Notes;
        entity.UpdatedDate = DateTime.UtcNow;
    }
}
