using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TodoApi.Models;
using TodoApi.Services;

namespace TodoApi.Controllers;

[Route("api/[controller]")]
[ApiController]
[Authorize]
public class TodoItemsController : ControllerBase
{
    private readonly TodoItemsService _todoItemsService;

    public TodoItemsController(TodoItemsService todoItemsService)
    {
        _todoItemsService = todoItemsService;
    }

    // GET: api/TodoItems
    [HttpGet]
    public async Task<List<TodoItem>> GetTodoItems() =>
        await _todoItemsService.GetAsync();

    // GET: api/TodoItems/{id}
    [HttpGet("{id:length(24)}")]
    public async Task<ActionResult<TodoItem>> GetTodoItem(string id)
    {
        var todoItem = await _todoItemsService.GetAsync(id);

        if (todoItem is null)
        {
            return NotFound();
        }

        return todoItem;
    }

    // POST: api/TodoItems
    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> PostTodoItem(TodoItem newTodoItem)
    {
        await _todoItemsService.CreateAsync(newTodoItem);

        return CreatedAtAction(nameof(GetTodoItem), new { id = newTodoItem.Id }, newTodoItem);
    }

    // PUT: api/TodoItems/{id}
    [HttpPut("{id:length(24)}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> PutTodoItem(string id, TodoItem updatedTodoItem)
    {
        var todoItem = await _todoItemsService.GetAsync(id);

        if (todoItem is null)
        {
            return NotFound();
        }

        updatedTodoItem.Id = todoItem.Id;
        await _todoItemsService.UpdateAsync(id, updatedTodoItem);

        return NoContent();
    }

    // DELETE: api/TodoItems/{id}
    [HttpDelete("{id:length(24)}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteTodoItem(string id)
    {
        var todoItem = await _todoItemsService.GetAsync(id);

        if (todoItem is null)
        {
            return NotFound();
        }

        await _todoItemsService.RemoveAsync(id);

        return NoContent();
    }
}
