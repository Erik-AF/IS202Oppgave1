
using _202Oppgave.Controllers;
using _202Oppgave.DataAccess.Repositories;
using _202Oppgave.Models.Entities;
using _202Oppgave.Models.Authorization;
using _202Oppgave.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Hosting;
using Xunit;
using Moq;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace CrisisSystem.Tests;

public class ResourceControllerTests
{
    private class FakeResourceRepository : IResourceRepository
    {
        public List<Resource> Resources { get; } = new();

        public Task AddAsync(Resource resource)
        {
            resource.Id = Resources.Count + 1;
            Resources.Add(resource);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(Resource resource)
        {
            return Task.CompletedTask;
        }

        public Task<List<Resource>> GetAllAsync()
        {
            return Task.FromResult(Resources.ToList());
        }

        public Task<List<Resource>> GetFilteredAsync(
            string? q,
            string? category,
            string? status,
            string? area,
            string? sort,
            bool availableOnly = false)
        {
            throw new NotSupportedException("Filtrering testes med et eget repository-oppsett.");
        }

        public Task<(List<string> Categories, List<string> Statuses, List<string> Areas)> GetFilterOptionsAsync()
        {
            throw new NotSupportedException("Filtervalg testes med et eget repository-oppsett.");
        }

        public Task<List<Resource>> GetAvailableAsync(
            List<int>? resourceIds = null,
            string? userId = null,
            bool requireCoordinates = false)
        {
            throw new NotSupportedException("Allokering testes med et eget repository-oppsett.");
        }

        public Task<bool> OwnsResourcesAsync(List<int> resourceIds, string userId)
        {
            throw new NotSupportedException("Allokering testes med et eget repository-oppsett.");
        }

        public Task<Resource?> GetByIdAsync(int id)
        {
            return Task.FromResult(
                Resources.FirstOrDefault(r => r.Id == id));
        }

        public Task<List<Resource>> GetByUserIdAsync(string userId)
        {
            return Task.FromResult(
                Resources.Where(r => r.UserId == userId).ToList());
        }

        public List<ResourceImage> Images { get; } = new();

        public Task<ResourceImage?> GetImageAsync(int resourceId)
        {
            return Task.FromResult(
                Images.FirstOrDefault(i => i.ResourceId == resourceId));
        }

        public Task SaveImageAsync(int resourceId, byte[] data, string contentType)
        {

            Images.RemoveAll(i => i.ResourceId == resourceId);
            Images.Add(new ResourceImage
            {
                ResourceId = resourceId,
                Data = data,
                ContentType = contentType
            });
            return Task.CompletedTask;
        }

        public Task DeleteAsync(int id)
        {
            Resources.RemoveAll(r => r.Id == id);
            return Task.CompletedTask;
        }

        public Task<List<Category>> GetCategoriesAsync()
        {
            return Task.FromResult(new List<Category>());
        }
    }

