using FastFood.Controllers;
using FastFood.Data;
using FastFoodMVC.Models;
using FastFood.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Hosting;
using Moq;

namespace FastFood.Tests;

public class FoodItemsControllerTests
{
    private static (ApplicationDbContext Db, FoodItemsController Controller) CreateController()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"FastFoodTests_{Guid.NewGuid()}")
            .Options;
        var db = new ApplicationDbContext(options);
        var webEnvironment = new Mock<IWebHostEnvironment>();
        webEnvironment.SetupGet(environment => environment.WebRootPath).Returns(Path.GetTempPath());
        webEnvironment.SetupGet(environment => environment.ContentRootPath).Returns(Path.GetTempPath());
        var controller = new FoodItemsController(db, new FileStorageService(webEnvironment.Object))
        {
            TempData = new TempDataDictionary(new DefaultHttpContext(), new TestTempDataProvider())
        };
        return (db, controller);
    }

    [Fact]
    public async Task Create_WithUnknownCategory_ReturnsViewAndDoesNotSave()
    {
        var (db, controller) = CreateController();
        var item = new FoodItem { Name = "Burger", Description = "Fresh burger", Price = 8, FoodTypeId = 999 };

        var result = await controller.Create(item, null);

        Assert.IsType<ViewResult>(result);
        Assert.False(controller.ModelState.IsValid);
        Assert.Empty(await db.FoodItems.ToListAsync());
    }

    [Fact]
    public async Task DeleteConfirmed_WhenItemHasOrders_ArchivesInsteadOfDeleting()
    {
        var (db, controller) = CreateController();
        var category = new FoodCategory { Name = "Burgers" };
        db.FoodCategories.Add(category);
        var item = new FoodItem { Name = "Burger", Description = "Fresh burger", Price = 8, FoodTypeId = 1, IsAvailable = true };
        db.FoodItems.Add(item);
        await db.SaveChangesAsync();
        db.OrderItems.Add(new OrderItem { FoodItemId = item.Id, OrderId = 1, Quantity = 1, UnitPrice = 8 });
        await db.SaveChangesAsync();

        var result = await controller.DeleteConfirmed(item.Id);

        Assert.IsType<RedirectToActionResult>(result);
        var persisted = await db.FoodItems.SingleAsync();
        Assert.False(persisted.IsAvailable);
        Assert.Single(await db.OrderItems.ToListAsync());
        Assert.NotNull(controller.TempData["Message"]);
    }

    [Fact]
    public async Task DeleteConfirmed_WhenItemHasNoOrders_DeletesItem()
    {
        var (db, controller) = CreateController();
        db.FoodItems.Add(new FoodItem { Name = "Burger", Description = "Fresh burger", Price = 8, FoodTypeId = 1 });
        await db.SaveChangesAsync();
        var itemId = await db.FoodItems.Select(item => item.Id).SingleAsync();

        var result = await controller.DeleteConfirmed(itemId);

        Assert.IsType<RedirectToActionResult>(result);
        Assert.Empty(await db.FoodItems.ToListAsync());
    }

    private sealed class TestTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }
}
