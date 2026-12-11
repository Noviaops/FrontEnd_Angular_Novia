using BORahaeHub.API.Authorization;
using BORahaeHub.API.Data;
using BORahaeHub.API.DTOs;
using BORahaeHub.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BORahaeHub.API.Controllers;

[ApiController]
[Route("api/todos")]
[Authorize]
public sealed class TodosController(ApplicationDbContext db) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = PermissionCatalog.Prefix + "todos.view")]
    public async Task<ActionResult<IReadOnlyList<TodoDto>>> GetAll(
        [FromQuery] string? status,
        CancellationToken cancellationToken)
    {
        var query = db.Todos.AsNoTracking().AsQueryable();
        if (!IsAdmin) query = query.Where(todo => todo.UserId == CurrentUserId);
        if (status == "done") query = query.Where(todo => todo.IsCompleted);
        if (status == "open") query = query.Where(todo => !todo.IsCompleted);
        var todos = await query.OrderByDescending(todo => todo.CreatedAt).ToListAsync(cancellationToken);
        return Ok(todos.Select(ToDto).ToArray());
    }

    [HttpGet("{id:int}")]
    [Authorize(Policy = PermissionCatalog.Prefix + "todos.view")]
    public async Task<ActionResult<TodoDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var todo = await db.Todos.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (todo is null || (!IsAdmin && todo.UserId != CurrentUserId)) return NotFound();
        return Ok(ToDto(todo));
    }

    [HttpPost]
    [Authorize(Policy = PermissionCatalog.Prefix + "todos.create")]
    public async Task<ActionResult<TodoDto>> Create(SaveTodoRequest request, CancellationToken cancellationToken)
    {
        var todo = new ArmyTodo { UserId = CurrentUserId };
        Apply(todo, request);
        db.Todos.Add(todo);
        await db.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = todo.Id }, ToDto(todo));
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = PermissionCatalog.Prefix + "todos.update")]
    public async Task<ActionResult<TodoDto>> Update(int id, SaveTodoRequest request, CancellationToken cancellationToken)
    {
        var todo = await db.Todos.SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (todo is null || (!IsAdmin && todo.UserId != CurrentUserId)) return NotFound();
        Apply(todo, request);
        todo.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return Ok(ToDto(todo));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = PermissionCatalog.Prefix + "todos.delete")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var todo = await db.Todos.SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (todo is null || (!IsAdmin && todo.UserId != CurrentUserId)) return NotFound();
        db.Todos.Remove(todo);
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private static void Apply(ArmyTodo todo, SaveTodoRequest request)
    {
        todo.Title = request.Title.Trim();
        todo.Category = request.Category.Trim();
        todo.Description = request.Description?.Trim();
        todo.IsCompleted = request.IsCompleted;
        todo.DueDate = request.DueDate;
    }

    private static TodoDto ToDto(ArmyTodo todo) =>
        new(todo.Id, todo.Title, todo.Category, todo.Description, todo.IsCompleted, todo.DueDate);
}
