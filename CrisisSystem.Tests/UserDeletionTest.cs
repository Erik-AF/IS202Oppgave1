using System.Security.Claims;
using _202Oppgave.Controllers;
using _202Oppgave.DataAccess.Repositories;
using _202Oppgave.Models.Authorization;
using _202Oppgave.Models.Entities;
using _202Oppgave.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;

namespace CrisisSystem.Tests;

/// Tester sletting av brukere, både når brukeren sletter seg selv og når admin sletter andre.
/// Selve slettingen (UserDeletionService) er byttet ut med en mock,
/// så testene sjekker reglene i controllerne: hvem som får slette, og når.
public class UserDeletionTests
{
    private static Mock<UserManager<ApplicationUser>> CreateUserManager()
    {
        return new Mock<UserManager<ApplicationUser>>(
            Mock.Of<IUserStore<ApplicationUser>>(),
            Options.Create(new IdentityOptions()),
            new PasswordHasher<ApplicationUser>(),
            Array.Empty<IUserValidator<ApplicationUser>>(),
            Array.Empty<IPasswordValidator<ApplicationUser>>(),
            new UpperInvariantLookupNormalizer(),
            new IdentityErrorDescriber(),
            Mock.Of<IServiceProvider>(),
            Mock.Of<ILogger<UserManager<ApplicationUser>>>());
    }

    private static Mock<SignInManager<ApplicationUser>> CreateSignInManager(
        Mock<UserManager<ApplicationUser>> users)
    {
        return new Mock<SignInManager<ApplicationUser>>(
            users.Object,
            Mock.Of<IHttpContextAccessor>(),
            Mock.Of<IUserClaimsPrincipalFactory<ApplicationUser>>(),
            Options.Create(new IdentityOptions()),
            Mock.Of<ILogger<SignInManager<ApplicationUser>>>(),
            Mock.Of<IAuthenticationSchemeProvider>(),
            Mock.Of<IUserConfirmation<ApplicationUser>>());
    }

    // Gir controlleren en innlogget bruker med valgt ID og rolle, og TempData
    private static void LogIn(Controller controller, string userId, string role)
    {
        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, userId),
                new Claim(ClaimTypes.Role, role)
            }, "Test"))
        };

        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };
        controller.TempData = new TempDataDictionary(httpContext, Mock.Of<ITempDataProvider>());
    }

    // ---------- Brukeren sletter sin egen konto ----------

    private static (AccountController Controller, Mock<UserManager<ApplicationUser>> Users,
        Mock<SignInManager<ApplicationUser>> SignIn, ApplicationUser User) SetupAccount(string role)
    {
        var users = CreateUserManager();
        var signIn = CreateSignInManager(users);
        var user = new ApplicationUser { Id = "user-1", Email = "test@example.com" };

        users.Setup(x => x.GetUserAsync(It.IsAny<ClaimsPrincipal>())).ReturnsAsync(user);
        users.Setup(x => x.CheckPasswordAsync(user, "riktig")).ReturnsAsync(true);

        var controller = new AccountController(
            users.Object, signIn.Object,
            Mock.Of<Microsoft.AspNetCore.Identity.UI.Services.IEmailSender>());
        LogIn(controller, user.Id, role);

        return (controller, users, signIn, user);
    }

    [Fact]
    public async Task DeleteAccount_WrongPassword_ShouldNotDelete()
    {
        var (controller, _, signIn, _) = SetupAccount(RoleNames.ResourceProvider);
        var deletion = new Mock<IUserDeletionService>();

        var result = await controller.DeleteAccount("feil", deletion.Object);

        // Sendt tilbake til profilsiden, ingenting slettet, fortsatt logget inn
        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Profile", redirect.ActionName);
        Assert.Equal("ResourceProvider", redirect.ControllerName);
        deletion.Verify(x => x.DeleteUserAsync(It.IsAny<ApplicationUser>()), Times.Never);
        signIn.Verify(x => x.SignOutAsync(), Times.Never);
    }

    [Fact]
    public async Task DeleteAccount_CorrectPassword_ShouldDeleteAndSignOut()
    {
        var (controller, _, signIn, user) = SetupAccount(RoleNames.PublicActor);
        var deletion = new Mock<IUserDeletionService>();
        deletion.Setup(x => x.DeleteUserAsync(user)).ReturnsAsync(true);

        var result = await controller.DeleteAccount("riktig", deletion.Object);

        // Brukeren er slettet, logget ut og sendt til forsiden
        deletion.Verify(x => x.DeleteUserAsync(user), Times.Once);
        signIn.Verify(x => x.SignOutAsync(), Times.Once);
        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Index", redirect.ActionName);
        Assert.Equal("Home", redirect.ControllerName);
    }

    [Fact]
    public async Task DeleteAccount_LastAdmin_ShouldNotDelete()
    {
        var (controller, users, _, user) = SetupAccount(RoleNames.Admin);
        users.Setup(x => x.GetUsersInRoleAsync(RoleNames.Admin))
            .ReturnsAsync(new List<ApplicationUser> { user });
        var deletion = new Mock<IUserDeletionService>();

        await controller.DeleteAccount("riktig", deletion.Object);

        // Den eneste administratoren skal ikke kunne slette seg selv
        deletion.Verify(x => x.DeleteUserAsync(It.IsAny<ApplicationUser>()), Times.Never);
    }

    // ---------- Admin sletter andre brukere ----------

    private static (AdminController Controller, Mock<UserManager<ApplicationUser>> Users) SetupAdmin()
    {
        var users = CreateUserManager();
        var controller = new AdminController(
            Mock.Of<INeedRepository>(), users.Object, CreateSignInManager(users).Object);
        LogIn(controller, "admin-1", RoleNames.Admin);

        users.Setup(x => x.GetUserId(It.IsAny<ClaimsPrincipal>())).Returns("admin-1");
        return (controller, users);
    }

    [Fact]
    public async Task DeleteUser_OtherUser_ShouldDelete()
    {
        var (controller, users) = SetupAdmin();
        var other = new ApplicationUser { Id = "user-2", Email = "annen@example.com" };
        users.Setup(x => x.FindByIdAsync("user-2")).ReturnsAsync(other);
        var deletion = new Mock<IUserDeletionService>();
        deletion.Setup(x => x.DeleteUserAsync(other)).ReturnsAsync(true);

        var result = await controller.DeleteUser("user-2", deletion.Object);

        deletion.Verify(x => x.DeleteUserAsync(other), Times.Once);
        Assert.Equal("Index", Assert.IsType<RedirectToActionResult>(result).ActionName);
    }

    [Fact]
    public async Task DeleteUser_Self_ShouldNotDelete()
    {
        var (controller, users) = SetupAdmin();
        var self = new ApplicationUser { Id = "admin-1" };
        users.Setup(x => x.FindByIdAsync("admin-1")).ReturnsAsync(self);
        var deletion = new Mock<IUserDeletionService>();

        await controller.DeleteUser("admin-1", deletion.Object);

        // Egen konto slettes fra Profil og innstillinger, ikke fra tabellen
        deletion.Verify(x => x.DeleteUserAsync(It.IsAny<ApplicationUser>()), Times.Never);
    }

    [Fact]
    public async Task DeleteUser_Missing_ShouldReturnNotFound()
    {
        var (controller, _) = SetupAdmin();
        var deletion = new Mock<IUserDeletionService>();

        var result = await controller.DeleteUser("finnes-ikke", deletion.Object);

        Assert.IsType<NotFoundResult>(result);
        deletion.Verify(x => x.DeleteUserAsync(It.IsAny<ApplicationUser>()), Times.Never);
    }
}