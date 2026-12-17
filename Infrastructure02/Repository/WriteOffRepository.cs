using Domain01.Contracts;
using Domain01.Model;
using Infrastructure02.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure02.Repository;

public sealed class WriteOffRepository(StockContext db)
{
    public async Task<List<WriteOffDto>> GetAllAsync(CancellationToken ct)
    {
        var rows = await WithItems().AsNoTracking().OrderByDescending(item => item.CreatedAtUtc).ToListAsync(ct);
        return rows.Select(ToDto).ToList();
    }

    public async Task<WriteOffDto> GetAsync(Guid id, CancellationToken ct) => ToDto(await FindAsync(id, ct));

    public async Task<WriteOffPreviewDto> PreviewAsync(WriteOffInput input, Guid? id, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var row = id is Guid existingId ? await FindAsync(existingId, ct) : new WriteOff();
        CheckRevision(row, input);
        var recipe = await FindRecipeAsync(input, ct);
        var changes = CalculateChanges(row, recipe, input.Portions);
        return new(recipe.Name, input.Portions, changes.Select(change =>
            new PreviewItemDto(change.Ingredient.Name, change.Ingredient.Unit, change.NewQuantity,
                change.Ingredient.Stock + change.Difference)).ToList());
    }

    public async Task<WriteOffDto> CreateAsync(WriteOffInput input, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var id = input.OperationId ?? Guid.NewGuid();
        if (id == Guid.Empty)
            throw DomainException.Invalid("Некорректный идентификатор операции.");
        var existing = await WithItems().SingleOrDefaultAsync(row => row.Id == id, ct);
        if (existing is not null)
        {
            if (existing.RecipeId == input.RecipeId && existing.Portions == input.Portions && existing.Note == (input.Note?.Trim() ?? ""))
                return ToDto(existing);
            throw DomainException.Conflict("Этот идентификатор списания уже использован для другой операции.");
        }

        var row = new WriteOff { Id = id, CreatedAtUtc = DateTime.UtcNow };
        await ApplyAsync(row, input, ct);
        db.WriteOffs.Add(row);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return ToDto(row);
    }

    public async Task<WriteOffDto> UpdateAsync(Guid id, WriteOffInput input, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var row = await FindAsync(id, ct);
        await ApplyAsync(row, input, ct);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return ToDto(row);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var row = await FindAsync(id, ct);
        foreach (var item in row.Items)
            item.Ingredient.ValidateAdjustment(item.Quantity);
        foreach (var item in row.Items)
            item.Ingredient.AdjustStock(item.Quantity);

        db.WriteOffs.Remove(row);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    private static void CheckRevision(WriteOff row, WriteOffInput input)
    {
        if (row.Revision != input.Revision)
            throw DomainException.Conflict("Операция изменилась. Откройте её заново.");
    }

    private async Task ApplyAsync(WriteOff row, WriteOffInput input, CancellationToken ct)
    {
        CheckRevision(row, input);
        var recipe = await FindRecipeAsync(input, ct);
        var changes = CalculateChanges(row, recipe, input.Portions);
        // Откат SQLite не отменяет изменения объектов, отслеживаемых EF Core.
        foreach (var change in changes)
            change.Ingredient.ValidateAdjustment(change.Difference);

        var lines = row.Items.ToDictionary(item => item.IngredientId);

        foreach (var change in changes)
        {
            if (change.Difference != 0)
                change.Ingredient.AdjustStock(change.Difference);
            if (change.NewQuantity == 0)
            {
                var previous = lines[change.Ingredient.Id];
                row.Items.Remove(previous);
                db.Remove(previous);
                continue;
            }
            if (!lines.TryGetValue(change.Ingredient.Id, out var item))
            {
                item = new WriteOffItem { IngredientId = change.Ingredient.Id, Ingredient = change.Ingredient };
                row.Items.Add(item);
            }
            item.IngredientName = change.Ingredient.Name;
            item.Unit = change.Ingredient.Unit;
            item.Quantity = change.NewQuantity;
        }

        row.RecipeId = recipe.Id;
        row.Recipe = recipe;
        row.RecipeName = recipe.Name;
        row.Portions = input.Portions;
        row.Note = input.Note?.Trim() ?? "";
        row.Revision++;
    }

    private async Task<Recipe> FindRecipeAsync(WriteOffInput input, CancellationToken ct)
    {
        if (input.RecipeId == Guid.Empty)
            throw DomainException.Invalid("Выберите техкарту.");
        if (input.Portions is < 1 or > Limits.MaxPortions)
            throw DomainException.Invalid("Укажите от 1 до 10 000 порций.");

        var recipe = await db.Recipes.Include(row => row.Items).ThenInclude(item => item.Ingredient)
            .SingleOrDefaultAsync(row => row.Id == input.RecipeId, ct)
            ?? throw DomainException.Missing("Техкарта не найдена. Списание без техкарты недоступно.");
        if (recipe.Revision != input.RecipeRevision)
            throw DomainException.Conflict("Техкарта изменилась. Обновите список техкарт и повторите расчёт.");
        if (recipe.Items.Count == 0)
            throw DomainException.Conflict("В техкарте нет ингредиентов.");

        return recipe;
    }

    private static List<StockChange> CalculateChanges(WriteOff row, Recipe recipe, int portions)
    {
        var changes = row.Items.ToDictionary(item => item.IngredientId,
            item => new StockChange(item.Ingredient, item.Quantity, 0));
        foreach (var item in recipe.Items)
        {
            var previous = changes.GetValueOrDefault(item.IngredientId)?.OldQuantity ?? 0;
            changes[item.IngredientId] = new(item.Ingredient, previous, item.Quantity * portions);
        }
        return changes.Values.OrderBy(change => change.Ingredient.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    private IQueryable<WriteOff> WithItems() => db.WriteOffs.Include(row => row.Items).ThenInclude(item => item.Ingredient);

    private async Task<WriteOff> FindAsync(Guid id, CancellationToken ct) =>
        await WithItems().SingleOrDefaultAsync(row => row.Id == id, ct)
        ?? throw DomainException.Missing("Списание не найдено.");

    private static WriteOffDto ToDto(WriteOff row) => new(row.Id, row.RecipeId, row.RecipeName, row.Portions,
        row.Note, row.CreatedAtUtc, row.Revision,
        row.Items.OrderBy(item => item.IngredientName, StringComparer.CurrentCultureIgnoreCase)
            .Select(item => new RecipeItemDto(item.IngredientId, item.IngredientName, item.Unit, item.Quantity)).ToList());

    private sealed record StockChange(Ingredient Ingredient, decimal OldQuantity, decimal NewQuantity)
    {
        public decimal Difference => OldQuantity - NewQuantity;
    }
}
