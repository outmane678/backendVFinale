using backendVFinale.Data;
using backendVFinale.Models;
using backendVFinale.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace backendVFinale.Repositories.Implementations;

public class DataDictionaryRepository(GmdDbContext db) : IDataDictionaryRepository
{
    public async Task<List<DataDictionary>> GetAllAsync() =>
        await db.DataDictionaries.OrderBy(d => d.PlantCode).ThenBy(d => d.Purpose).ToListAsync();

    public async Task<DataDictionary?> GetByIdAsync(int id) =>
        await db.DataDictionaries.FindAsync(id);

    public async Task<DataDictionary> CreateAsync(DataDictionary entity)
    {
        db.DataDictionaries.Add(entity);
        await db.SaveChangesAsync();
        return entity;
    }

    public async Task UpdateAsync(DataDictionary entity)
    {
        db.DataDictionaries.Update(entity);
        await db.SaveChangesAsync();
    }

    public async Task<bool> ActivateAsync(int id)
    {
        var entity = await db.DataDictionaries.FindAsync(id);
        if (entity is null) return false;
        entity.IsActive = true;
        entity.UpdatedDate = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeactivateAsync(int id)
    {
        var entity = await db.DataDictionaries.FindAsync(id);
        if (entity is null) return false;
        entity.IsActive = false;
        entity.UpdatedDate = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> ExistsAsync(int id) =>
        await db.DataDictionaries.AnyAsync(d => d.DataDictionaryID == id);
}
