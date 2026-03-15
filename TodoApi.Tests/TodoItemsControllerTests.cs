using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Mongo2Go;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using TodoApi.Models;
using TodoApi.Services;

namespace TodoApi.Tests;

public class TodoItemsControllerTests : IDisposable
{
    private readonly MongoDbRunner _mongoRunner;
    private readonly WebApplicationFactory<Program> _factory;

    public TodoItemsControllerTests()
    {
        _mongoRunner = MongoDbRunner.Start();

        _factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    // Replace TodoDatabaseSettings with ephemeral MongoDB
                    services.Configure<TodoDatabaseSettings>(opts =>
                    {
                        opts.ConnectionString = _mongoRunner.ConnectionString;
                        opts.DatabaseName = "TestDb_" + Guid.NewGuid().ToString("N");
                        opts.TodoItemsCollectionName = "TodoItems";
                        opts.UsersCollectionName = "Users";
                    });

                    // Re-register services so they pick up the new settings
                    var todoDesc = services.SingleOrDefault(
                        d => d.ServiceType == typeof(TodoItemsService));
                    if (todoDesc != null) services.Remove(todoDesc);
                    services.AddSingleton<TodoItemsService>();

                    var usersDesc = services.SingleOrDefault(
                        d => d.ServiceType == typeof(UsersService));
                    if (usersDesc != null) services.Remove(usersDesc);
                    services.AddSingleton<UsersService>();
                });
            });
    }

    public void Dispose()
    {
        _factory.Dispose();
        _mongoRunner.Dispose();
    }

    private HttpClient CreateAnonymousClient() => _factory.CreateClient();

    private async Task<HttpClient> RegisterAndLogin(string role)
    {
        var client = _factory.CreateClient();
        var username = $"user_{Guid.NewGuid():N}";
        var password = "TestPassword123!";

        // Register
        var registerResponse = await client.PostAsJsonAsync("/api/auth/register",
            new { Username = username, Password = password, Role = role });
        registerResponse.EnsureSuccessStatusCode();

        // Login
        var loginResponse = await client.PostAsJsonAsync("/api/auth/login",
            new { Username = username, Password = password });
        loginResponse.EnsureSuccessStatusCode();

        var loginResult = await loginResponse.Content.ReadFromJsonAsync<JsonElement>();
        var token = loginResult.GetProperty("token").GetString();

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        return client;
    }

    // 1. Unauthenticated GET returns 401
    [Fact]
    public async Task GetTodoItems_Unauthenticated_Returns401()
    {
        var client = CreateAnonymousClient();
        var response = await client.GetAsync("/api/todoitems");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // 2. Authenticated User GET returns empty list
    [Fact]
    public async Task GetTodoItems_AsUser_ReturnsEmptyList()
    {
        var client = await RegisterAndLogin("User");
        var response = await client.GetAsync("/api/todoitems");

        response.EnsureSuccessStatusCode();
        var items = await response.Content.ReadFromJsonAsync<List<TodoItem>>();
        Assert.NotNull(items);
        Assert.Empty(items);
    }

    // 3. Admin POST returns Created
    [Fact]
    public async Task PostTodoItem_AsAdmin_ReturnsCreated()
    {
        var client = await RegisterAndLogin("Admin");
        var newItem = new { Name = "Test item", IsComplete = false };

        var response = await client.PostAsJsonAsync("/api/todoitems", newItem);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<TodoItem>();
        Assert.NotNull(created);
        Assert.Equal("Test item", created.Name);
        Assert.False(created.IsComplete);
        Assert.False(string.IsNullOrEmpty(created.Id));
    }

    // 4. User POST returns Forbidden
    [Fact]
    public async Task PostTodoItem_AsUser_ReturnsForbidden()
    {
        var client = await RegisterAndLogin("User");
        var newItem = new { Name = "Test item", IsComplete = false };

        var response = await client.PostAsJsonAsync("/api/todoitems", newItem);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    // 5. User GET single item returns item
    [Fact]
    public async Task GetTodoItem_AsUser_ReturnsItem()
    {
        var adminClient = await RegisterAndLogin("Admin");
        var newItem = new { Name = "Get test", IsComplete = false };
        var postResponse = await adminClient.PostAsJsonAsync("/api/todoitems", newItem);
        var created = await postResponse.Content.ReadFromJsonAsync<TodoItem>();

        var userClient = await RegisterAndLogin("User");
        var response = await userClient.GetAsync($"/api/todoitems/{created!.Id}");

        response.EnsureSuccessStatusCode();
        var item = await response.Content.ReadFromJsonAsync<TodoItem>();
        Assert.NotNull(item);
        Assert.Equal("Get test", item.Name);
    }

    // 6. Admin PUT updates item
    [Fact]
    public async Task PutTodoItem_AsAdmin_UpdatesItem()
    {
        var client = await RegisterAndLogin("Admin");
        var newItem = new { Name = "Before update", IsComplete = false };
        var postResponse = await client.PostAsJsonAsync("/api/todoitems", newItem);
        var created = await postResponse.Content.ReadFromJsonAsync<TodoItem>();

        var updated = new { Name = "After update", IsComplete = true };
        var putResponse = await client.PutAsJsonAsync(
            $"/api/todoitems/{created!.Id}", updated);
        Assert.Equal(HttpStatusCode.NoContent, putResponse.StatusCode);

        var getResponse = await client.GetAsync($"/api/todoitems/{created.Id}");
        var result = await getResponse.Content.ReadFromJsonAsync<TodoItem>();
        Assert.NotNull(result);
        Assert.Equal("After update", result.Name);
        Assert.True(result.IsComplete);
    }

    // 7. Admin DELETE removes item
    [Fact]
    public async Task DeleteTodoItem_AsAdmin_RemovesItem()
    {
        var client = await RegisterAndLogin("Admin");
        var newItem = new { Name = "To delete", IsComplete = false };
        var postResponse = await client.PostAsJsonAsync("/api/todoitems", newItem);
        var created = await postResponse.Content.ReadFromJsonAsync<TodoItem>();

        var deleteResponse = await client.DeleteAsync($"/api/todoitems/{created!.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        var getResponse = await client.GetAsync($"/api/todoitems/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
    }

    // 8. User DELETE returns Forbidden
    [Fact]
    public async Task DeleteTodoItem_AsUser_ReturnsForbidden()
    {
        var adminClient = await RegisterAndLogin("Admin");
        var newItem = new { Name = "No delete", IsComplete = false };
        var postResponse = await adminClient.PostAsJsonAsync("/api/todoitems", newItem);
        var created = await postResponse.Content.ReadFromJsonAsync<TodoItem>();

        var userClient = await RegisterAndLogin("User");
        var deleteResponse = await userClient.DeleteAsync($"/api/todoitems/{created!.Id}");
        Assert.Equal(HttpStatusCode.Forbidden, deleteResponse.StatusCode);
    }

    // 9. GET non-existent item returns NotFound
    [Fact]
    public async Task GetTodoItem_NotFound()
    {
        var client = await RegisterAndLogin("User");
        var response = await client.GetAsync("/api/todoitems/507f1f77bcf86cd799439011");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // 10. Unauthenticated POST returns 401
    [Fact]
    public async Task PostTodoItem_Unauthenticated_Returns401()
    {
        var client = CreateAnonymousClient();
        var newItem = new { Name = "Test", IsComplete = false };
        var response = await client.PostAsJsonAsync("/api/todoitems", newItem);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
