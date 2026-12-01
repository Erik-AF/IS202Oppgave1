using Microsoft.EntityFrameworkCore;
using _202Oppgave.Models.Entities;

namespace _202Oppgave.DataAccess.Repositories;

/// Lagrer ressurser gjennom EF Core og laster tilhørende kategori- og brukerdata.
public class ResourceRepository : IResourceRepository
{
    private readonly ApplicationDbContext _context;

    public ResourceRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(Resource resource)
    {
        await _context.Resources.AddAsync(resource);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Resource resource)
    {
        _context.Resources.Update(resource);
        await _context.SaveChangesAsync();
    }

    /// Include laster kategori og eier sammen med ressursene, slik at visningen har relaterte data.
    /// ToListAsync utfører spørringen. Where og Include bygger den opp før dette punktet.
    public async Task<List<Resource>> GetAllAsync()
    {
        return await _context.Resources
            .Include(r => r.Category)
            .Include(r => r.User)
            .ToListAsync();
    }

    /// Filtrene bygges før ToListAsync, slik at databasen filtrerer og sorterer før data hentes.
    public async Task<List<Resource>> GetFilteredAsync(
        string? q,
        string? category,
        string? status,
        string? area,
        string? sort,
        bool availableOnly = false)
    {
        IQueryable<Resource> query = _context.Resources
            .AsNoTracking()
            .Include(r => r.Category)
            .Include(r => r.User);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var search = q.Trim().ToLower();
            query = query.Where(r =>
                r.Type.ToLower().Contains(search) ||
                (r.Description ?? "").ToLower().Contains(search) ||
                r.Name.ToLower().Contains(search) ||
                ((r.User != null ? r.User.FullName : null) ?? r.OwnerName ?? "")
                    .ToLower().Contains(search));
        }

        if (!string.IsNullOrWhiteSpace(category))
        {
            query = query.Where(r => r.Category != null && r.Category.Name == category);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(r => r.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(area))
        {
            query = query.Where(r => r.Name == area);
        }

        if (availableOnly)
        {
            query = query.Where(r => r.Status == "Tilgjengelig");
        }

        query = sort switch
        {
            "category" => query.OrderBy(r => r.Category != null ? r.Category.Name : null),
            "area" => query.OrderBy(r => r.Name),
            _ => query.OrderByDescending(r => r.Id)
        };

        return await query.ToListAsync();
    }

    /// Henter bare unike filterverdier fra alle ressurser, uavhengig av de valgte filtrene.
    public async Task<(List<string> Categories, List<string> Statuses, List<string> Areas)> GetFilterOptionsAsync()
    {
        var categories = await _context.Resources
            .Where(r => r.Category != null && r.Category.Name != null)
            .Select(r => r.Category!.Name)
            .Distinct()
            .OrderBy(name => name)
            .ToListAsync();

        var statuses = await _context.Resources
            .Select(r => r.Status)
            .Distinct()
            .OrderBy(status => status)
            .ToListAsync();

        var areas = await _context.Resources
            .Select(r => r.Name)
            .Distinct()
            .OrderBy(area => area)
            .ToListAsync();

        return (categories, statuses, areas);
    }

    public async Task<List<Resource>> GetAvailableAsync(
        List<int>? resourceIds = null,
        string? userId = null,
        bool requireCoordinates = false)
    {
        var query = _context.Resources
            .Where(r => r.Status == "Tilgjengelig");

        if (resourceIds != null)
            query = query.Where(r => resourceIds.Contains(r.Id));

        if (userId != null)
            query = query.Where(r => r.UserId == userId);

        if (requireCoordinates)
            query = query.Where(r => r.Latitude >= -90 && r.Latitude <= 90
                && r.Longitude >= -180 && r.Longitude <= 180);

        return await query
            .Include(r => r.Category)
            .OrderByDescending(r => r.Id)
            .ToListAsync();
    }

    public async Task<bool> OwnsResourcesAsync(List<int> resourceIds, string userId)
    {
        var ids = resourceIds.Distinct().ToList();
        var count = await _context.Resources
            .CountAsync(r => ids.Contains(r.Id) && r.UserId == userId);
        return count == ids.Count;
    }

    public async Task<Resource?> GetByIdAsync(int id)
    {
        return await _context.Resources
            .Include(r => r.Category)
            .Include(r => r.User)
            .FirstOrDefaultAsync(r => r.Id == id);
    }

    public async Task<List<Resource>> GetByUserIdAsync(string userId)
    {
        return await _context.Resources
            .Include(r => r.Category)
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.Id)
            .ToListAsync();
    }

    /// AsNoTracking unngår endringssporing når bildet bare skal leses.
    public async Task<ResourceImage?> GetImageAsync(int resourceId)
    {
        return await _context.ResourceImages
            .AsNoTracking()
            .FirstOrDefaultAsync(i => i.ResourceId == resourceId);
    }

    /// Oppdaterer eksisterende bilderad fordi den unike ResourceId-indeksen tillater ett bilde per ressurs.
    public async Task SaveImageAsync(int resourceId, byte[] data, string contentType)
    {
        var image = await _context.ResourceImages
            .FirstOrDefaultAsync(i => i.ResourceId == resourceId);

        if (image == null)
        {
            image = new ResourceImage { ResourceId = resourceId };
            _context.ResourceImages.Add(image);
        }

        image.Data = data;
        image.ContentType = contentType;

        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var resource = await GetByIdAsync(id);

        if (resource != null)
        {
            _context.Resources.Remove(resource);
            await _context.SaveChangesAsync();
        }
    }

    public async Task<List<Category>> GetCategoriesAsync()
    {
        return await _context.Categories
            .OrderBy(c => c.Name)
            .ToListAsync();
    }
}