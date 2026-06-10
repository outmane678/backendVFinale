using backendVFinale.Data;
using backendVFinale.Models;
using backendVFinale.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace backendVFinale.Repositories.Implementations;

public class ImportLogRepository(GmdDbContext db) : IImportLogRepository
{
    public async Task<List<ImportLog>> GetHistoryAsync(int limit) =>
        await db.ImportLogs
            .OrderByDescending(l => l.StartedAt)
            .Take(limit)
            .ToListAsync();
}
