using backendVFinale.Data;
using backendVFinale.Models;
using backendVFinale.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace backendVFinale.Repositories.Implementations;

public class CredentialRepository(GmdDbContext db) : ICredentialRepository
{
    public async Task<List<Credential>> GetAllAsync() =>
        await db.Credentials.Include(c => c.Source).OrderBy(c => c.Id).ToListAsync();

    public async Task<List<Credential>> GetBySourceIdAsync(int sourceId) =>
        await db.Credentials.Include(c => c.Source)
            .Where(c => c.SourceId == sourceId)
            .OrderBy(c => c.Id)
            .ToListAsync();

    public async Task<Credential?> GetByIdAsync(int id) =>
        await db.Credentials.Include(c => c.Source).FirstOrDefaultAsync(c => c.Id == id);

    public async Task<Credential> CreateAsync(Credential credential)
    {
        db.Credentials.Add(credential);
        await db.SaveChangesAsync();
        return await db.Credentials.Include(c => c.Source).FirstAsync(c => c.Id == credential.Id);
    }

    public async Task UpdateAsync(Credential credential)
    {
        db.Credentials.Update(credential);
        await db.SaveChangesAsync();
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var entity = await db.Credentials.FindAsync(id);
        if (entity is null) return false;
        db.Credentials.Remove(entity);
        await db.SaveChangesAsync();
        return true;
    }
}
