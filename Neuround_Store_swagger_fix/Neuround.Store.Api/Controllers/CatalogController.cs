using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Neuround.Store.Api.Authorization;
using Neuround.Store.Api.Contracts;
using Neuround.Store.Api.Data;
using Neuround.Store.Api.Entities;
using Neuround.Store.Api.Inventory;
using Neuround.Store.Api.Services;

namespace Neuround.Store.Api.Controllers;

[ApiController]
public abstract class CatalogController<TEntity, TDto>(
    NeuroundStoreDbContext db, IAuditLogger audit) : ControllerBase
    where TEntity : class, ICatalogEntity, new()
    where TDto : class
{
    protected NeuroundStoreDbContext Db => db;

    protected abstract IQueryable<TEntity> Filter(
        IQueryable<TEntity> query, string? search, bool includeInactive);
    protected abstract TDto ToDto(TEntity entity);
    protected abstract void Apply(TDto dto, TEntity entity);

    /// <summary>Возвращает текст ошибки или null. current == null при создании.</summary>
    protected virtual Task<string?> ValidateAsync(TDto dto, TEntity? current, CancellationToken ct)
        => Task.FromResult<string?>(null);

    [HttpGet]
    [PermissionAuthorize(InventoryPermissions.CatalogView)]
    public async Task<ActionResult<PageResult<TDto>>> List(
        [FromQuery] string? search, [FromQuery] bool includeInactive = false,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 50,
        CancellationToken ct = default)
    {
        page = Math.Clamp(page, 1, 100_000);
        pageSize = Math.Clamp(pageSize, 1, 200);

        var query = Filter(db.Set<TEntity>().AsNoTracking(), search?.Trim(), includeInactive);
        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(x => x.Id)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);

        return new PageResult<TDto>(total, page, pageSize, items.Select(ToDto).ToList());
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [PermissionAuthorize(InventoryPermissions.CatalogView)]
    public async Task<ActionResult<TDto>> Get(int id, CancellationToken ct)
    {
        var entity = await db.Set<TEntity>().AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        return entity is null ? NotFound() : ToDto(entity);
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [PermissionAuthorize(InventoryPermissions.CatalogManage)]
    public async Task<ActionResult<TDto>> Create(TDto dto, CancellationToken ct)
    {
        if (await ValidateAsync(dto, null, ct) is { } error)
            return BadRequest(new { message = error });

        var entity = new TEntity();
        Apply(dto, entity);
        db.Add(entity);

        if (await SaveAsync("Create", entity, null, ct) is { } conflict)
            return conflict;

        return CreatedAtAction(nameof(Get), new { id = entity.Id }, ToDto(entity));
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [PermissionAuthorize(InventoryPermissions.CatalogManage)]
    public async Task<ActionResult<TDto>> Update(int id, TDto dto, CancellationToken ct)
    {
        var entity = await db.Set<TEntity>().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (entity is null)
            return NotFound();

        if (await ValidateAsync(dto, entity, ct) is { } error)
            return BadRequest(new { message = error });

        var oldValues = JsonSerializer.Serialize(ToDto(entity));
        Apply(dto, entity);

        if (await SaveAsync("Update", entity, oldValues, ct) is { } conflict)
            return conflict;

        return ToDto(entity);
    }

    // Изменение и запись аудита фиксируются одной транзакцией.
    private async Task<ActionResult?> SaveAsync(
        string action, TEntity entity, string? oldValues, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict(new { message = "Запись изменена другим пользователем. Обновите данные." });
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return Conflict(new { message = "Запись с таким кодом, артикулом или штрихкодом уже есть." });
        }

        var name = typeof(TEntity).Name;
        await audit.WriteLogAsync(new AuditLogEntry
        {
            Action = $"{name}.{action}",
            EntityType = name,
            EntityId = entity.Id.ToString(),
            OldValues = oldValues,
            NewValues = JsonSerializer.Serialize(ToDto(entity)),
            Result = "Success"
        });

        await transaction.CommitAsync(ct);
        return null;
    }

    protected static string? Clean(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
