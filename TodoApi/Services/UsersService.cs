using Microsoft.Extensions.Options;
using MongoDB.Driver;
using TodoApi.Models;

namespace TodoApi.Services;

public class UsersService
{
    private readonly IMongoCollection<User> _usersCollection;

    public UsersService(IOptions<TodoDatabaseSettings> todoDbSettings)
    {
        var mongoClient = new MongoClient(todoDbSettings.Value.ConnectionString);
        var mongoDatabase = mongoClient.GetDatabase(todoDbSettings.Value.DatabaseName);
        _usersCollection = mongoDatabase.GetCollection<User>(
            todoDbSettings.Value.UsersCollectionName);
    }

    public async Task<User?> GetByUsernameAsync(string username) =>
        await _usersCollection.Find(x => x.Username == username).FirstOrDefaultAsync();

    public async Task CreateAsync(User newUser) =>
        await _usersCollection.InsertOneAsync(newUser);
}
