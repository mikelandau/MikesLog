using System.Net;
using Microsoft.Extensions.DependencyInjection;
using MikesLog.Contracts;
using MikesLog.Data;
using MikesLog.Models;

namespace MikesLog.Tests.Endpoints;

public sealed class UsersEndpointTests : IDisposable
{
    private readonly TestWebApplicationFactory _factory = new();
    private readonly HttpClient _httpClient;

    public UsersEndpointTests()
    {
        _httpClient = _factory.CreateClient();

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Database.EnsureCreated();
    }

    public void Dispose()
    {
        _httpClient.Dispose();
        _factory.Dispose();
    }

    [Fact]
    public async Task GetUsers_WhenEmpty_ReturnsEmptyList()
    {
        var users = await _httpClient.GetFromJsonAsync<List<User>>("/users");

        Assert.NotNull(users);
        Assert.Empty(users);
    }

    [Fact]
    public async Task GetUser_WhenUserExists_ReturnsUser()
    {
        var expectedUser = new User
        {
            Name = "Dutch Shultz",
            Email = "dshultz@example.com"
        };

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Users.Add(expectedUser);
            await db.SaveChangesAsync();
        }

        var response = await _httpClient.GetAsync($"/users/{expectedUser.Id}");
        
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var user = await response.Content.ReadFromJsonAsync<User>();

        Assert.NotNull(user);
        Assert.Equal(expectedUser.Id, user.Id);
        Assert.Equal(expectedUser.Name, user.Name);
        Assert.Equal(expectedUser.Email, user.Email);
    }

    [Fact]
    public async Task GetUser_WhenUserDoesNotExist_ReturnsNotFound()
    {
        var response = await _httpClient.GetAsync("/users/1");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task PostUser_CreatesUserAndReturnsCreated()
    {
        var request = new CreateUserRequest("Abraham Landau", "alandau@example.com");
        
        var response = await _httpClient.PostAsJsonAsync("/users", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var addedUser = await response.Content.ReadFromJsonAsync<User>();

        Assert.NotNull(addedUser);
        Assert.Equal("Abraham Landau", addedUser.Name);
        Assert.Equal("alandau@example.com", addedUser.Email);
        Assert.Equal($"/users/{addedUser.Id}", response.Headers.Location?.OriginalString);

        // do another GET request to verify the created resource can be retrieved and matches the request data

        var getResponse = await _httpClient.GetAsync($"/users/{addedUser.Id}");

        // get the ID from the Location header to make sure it matches the returned object's ID

        var location = response.Headers.Location;
        Assert.NotNull(location);

        var idText = location.OriginalString.Split('/').Last();
        Assert.True(int.TryParse(idText, out var locationId));

        var retrievedUser = await getResponse.Content.ReadFromJsonAsync<User>();

        Assert.NotNull(retrievedUser);
        Assert.Equal(locationId, retrievedUser.Id);
        Assert.Equal(request.Name, retrievedUser.Name);
        Assert.Equal(request.Email, retrievedUser.Email);
    }

    [Fact]
    public async Task PutUser_UpdatesUserAndReturnsUpdated()
    {
        var userToUpdate = new User
        {
            Name = "Dutch Shultz",
            Email = "dshultz@example.com"
        };

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Users.Add(userToUpdate);
            await db.SaveChangesAsync();
        }

        var request = new UpdateUserRequest("Bugs Moran", "bmoran@example.com");

        var response = await _httpClient.PutAsJsonAsync($"/users/{userToUpdate.Id}", request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var updatedUser = await response.Content.ReadFromJsonAsync<User>();

        Assert.NotNull(updatedUser);
        Assert.Equal(userToUpdate.Id, updatedUser.Id);
        Assert.Equal(request.Name, updatedUser.Name);
        Assert.Equal(request.Email, updatedUser.Email);

        // do another GET request to verify the resource was modified and matches the request data

        var getResponse = await _httpClient.GetAsync($"/users/{userToUpdate.Id}");

        var retrievedUser = await getResponse.Content.ReadFromJsonAsync<User>();

        Assert.NotNull(retrievedUser);
        Assert.Equal(userToUpdate.Id, retrievedUser.Id);
        Assert.Equal(request.Name, retrievedUser.Name);
        Assert.Equal(request.Email, retrievedUser.Email);
    }

    [Fact]
    public async Task PutUser_WhenUserDoesNotExist_ReturnsNotFound()
    {
        var request = new UpdateUserRequest("Bugs Moran", "bmoran@example.com");

        var response = await _httpClient.PutAsJsonAsync("/users/1", request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task DeleteUser_WhenUserExists_ReturnsNoContent()
    {
        var userToDelete = new User
        {
            Name = "Dutch Shultz",
            Email = "dshultz@example.com"
        };

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Users.Add(userToDelete);
            await db.SaveChangesAsync();
        }

        var response = await _httpClient.DeleteAsync($"/users/{userToDelete.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        // Do another GET request to verify the User can't be found

        var getResponse = await _httpClient.GetAsync($"/users/{userToDelete.Id}");

        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
    }

    [Fact]
    public async Task DeleteUser_WhenUserDoesNotExist_ReturnsNotFound()
    {
        var response = await _httpClient.DeleteAsync("/users/1");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

}