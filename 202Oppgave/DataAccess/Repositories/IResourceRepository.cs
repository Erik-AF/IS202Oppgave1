using _202Oppgave.Models.Entities;

namespace _202Oppgave.DataAccess.Repositories;

public interface IResourceRepository
{

    Task AddAsync(Resource resource);

    Task UpdateAsync(Resource resource);

    /// Henter alle ressurser med kategori og eierdata.
    Task<List<Resource>> GetAllAsync();

    Task<List<Resource>> GetFilteredAsync(
        string? q,
        string? category,
        string? status,
        string? area,
        string? sort,
        bool availableOnly = false);

    Task<(List<string> Categories, List<string> Statuses, List<string> Areas)> GetFilterOptionsAsync();

    Task<List<Resource>> GetAvailableAsync(
        List<int>? resourceIds = null,
        string? userId = null,
        bool requireCoordinates = false);

    Task<bool> OwnsResourcesAsync(List<int> resourceIds, string userId);

    Task<Resource?> GetByIdAsync(int id);

    /// Henter brukerens ressurser med kategori, sortert etter synkende ID.
    Task<List<Resource>> GetByUserIdAsync(string userId);

    Task<ResourceImage?> GetImageAsync(int resourceId);

    Task SaveImageAsync(int resourceId, byte[] data, string contentType);

    /// Sletter ressursen hvis den finnes. Tilhørende allokeringer slettes av databasens slettingsregel.
    Task DeleteAsync(int id);

    Task<List<Category>> GetCategoriesAsync();
}