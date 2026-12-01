using System.Security.Claims;
using _202Oppgave.DataAccess.Repositories;
using _202Oppgave.Models.Authorization;

namespace _202Oppgave.Services;

public class ApprovalNotifications(IAllocationRepository allocationRepository)
{
    private Task<Dictionary<int, int>>? _counts;

    /// Scoped levetid gjør at siden og profilmenyen deler ett oppslag per forespørsel.
    public Task<Dictionary<int, int>> GetCountsAsync(ClaimsPrincipal user)
    {
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (user.Identity?.IsAuthenticated != true || string.IsNullOrWhiteSpace(userId)
            || !(user.IsInRole(RoleNames.PublicActor) || user.IsInRole(RoleNames.Admin)))
            return Task.FromResult(new Dictionary<int, int>());

        return _counts ??= allocationRepository.GetPendingCountsByNeedAsync(userId);
    }
}
