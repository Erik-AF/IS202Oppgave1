using _202Oppgave.DataAccess.Repositories;
using _202Oppgave.Models.Authorization;
using _202Oppgave.Models.Entities;
using _202Oppgave.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using _202Oppgave.Services;

namespace _202Oppgave.Controllers;

[Authorize(Roles = RoleNames.Admin)]
public class AdminController(
    INeedRepository needRepository,
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager) : Controller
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
    
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteUser(
        string id,
        [FromServices] IUserDeletionService userDeletion)
    {
        var user = await userManager.FindByIdAsync(id);

        if (user is null)
            return NotFound();

        if (user.Id == userManager.GetUserId(User))
        {
            TempData["AdminMessage"] = "Du kan ikke slette din egen konto her. Bruk Profil og innstillinger.";
            return RedirectToAction(nameof(Index), new { tabell = "brukere" });
        }

        var deleted = await userDeletion.DeleteUserAsync(user);

        TempData["AdminMessage"] = deleted
            ? $"{user.Email} og alt brukeren hadde registrert er slettet."
            : "Noe gikk galt. Brukeren ble ikke slettet.";

        return RedirectToAction(nameof(Index), new { tabell = "brukere" });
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