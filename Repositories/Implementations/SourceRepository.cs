using backendVFinale.Data;
using backendVFinale.Models;
using backendVFinale.Repositories.Interfaces;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;

namespace backendVFinale.Repositories.Implementations;

public class SourceRepository(GmdDbContext db) : ISourceRepository
{
    public async Task<List<Source>> GetAllAsync(bool includeArchived = false)
    {
        var query = db.Sources.Include(s => s.Credentials).AsQueryable();
        if (!includeArchived)
            query = query.Where(s => !s.Archived);
        return await query.OrderBy(s => s.Name).ToListAsync();
    }

    public async Task<Source?> GetByIdAsync(int id) =>
        await db.Sources.Include(s => s.Credentials).FirstOrDefaultAsync(s => s.SourceId == id);

    public async Task<Source> CreateAsync(Source source)
    {
        db.Sources.Add(source);
        await db.SaveChangesAsync();
        return source;
    }

    public async Task UpdateAsync(Source source)
    {
        db.Sources.Update(source);
        await db.SaveChangesAsync();
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var entity = await db.Sources.FindAsync(id);
        if (entity is null) return false;

        // Derive sector codes from the source path (e.g. DATA_SECTEUR_ASS01_PLT_2026_V0 → "PLT")
        var sectorCodes = new List<string>();
        if (!string.IsNullOrWhiteSpace(entity.Path))
        {
            var baseName = Path.GetFileNameWithoutExtension(entity.Path.Trim().Trim('"'));
            var m = Regex.Match(baseName,
                @"^DATA_SECTEUR_(?<type>[A-Z]{3})(?<num>\d{2})_(?<code>[A-Z0-9]+)_\d{4}_V\d+$",
                RegexOptions.IgnoreCase);
            if (m.Success && m.Groups["num"].Value != "00")
                sectorCodes.Add(m.Groups["code"].Value.ToUpper());
        }

        // 1. Enfants de FACT_FABRICATION (FK constraints)
        //    — by source_id (new data) AND by sector code (legacy data without source_id)
        await db.Database.ExecuteSqlRawAsync(
            "DELETE FROM FACT_FAB_MOD WHERE Fabrication_ID IN (SELECT Fabrication_ID FROM FACT_FABRICATION WHERE source_id = {0})", id);
        await db.Database.ExecuteSqlRawAsync(
            "DELETE FROM FACT_FAB_REBUT WHERE Fabrication_ID IN (SELECT Fabrication_ID FROM FACT_FABRICATION WHERE source_id = {0})", id);
        await db.Database.ExecuteSqlRawAsync(
            "DELETE FROM FACT_FAB_REFERENCE WHERE Fabrication_ID IN (SELECT Fabrication_ID FROM FACT_FABRICATION WHERE source_id = {0})", id);

        foreach (var sectorCode in sectorCodes)
        {
            await db.Database.ExecuteSqlRawAsync(
                "DELETE FROM FACT_FAB_MOD WHERE Fabrication_ID IN (SELECT Fabrication_ID FROM FACT_FABRICATION WHERE source_id IS NULL AND Secteur_Code = {0})", sectorCode);
            await db.Database.ExecuteSqlRawAsync(
                "DELETE FROM FACT_FAB_REBUT WHERE Fabrication_ID IN (SELECT Fabrication_ID FROM FACT_FABRICATION WHERE source_id IS NULL AND Secteur_Code = {0})", sectorCode);
            await db.Database.ExecuteSqlRawAsync(
                "DELETE FROM FACT_FAB_REFERENCE WHERE Fabrication_ID IN (SELECT Fabrication_ID FROM FACT_FABRICATION WHERE source_id IS NULL AND Secteur_Code = {0})", sectorCode);
            await db.Database.ExecuteSqlRawAsync(
                "DELETE FROM FACT_FAB_MOD WHERE Secteur_Code = {0}", sectorCode);
        }

        // 2. FACT_FABRICATION — by source_id + by sector code for legacy
        await db.Database.ExecuteSqlRawAsync(
            "DELETE FROM FACT_FABRICATION WHERE source_id = {0}", id);
        foreach (var sectorCode in sectorCodes)
        {
            await db.Database.ExecuteSqlRawAsync(
                "DELETE FROM FACT_FABRICATION WHERE source_id IS NULL AND Secteur_Code = {0}", sectorCode);
        }

        // 3. Snapshot
        await db.Database.ExecuteSqlRawAsync(
            "DELETE FROM MergedDataSnapshot WHERE source_id = {0}", id);

        // 4. DIM tables (delete by sector code — covers both new and legacy data)
        if (sectorCodes.Count > 0)
        {
            foreach (var sectorCode in sectorCodes)
            {
                await db.Database.ExecuteSqlRawAsync("DELETE FROM DIM_PDC         WHERE Secteur_Code = {0}", sectorCode);
                await db.Database.ExecuteSqlRawAsync("DELETE FROM DIM_GAMME        WHERE Secteur_Code = {0}", sectorCode);
                await db.Database.ExecuteSqlRawAsync("DELETE FROM DIM_SUPERVISEUR  WHERE Secteur_Code = {0}", sectorCode);
                await db.Database.ExecuteSqlRawAsync("DELETE FROM DIM_SECTEUR      WHERE Secteur_Code = {0}", sectorCode);
            }
        }
        else
        {
            // Fallback: source_id-based deletes for tables that have the column
            await db.Database.ExecuteSqlRawAsync(
                "IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('DIM_PDC') AND name = 'source_id') " +
                "    DELETE FROM DIM_PDC WHERE source_id = {0}", id);
            await db.Database.ExecuteSqlRawAsync(
                "IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('DIM_GAMME') AND name = 'source_id') " +
                "    DELETE FROM DIM_GAMME WHERE source_id = {0}", id);
            await db.Database.ExecuteSqlRawAsync(
                "IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('DIM_SUPERVISEUR') AND name = 'source_id') " +
                "    DELETE FROM DIM_SUPERVISEUR WHERE source_id = {0}", id);
            await db.Database.ExecuteSqlRawAsync(
                "IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('DIM_SECTEUR') AND name = 'source_id') " +
                "    DELETE FROM DIM_SECTEUR WHERE source_id = {0}", id);
        }

        // 5. Calendrier (DIM_CALENDRIER is shared across sources — skip unless source_id column present)
        await db.Database.ExecuteSqlRawAsync(
            "IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('DIM_CALENDRIER') AND name = 'source_id') " +
            "    DELETE FROM DIM_CALENDRIER WHERE source_id = {0}", id);

        db.Sources.Remove(entity);
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> ArchiveAsync(int id)
    {
        var entity = await db.Sources.FindAsync(id);
        if (entity is null) return false;
        entity.Archived = true;
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> ExistsAsync(int id) =>
        await db.Sources.AnyAsync(s => s.SourceId == id);
}
