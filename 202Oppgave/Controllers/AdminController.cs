using _202Oppgave.DataAccess;
using Microsoft.EntityFrameworkCore;
using _202Oppgave.DataAccess.Repositories;
using _202Oppgave.Models.Authorization;
using _202Oppgave.Models.Entities;
using _202Oppgave.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace _202Oppgave.Controllers;

[Authorize(Roles = RoleNames.Admin)]
public class AdminController(
    ApplicationDbContext database,
    INeedRepository needRepository,
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(string? tabell)
    {
        var needs = await needRepository.GetAllAsync();
        var model = new AdminIndexViewModel
        {
            SelectedTable = tabell switch
            {
                "brukere" => "brukere",
                "ressurser" => "ressurser",
                _ => "behov"
            },
            Needs = needs
                .OrderByDescending(need => need.Priority == NeedPriority.Akutt)
                .ThenBy(need => need.Deadline == default ? DateTime.MaxValue : need.Deadline)
                .ThenByDescending(need => need.CreatedAt)
                .ToList()
        };

        var cancellationToken = HttpContext.RequestAborted;
        if (model.SelectedTable == "brukere")
        {
            model.Users = await database.Users
                .OrderBy(user => user.FullName)
                .ThenBy(user => user.Email)
                .Select(user => new AdminUserRow { FullName = user.FullName, Email = user.Email })
                .ToListAsync(cancellationToken);
        }

        if (model.SelectedTable == "ressurser")
        {
            model.Resources = await database.Resources
                .OrderByDescending(resource => resource.CreatedAt)
                .ThenByDescending(resource => resource.Id)
                .Select(resource => new AdminResourceRow
                {
                    Type = resource.Type,
                    CategoryName = resource.Category == null ? null : resource.Category.Name,
                    Status = resource.Status
                })
                .ToListAsync(cancellationToken);
        }

        model.UserCount = model.Users?.Count ?? await database.Users.CountAsync(cancellationToken);
        model.ResourceCount = model.Resources?.Count ?? await database.Resources.CountAsync(cancellationToken);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        var user = await userManager.GetUserAsync(User);

        if (user is null)
            return Challenge();

        return View(new ProfileViewModel
        {
            FullName = user.FullName,
            PhoneNumber = user.PhoneNumber ?? string.Empty,
            Email = user.Email ?? string.Empty
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(ProfileViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = await userManager.GetUserAsync(User);

        if (user is null)
            return Challenge();

        var email = model.Email.Trim();
        var existingUser = await userManager.FindByEmailAsync(email);

        if (existingUser is not null && existingUser.Id != user.Id)
        {
            ModelState.AddModelError(nameof(model.Email), "E-postadressen er allerede i bruk.");
            return View(model);
        }

        user.FullName = model.FullName.Trim();
        user.PhoneNumber = model.PhoneNumber.Trim();
        user.Email = email;
        user.UserName = email;

        var result = await userManager.UpdateAsync(user);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(model);
        }

        await signInManager.RefreshSignInAsync(user);
        TempData["Success"] = "Profilen din er oppdatert.";

        return RedirectToAction(nameof(Profile));
    }
}