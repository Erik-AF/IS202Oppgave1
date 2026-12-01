using _202Oppgave.Models.Entities;
using _202Oppgave.Models.Authorization;
using _202Oppgave.ViewModels.Account;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using System.Text;
using System.Text.Encodings.Web;
using _202Oppgave.Services;
using System.Security.Claims;


namespace _202Oppgave.Controllers
{
    public class AccountController(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager,
    IEmailSender emailSender) : Controller
    {
        [AllowAnonymous]
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            return View(new LoginViewModel { ReturnUrl = returnUrl });
        }

        [AllowAnonymous]
        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }

        /// Validerer innlogging med Identity og omdirigerer bare til en lokal returadresse ved suksess.
        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await userManager.FindByEmailAsync(model.Email);

            if (user is not null)
            {
                var result = await signInManager.PasswordSignInAsync(
                    user,
                    model.Password,
                    model.RememberMe,
                    lockoutOnFailure: true);

                if (result.Succeeded)
                {
                    return RedirectToLocalUrl(model.ReturnUrl);
                }

                if (result.RequiresTwoFactor)
                {
                    return RedirectToAction(nameof(LoginWith2fa), new
                    {
                        returnUrl = model.ReturnUrl,
                        rememberMe = model.RememberMe
                    });
                }

                if (result.IsLockedOut)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        "Innlogging er midlertidig sperret.");

                    return View(model);
                }
            }

            ModelState.AddModelError(
                string.Empty,
                "Invalid email or password.");

            return View(model);
        }
        [AllowAnonymous]
        [HttpGet]
        [ResponseCache(Duration = 0,Location = ResponseCacheLocation.None,NoStore = true)]
        public async Task<IActionResult> LoginWith2fa(bool rememberMe,string? returnUrl = null)
        {
            var user = await signInManager.GetTwoFactorAuthenticationUserAsync();
            if (user is null)
            {
                return RedirectToAction(nameof(Login));
            }
                return View(new LoginWith2faViewModel
            {
                RememberMe = rememberMe,
                ReturnUrl = returnUrl
            });
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        [ResponseCache(Duration = 0,Location = ResponseCacheLocation.None,NoStore = true)]
        public async Task<IActionResult> LoginWith2fa(LoginWith2faViewModel model)
        {
            var user = await signInManager.GetTwoFactorAuthenticationUserAsync();

            if (user is null)
            {
                return RedirectToAction(nameof(Login));
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var result = await signInManager
                .TwoFactorAuthenticatorSignInAsync(
                    model.Code,
                    model.RememberMe,
                    rememberClient: model.RememberClient);

            if (result.Succeeded)
            {
                return RedirectToLocalUrl(model.ReturnUrl);
            }

            if (result.IsLockedOut)
            {
                return RedirectToAction(nameof(Login));
            }

            ModelState.AddModelError(
                string.Empty,
                "Ugyldig sikkerhetskode.");

            return View(model);
        }

        [AllowAnonymous]
        [HttpGet]
        [ResponseCache(Duration = 0,Location = ResponseCacheLocation.None,NoStore = true)]
        public async Task<IActionResult> LoginWithRecoveryCode(string? returnUrl = null)
            {
                var user = await signInManager.GetTwoFactorAuthenticationUserAsync();

                if (user is null)
                {
                    return RedirectToAction(nameof(Login));
                }

                return View(new LoginWithRecoveryCodeViewModel
                {
                    ReturnUrl = returnUrl
                });
            }
        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        [ResponseCache(Duration = 0,Location = ResponseCacheLocation.None,NoStore = true)]
        public async Task<IActionResult> LoginWithRecoveryCode(LoginWithRecoveryCodeViewModel model)
        {
            var user = await signInManager
                .GetTwoFactorAuthenticationUserAsync();

            if (user is null)
            {
                return RedirectToAction(nameof(Login));
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (await userManager.IsLockedOutAsync(user))
            {
                return RedirectToAction(nameof(Login));
            }

            var recoveryCode = model.Code.Trim()
                .Replace(" ", string.Empty);

            var result = await signInManager
                .TwoFactorRecoveryCodeSignInAsync(recoveryCode);

            if (result.Succeeded)
            {
                return RedirectToLocalUrl(model.ReturnUrl);
            }

            if (result.IsLockedOut)
            {
                return RedirectToAction(nameof(Login));
            }

            if (await userManager.GetLockoutEnabledAsync(user))
            {
                var failure = await userManager.AccessFailedAsync(user);

                if (!failure.Succeeded ||
                    await userManager.IsLockedOutAsync(user))
                {
                    return RedirectToAction(nameof(Login));
                }
            }

            ModelState.AddModelError(
                string.Empty,
                "Ugyldig eller allerede brukt gjenopprettingskode.");

            return View(model);
        }

        [Authorize]
        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            await signInManager.SignOutAsync();
            return RedirectToAction(nameof(Login));
        }
        
        
        [Authorize]
        [HttpPost]
        public async Task<IActionResult> DeleteAccount(
            string password,
            [FromServices] IUserDeletionService userDeletion)
        {
            var user = await userManager.GetUserAsync(User);
            if (user is null)
            {
                return RedirectToAction(nameof(Login));
            }

            if (string.IsNullOrEmpty(password) ||
                !await userManager.CheckPasswordAsync(user, password))
            {
                TempData["DeleteAccountError"] = "Feil passord. Kontoen ble ikke slettet.";
                return RedirectToAction("Profile", ProfileControllerFor(User));
            }

            if (User.IsInRole(RoleNames.Admin) &&
                (await userManager.GetUsersInRoleAsync(RoleNames.Admin)).Count <= 1)
            {
                TempData["DeleteAccountError"] = "Du er den eneste administratoren og kan ikke slette kontoen.";
                return RedirectToAction("Profile", ProfileControllerFor(User));
            }

            if (!await userDeletion.DeleteUserAsync(user))
            {
                TempData["DeleteAccountError"] = "Noe gikk galt. Kontoen ble ikke slettet.";
                return RedirectToAction("Profile", ProfileControllerFor(User));
            }

            await signInManager.SignOutAsync();
            TempData["Success"] = "Kontoen din og alt du har registrert er slettet.";
            return RedirectToAction("Index", "Home");
        }

        private static string ProfileControllerFor(ClaimsPrincipal user) =>
            user.IsInRole(RoleNames.Admin) ? "Admin"
            : user.IsInRole(RoleNames.PublicActor) ? "PublicActor"
            : "ResourceProvider";

        [AllowAnonymous]
        [HttpGet]
        public IActionResult Register()
        {
            return View(new RegisterViewModel());
        }

        /// Oppretter konto som ressursleverandør eller offentlig aktør. Kontoen fjernes hvis rolletildelingen feiler.
        [AllowAnonymous]
        [HttpPost]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (model.Role != RoleNames.ResourceProvider && model.Role != RoleNames.PublicActor)
            {
                ModelState.AddModelError(nameof(model.Role), "Ugyldig brukertype.");

                return View(model);
            }

            var user = new ApplicationUser
            {
                UserName = model.Email,
                Email = model.Email,
                FullName =model.FullName.Trim(),
                PhoneNumber = model.PhoneNumber.Trim(),
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(user, model.Password);

            if (result.Succeeded)
            {
                var roleResult = await userManager.AddToRoleAsync(user, model.Role);

                if (!roleResult.Succeeded)
                {
                    await userManager.DeleteAsync(user);

                    foreach (var error in roleResult.Errors)
                    {
                        ModelState.AddModelError(string.Empty, error.Description);
                    }

                    return View(model);
                }
                return RedirectToAction(nameof(Login));
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(model);
        }

        [AllowAnonymous]
        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View(new ForgotPasswordViewModel());
        }

        /// Genererer en tilbakestillingslenke for bekreftede kontoer. Samme bekreftelse vises uansett om kontoen finnes.
        [AllowAnonymous]
        [HttpPost]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await userManager.FindByEmailAsync(model.Email);
            if (user is not null && await userManager.IsEmailConfirmedAsync(user))
            {
                var code = await userManager.GeneratePasswordResetTokenAsync(user);
                var encodedCode = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code));
                var callbackUrl = Url.Action(
                    nameof(ResetPassword),
                    "Account",
                    new { code = encodedCode, email = user.Email },
                    Request.Scheme)
                    ?? throw new InvalidOperationException("Could not generate the password reset URL.");

                await emailSender.SendEmailAsync(
                    user.Email!,
                    "Reset your password",
                    $"Reset your password by <a href='{HtmlEncoder.Default.Encode(callbackUrl)}'>clicking here</a>.");
            }

            return RedirectToAction(nameof(ForgotPasswordConfirmation));
        }

        /// Viser generell bekreftelse uten å avsløre om e-postadressen er registrert.
        [AllowAnonymous]
        [HttpGet]
        public IActionResult ForgotPasswordConfirmation()
        {
            return View();
        }

        [AllowAnonymous]
        [HttpGet]
        public IActionResult ResetPassword(string? code = null, string? email = null)
        {
            if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(email))
            {
                return BadRequest("A password reset code and email address are required.");
            }

            return View(new ResetPasswordViewModel { Code = code, Email = email });
        }

        /// Dekoder tilbakestillingskoden og lar Identity validere koden og endre passordet.
        [AllowAnonymous]
        [HttpPost]
        public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await userManager.FindByEmailAsync(model.Email);
            if (user is null)
            {
                return RedirectToAction(nameof(ResetPasswordConfirmation));
            }

            string code;
            try
            {
                code = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(model.Code));
            }
            catch (FormatException)
            {
                ModelState.AddModelError(string.Empty, "The password reset code is invalid.");
                return View(model);
            }

            var result = await userManager.ResetPasswordAsync(user, code, model.Password);
            if (result.Succeeded)
            {
                return RedirectToAction(nameof(ResetPasswordConfirmation));
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(model);
        }

        [AllowAnonymous]
        [HttpGet]
        public IActionResult ResetPasswordConfirmation()
        {
            return View();
        }

        /// Tillater bare lokale returadresser for å hindre omdirigering til eksterne nettsteder.
        private IActionResult RedirectToLocalUrl(string? returnUrl)
        {
            return Url.IsLocalUrl(returnUrl) ? Redirect(returnUrl) : RedirectToAction("Index", "Home")!;
        }
    }
}