namespace TodoApi.Models;

public class TodoDatabaseSettings
{
    public string ConnectionString { get; set; } = null!;
    public string DatabaseName { get; set; } = null!;
    public string TodoItemsCollectionName { get; set; } = null!;
    public string UsersCollectionName { get; set; } = null!;
}
