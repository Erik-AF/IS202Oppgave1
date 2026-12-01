using _202Oppgave.Models.Entities;
namespace _202Oppgave.DataAccess.Repositories
{
    public interface INeedRepository
    {
        Task AddAsync(Need need);
        Task<List<Need>> GetAllAsync();
        Task<List<Need>> GetByUserIdAsync(string userId);
        Task<List<Need>> GetForAllocationAsync(bool requireOwner);
        Task<Need?> GetByIdAsync(int id);
        Task UpdateAsync(Need need);
        /// Sletter behovet og tilhørende allokeringer. Frigjør ressurser uten allokeringer til andre behov.
        Task DeleteAsync(int id);
    }
}
