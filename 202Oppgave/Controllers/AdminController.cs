using _202Oppgave.Services;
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
    INeedRepository needRepository,
    UserManager<ApplicationUser> userManager,
    ProfileService profileService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var needs = await needRepository.GetAllAsync();

        return View(needs
            .OrderByDescending(need => need.Priority == NeedPriority.Akutt)
            .ThenBy(need => need.Deadline == default ? DateTime.MaxValue : need.Deadline)
            .ThenByDescending(need => need.CreatedAt)
            .ToList());
    }

    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        var model = await profileService.GetAsync(User);
        if (model == null)
            return Challenge();

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(ProfileViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = await userManager.GetUserAsync(User);
        if (user == null)
            return Challenge();

        var result = await profileService.UpdateAsync(user, model);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                var field = error.Code == ProfileService.EmailAlreadyInUse
                    ? nameof(model.Email)
                    : string.Empty;
                ModelState.AddModelError(field, error.Description);
            }

            return View(model);
        }

        TempData["Success"] = "Profilen din er oppdatert.";
        return RedirectToAction(nameof(Profile));
    }
}
