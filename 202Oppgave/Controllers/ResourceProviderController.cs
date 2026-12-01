using _202Oppgave.Services;
using _202Oppgave.Models.Authorization;
using _202Oppgave.Models.Entities;
using _202Oppgave.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using _202Oppgave.DataAccess.Repositories;

namespace _202Oppgave.Controllers;

[Authorize(Roles = RoleNames.ResourceProvider)]
public class ResourceProviderController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ProfileService _profileService;
    private readonly IResourceRepository _resourceRepository;

    public ResourceProviderController(
        UserManager<ApplicationUser> userManager,
        ProfileService profileService,
        IResourceRepository resourceRepository)
    {
        _userManager = userManager;
        _profileService = profileService;
        _resourceRepository = resourceRepository;
    }

    /// Viser de fire første ressursene fra leverandørens egen ressursliste.
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var user = await _userManager.GetUserAsync(User);

        if (user == null)
            return Challenge();

        ViewBag.FullName = user.FullName;

        var resources = await _resourceRepository.GetByUserIdAsync(user.Id);
        return View(resources.Take(4).ToList());
    }

    /// Viser alle ressurser registrert av innlogget leverandør.
    [HttpGet]
    public async Task<IActionResult> Resources()
    {

        var userId = _userManager.GetUserId(User);

        if (userId == null)
            return Challenge();

        var resources = await _resourceRepository.GetByUserIdAsync(userId);

        return View(resources);
    }

    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        var model = await _profileService.GetAsync(User);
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

        var user = await _userManager.GetUserAsync(User);
        if (user == null)
            return Challenge();

        var result = await _profileService.UpdateAsync(user, model);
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