    private static ResourceController CreateLoggedInController(FakeResourceRepository repository)
    {
        return new ResourceController(repository, null!)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(
                        new[] { new Claim(ClaimTypes.NameIdentifier, "user-123") }, "Test"))
                }
            }
        };
    }

    [Fact]
    public async Task Create_ValidResource_ShouldSaveResource()
    {
        var repository = new FakeResourceRepository();
        var controller = CreateLoggedInController(repository);

        var model = new ResourceViewModel
        {
            Type = "Generator",
            Area = "Kristiansand",
            Latitude = 58.1467,
            Longitude = 7.9956,
            ContactName = "Testperson",
            ContactPhone = "12345678",
            CategoryId = 1
        };

        await controller.Create(model);

        var saved = Assert.Single(repository.Resources);

        Assert.Equal("Generator", saved.Type);
        Assert.Equal("Kristiansand", saved.Name);
        Assert.Equal(model.Latitude, saved.Latitude);
        Assert.Equal(model.Longitude, saved.Longitude);
        Assert.Equal("Testperson", saved.ContactName);
        Assert.Equal("user-123", saved.UserId);
    }

    [Fact]
    public async Task Create_ValidResource_ShouldRedirectToDetails()
    {
        var repository = new FakeResourceRepository();
        var controller = CreateLoggedInController(repository);

        var model = new ResourceViewModel
        {
            Type = "Drikkevann",
            Area = "Grimstad",
            Latitude = 58.3405,
            Longitude = 8.5934,
            ContactName = "Testperson",
            ContactPhone = "12345678",
            CategoryId = 1
        };

        var result = await controller.Create(model);

        var redirect = Assert.IsType<RedirectToActionResult>(result);

        Assert.Equal("Details", redirect.ActionName);
        Assert.Equal(repository.Resources[0].Id, redirect.RouteValues!["id"]);
    }

    [Fact]
    public async Task Create_WithoutLoggedInUser_ShouldNotSave()
    {
        var repository = new FakeResourceRepository();
        var controller = new ResourceController(repository, null!)
        {

            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };

        var result = await controller.Create(new ResourceViewModel());

        Assert.IsType<ChallengeResult>(result);
        Assert.Empty(repository.Resources);
    }

    [Theory]
    [InlineData("generator", null, null, null, null)]
    [InlineData(null, "Utstyr", null, null, "category")]
    [InlineData(null, null, "Tilgjengelig", null, null)]
    [InlineData(null, null, null, "Grimstad", "area")]
    [InlineData("generator", "Utstyr", "Tilgjengelig", "Grimstad", "area")]
    public async Task Index_ShouldPassFiltersToRepositoryAndKeepAllFilterOptions(
        string? q,
        string? category,
        string? status,
        string? area,
        string? sort)
    {
        var repository = new Mock<IResourceRepository>(MockBehavior.Strict);
        repository.Setup(r => r.GetFilteredAsync(q, category, status, area, sort, false))
            .ReturnsAsync(new List<Resource>
            {
                new() { Id = 7, Type = "Generator", Name = "Grimstad" }
            });
        var categories = new List<string> { "Transport", "Utstyr" };
        var statuses = new List<string> { "Reservert", "Tilgjengelig" };
        var areas = new List<string> { "Grimstad", "Kristiansand" };
        repository.Setup(r => r.GetFilterOptionsAsync())
            .ReturnsAsync((categories, statuses, areas));
        var controller = new ResourceController(repository.Object, null!);

        var result = await controller.Index(q, category, status, area, sort);

        var model = Assert.IsType<ResourceIndexViewModel>(Assert.IsType<ViewResult>(result).Model);
        Assert.Equal(7, Assert.Single(model.Resources).Id);
        Assert.Equal(q, model.Q);
        Assert.Equal(category, model.Category);
        Assert.Equal(status, model.Status);
        Assert.Equal(area, model.Area);
        Assert.Equal(sort, model.Sort);
        Assert.Equal(categories, model.CategoryOptions);
        Assert.Equal(statuses, model.StatusOptions);
        Assert.Equal(areas, model.AreaOptions);
        repository.VerifyAll();
        repository.Verify(r => r.GetAllAsync(), Times.Never);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("Tilgjengelig")]
    [InlineData("Reservert")]
    public async Task ExportExcel_ShouldRequestAvailableResourcesWithSelectedFilters(string? status)
    {
        var repository = new Mock<IResourceRepository>(MockBehavior.Strict);
        repository.Setup(r => r.GetFilteredAsync("generator", "Utstyr", status, "Grimstad", "area", true))
            .ReturnsAsync(new List<Resource>());
        var controller = new ResourceController(repository.Object, null!);

        var result = await controller.ExportExcel("generator", "Utstyr", status, "Grimstad", "area");

        var file = Assert.IsType<FileContentResult>(result);
        Assert.Equal("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", file.ContentType);
        Assert.NotEmpty(file.FileContents);
        repository.VerifyAll();
        repository.Verify(r => r.GetAllAsync(), Times.Never);
    }

[Fact]
public async Task Edit_ExistingResource_ShouldUpdateResource()
{
    var repository = new FakeResourceRepository();
    repository.Resources.Add(new Resource
    {
        Id = 1,
        UserId = "user-123",
        Type = "Generator",
        Name = "Kristiansand"
    });

    var controller = CreateLoggedInController(repository);
    var model = new ResourceViewModel
    {
        Type = "Drikkevann",
        Area = "Grimstad",
        Latitude = 58.3405,
        Longitude = 8.5934,
        ContactName = "Testperson",
        ContactPhone = "12345678",
        CategoryId = 1
    };

    var result = await controller.Edit(1, model);

    var updated = Assert.Single(repository.Resources);
    Assert.Equal("Drikkevann", updated.Type);
    Assert.Equal("Grimstad", updated.Name);

    var redirect = Assert.IsType<RedirectToActionResult>(result);
    Assert.Equal("Details", redirect.ActionName);
}

[Fact]
public async Task Edit_NonExistingResource_ShouldReturnNotFound()
{
    var controller = new ResourceController(
        new FakeResourceRepository(), null!);

    var model = new ResourceViewModel
    {
        Type = "Generator",
        Area = "Kristiansand",
        Latitude = 58.1467,
        Longitude = 7.9956,
        ContactName = "Testperson",
        ContactPhone = "12345678",
        CategoryId = 1
    };

    var result = await controller.Edit(999, model);

    Assert.IsType<NotFoundResult>(result);
}

[Fact]
public async Task Delete_ExistingResource_ShouldRemoveResource()
{
    var repository = new FakeResourceRepository();
    repository.Resources.Add(new Resource
    {
        Id = 1,
        Type = "Generator",
        Name = "Kristiansand",
        UserId = "user-123"
    });

    var controller = CreateLoggedInController(repository);

    var result = await controller.Delete(1);

    Assert.Empty(repository.Resources);

    var redirect = Assert.IsType<RedirectToActionResult>(result);
    Assert.Equal("Index", redirect.ActionName);
}

