using FastFood.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Moq;

namespace FastFood.Tests;

public sealed class FileStorageServiceTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), $"FastFoodStorageTests_{Guid.NewGuid():N}");
    private readonly FileStorageService _service;

    public FileStorageServiceTests()
    {
        var environment = new Mock<IWebHostEnvironment>();
        environment.SetupGet(x => x.WebRootPath).Returns(_root);
        environment.SetupGet(x => x.ContentRootPath).Returns(_root);
        _service = new FileStorageService(environment.Object);
    }

    [Theory]
    [InlineData("meal.jpg")]
    [InlineData("meal.png")]
    [InlineData("meal.webp")]
    public async Task SaveFoodImageAsync_AllowsSupportedExtensions(string fileName)
    {
        var path = await _service.SaveFoodImageAsync(CreateFile(fileName, [1, 2, 3]));

        Assert.StartsWith("/uploads/fooditems/", path);
        Assert.True(File.Exists(PhysicalPath(path)));
        Assert.Equal(new byte[] { 1, 2, 3 }, await File.ReadAllBytesAsync(PhysicalPath(path)));
    }

    [Fact]
    public async Task SaveProfileImageAsync_StoresFileInProfilesFolder()
    {
        var path = await _service.SaveProfileImageAsync(CreateFile("avatar.jpeg", [4, 5]));

        Assert.StartsWith("/uploads/profiles/", path);
        Assert.True(File.Exists(PhysicalPath(path)));
    }

    [Fact]
    public async Task SaveFoodImageAsync_RejectsUnsupportedExtension()
    {
        await Assert.ThrowsAsync<InvalidDataException>(() => _service.SaveFoodImageAsync(CreateFile("meal.gif", [1])));
    }

    [Fact]
    public async Task SaveFoodImageAsync_RejectsEmptyFile()
    {
        await Assert.ThrowsAsync<InvalidDataException>(() => _service.SaveFoodImageAsync(CreateFile("meal.jpg", [])));
    }

    [Fact]
    public async Task SaveFoodImageAsync_RejectsFilesLargerThanFiveMegabytes()
    {
        var bytes = new byte[5 * 1024 * 1024 + 1];
        await Assert.ThrowsAsync<InvalidDataException>(() => _service.SaveFoodImageAsync(CreateFile("meal.png", bytes)));
    }

    [Fact]
    public async Task SaveFoodImageAsync_GeneratesUniqueNames()
    {
        var file = CreateFile("meal.jpg", [1]);

        var first = await _service.SaveFoodImageAsync(file);
        var second = await _service.SaveFoodImageAsync(file);

        Assert.NotEqual(first, second);
    }

    [Fact]
    public async Task DeleteProfileImageAsync_RemovesExistingImage()
    {
        var path = await _service.SaveProfileImageAsync(CreateFile("avatar.png", [7, 8]));

        await _service.DeleteProfileImageAsync(path);

        Assert.False(File.Exists(PhysicalPath(path)));
    }

    [Fact]
    public async Task DeleteImageAsync_NullPathIsSafe()
    {
        await _service.DeleteFoodImageAsync(null);
    }

    private static IFormFile CreateFile(string fileName, byte[] bytes)
    {
        var stream = new MemoryStream(bytes);
        return new FormFile(stream, 0, bytes.Length, "imageFile", fileName);
    }

    private string PhysicalPath(string relativePath) => Path.Combine(_root, relativePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true);
    }
}
