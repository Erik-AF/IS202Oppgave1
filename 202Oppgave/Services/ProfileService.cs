using System.Security.Claims;
using _202Oppgave.Models.Entities;
using _202Oppgave.ViewModels;
using Microsoft.AspNetCore.Identity;

namespace _202Oppgave.Services;

public class ProfileService(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager)
{
    public const string EmailAlreadyInUse = "EmailAlreadyInUse";

    public async Task<ProfileViewModel?> GetAsync(ClaimsPrincipal principal)
    {
        var user = await userManager.GetUserAsync(principal);
        if (user == null)
            return null;

        return new ProfileViewModel
        {
            FullName = user.FullName,
            PhoneNumber = user.PhoneNumber ?? string.Empty,
            Email = user.Email ?? string.Empty
        };
    }

    /// Holder e-post og brukernavn like og fornyer innloggingen bare etter vellykket lagring.
    public async Task<IdentityResult> UpdateAsync(ApplicationUser user, ProfileViewModel model)
    {
        var email = model.Email.Trim();
        var existingUser = await userManager.FindByEmailAsync(email);

        if (existingUser != null && existingUser.Id != user.Id)
        {
            return IdentityResult.Failed(new IdentityError
            {
                Code = EmailAlreadyInUse,
                Description = "E-postadressen er allerede i bruk."
            });
        }

        user.FullName = model.FullName.Trim();
        user.PhoneNumber = model.PhoneNumber.Trim();
        user.Email = email;
        user.UserName = email;

        var result = await userManager.UpdateAsync(user);
        if (result.Succeeded)
            await signInManager.RefreshSignInAsync(user);

        return result;
    }
}
