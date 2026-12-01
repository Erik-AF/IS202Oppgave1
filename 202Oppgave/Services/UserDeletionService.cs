using _202Oppgave.DataAccess;
using _202Oppgave.Models.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace _202Oppgave.Services;

public interface IUserDeletionService
{
    Task<bool> DeleteUserAsync(ApplicationUser user);
}

public class UserDeletionService : IUserDeletionService
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public UserDeletionService(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<bool> DeleteUserAsync(ApplicationUser user)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync();

        await _context.Resources
            .Where(r => r.UserId == user.Id)
            .ExecuteDeleteAsync();

        await _context.Needs
            .Where(n => n.UserId == user.Id)
            .ExecuteDeleteAsync();

        var result = await _userManager.DeleteAsync(user);

        if (!result.Succeeded)
        {
            await transaction.RollbackAsync();
            return false;
        }

        await transaction.CommitAsync();
        return true;
    }
}