[Fact]
public async Task Delete_NonExistingResource_ShouldReturnNotFound()
{
    var controller = new ResourceController(
        new FakeResourceRepository(), null!);

    var result = await controller.Delete(999);

    Assert.IsType<NotFoundResult>(result);
}

    private static IFormFile CreateTestImage()
    {
        var bytes = new byte[] { 1, 2, 3, 4 };
        return new FormFile(new MemoryStream(bytes), 0, bytes.Length, "Image", "test.jpg")
        {
            Headers = new HeaderDictionary(),
            ContentType = "image/jpeg"
        };
    }

    [Fact]
    public async Task Create_WithImage_ShouldSaveImageInDatabase()
    {
        var repository = new FakeResourceRepository();
        var controller = CreateLoggedInController(repository);

        var model = new ResourceViewModel
        {
            Type = "Generator",
            Area = "Kristiansand",
            Latitude = 58.1467,
            Longitude = 7.9956,
            ContactName = "Testperson",
            ContactPhone = "12345678",
            CategoryId = 1,
            Image = CreateTestImage()
        };

        await controller.Create(model);

        var saved = Assert.Single(repository.Resources);
        var image = Assert.Single(repository.Images);

        Assert.Equal(saved.Id, image.ResourceId);
        Assert.Equal(new byte[] { 1, 2, 3, 4 }, image.Data);
        Assert.Equal("image/jpeg", image.ContentType);

        Assert.Equal($"/Resource/Image/{saved.Id}", saved.ImagePath);
    }

    [Fact]
    public async Task Image_Existing_ShouldReturnFile()
    {
        var repository = new FakeResourceRepository();
        await repository.SaveImageAsync(1, new byte[] { 9, 8, 7 }, "image/png");

        var controller = new ResourceController(repository, null!);

        var result = await controller.Image(1);

        var file = Assert.IsType<FileContentResult>(result);
        Assert.Equal("image/png", file.ContentType);
        Assert.Equal(new byte[] { 9, 8, 7 }, file.FileContents);
    }

    [Fact]
    public async Task Image_Missing_ShouldReturnNotFound()
    {
        var controller = new ResourceController(new FakeResourceRepository(), null!);

        var result = await controller.Image(999);

        Assert.IsType<NotFoundResult>(result);
    }

    private static ResourceController CreateControllerAs(
        FakeResourceRepository repository, string userId, bool isAdmin = false)
    {
        var claims = new List<Claim> { new Claim(ClaimTypes.NameIdentifier, userId) };

        if (isAdmin)
            claims.Add(new Claim(ClaimTypes.Role, RoleNames.Admin));

        return new ResourceController(repository, null!)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"))
                }
            }
        };
    }

    private static FakeResourceRepository CreateRepositoryWithOwnedResource()
    {
        var repository = new FakeResourceRepository();
        repository.Resources.Add(new Resource
        {
            Id = 1,
            UserId = "user-123",
            Type = "Generator",
            Name = "Kristiansand"
        });
        return repository;
    }

    [Fact]
    public async Task EditGet_OtherUsersResource_ShouldReturnForbid()
    {
        var repository = CreateRepositoryWithOwnedResource();
        var controller = CreateControllerAs(repository, "user-999");

        var result = await controller.Edit(1);

        Assert.IsType<ForbidResult>(result);
    }

    [Fact]
    public async Task EditPost_OtherUsersResource_ShouldReturnForbid_AndNotChange()
    {
        var repository = CreateRepositoryWithOwnedResource();
        var controller = CreateControllerAs(repository, "user-999");

        var model = new ResourceViewModel
        {
            Type = "Endret",
            Area = "Grimstad",
            Latitude = 58.3405,
            Longitude = 8.5934,
            ContactName = "Testperson",
            ContactPhone = "12345678",
            CategoryId = 1
        };

        var result = await controller.Edit(1, model);

        Assert.IsType<ForbidResult>(result);

        Assert.Equal("Generator", repository.Resources.Single().Type);
    }

    [Fact]
    public async Task Delete_OtherUsersResource_ShouldReturnForbid_AndKeepResource()
    {
        var repository = CreateRepositoryWithOwnedResource();
        var controller = CreateControllerAs(repository, "user-999");

        var result = await controller.Delete(1);

        Assert.IsType<ForbidResult>(result);

        Assert.Single(repository.Resources);
    }

    [Fact]
    public async Task Delete_AsAdmin_ShouldRemoveOtherUsersResource()
    {
        var repository = CreateRepositoryWithOwnedResource();
        var controller = CreateControllerAs(repository, "admin-1", isAdmin: true);

        var result = await controller.Delete(1);

        Assert.IsType<RedirectToActionResult>(result);
        Assert.Empty(repository.Resources);
    }
    
    
    // En provider som sletter sin egen ressurs, skal havne på Min side
    [Fact]
    public async Task Delete_AsProvider_ShouldRedirectToMinSide()
    {
        var repository = CreateRepositoryWithOwnedResource();

        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, "user-123"),
            new Claim(ClaimTypes.Role, RoleNames.ResourceProvider)
        };

        var controller = new ResourceController(repository, null!)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"))
                }
            }
        };

        var result = await controller.Delete(1);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Index", redirect.ActionName);
        Assert.Equal("ResourceProvider", redirect.ControllerName);
        Assert.Empty(repository.Resources);
    }

}
