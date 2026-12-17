using Domain01.Contracts;
using Domain01.Model;
using Infrastructure02.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure02.Repository;

public sealed class RecipeRepository(StockContext db)
{
    public async Task<List<RecipeDto>> GetAllAsync(CancellationToken ct)
    {
        var rows = await WithItems().AsNoTracking().ToListAsync(ct);
        return rows.OrderBy(row => row.Name, StringComparer.CurrentCultureIgnoreCase).Select(ToDto).ToList();
    }

    public async Task<RecipeDto> GetAsync(Guid id, CancellationToken ct) => ToDto(await FindAsync(id, ct));

    public async Task<RecipeDto> CreateAsync(RecipeInput input, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var row = new Recipe { Id = Guid.NewGuid() };
        await ApplyAsync(row, input, ct);
        db.Recipes.Add(row);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return ToDto(row);
    }

    public async Task<RecipeDto> UpdateAsync(Guid id, RecipeInput input, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var row = await FindAsync(id, ct);
        if (row.Revision != input.Revision)
            throw DomainException.Conflict("Техкарта изменилась. Откройте её заново.");

        await ApplyAsync(row, input, ct);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return ToDto(row);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var row = await FindAsync(id, ct);
        if (await db.WriteOffs.AnyAsync(item => item.RecipeId == id, ct))
            throw DomainException.Conflict("По этой техкарте есть записи в журнале списаний.");

        db.Recipes.Remove(row);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    private async Task ApplyAsync(Recipe row, RecipeInput input, CancellationToken ct)
    {
        var name = input.Name.Trim();
        if (name.Length == 0)
            throw DomainException.Invalid("Укажите название блюда.");
        if (input.Items.Count is < 1 or > Limits.MaxRecipeItems || input.Items.Any(item => item is null || item.IngredientId == Guid.Empty))
            throw DomainException.Invalid("Укажите ингредиенты техкарты в каждой строке.");
        var ids = input.Items.Select(item => item.IngredientId).ToHashSet();
        if (ids.Count != input.Items.Count)
            throw DomainException.Invalid("В техкарте ингредиент указывается один раз.");

        var key = name.ToUpperInvariant();
        if (await db.Recipes.AnyAsync(item => item.NormalizedName == key && item.Id != row.Id, ct))
            throw DomainException.Conflict("Техкарта с таким названием уже есть.");
        var ingredients = await db.Ingredients.Where(item => ids.Contains(item.Id)).ToDictionaryAsync(item => item.Id, ct);
        if (ingredients.Count != ids.Count)
            throw DomainException.Invalid("Один из ингредиентов больше не существует.");

        foreach (var item in input.Items)
            Limits.ValidateQuantity(item.Quantity, "Расход на порцию", allowZero: false);
        foreach (var item in row.Items.Where(item => !ids.Contains(item.IngredientId)).ToArray())
        {
            row.Items.Remove(item);
            db.Remove(item);
        }

        var existing = row.Items.ToDictionary(item => item.IngredientId);
        foreach (var item in input.Items)
        {
            if (!existing.TryGetValue(item.IngredientId, out var line))
            {
                line = new RecipeItem { IngredientId = item.IngredientId, Ingredient = ingredients[item.IngredientId] };
                row.Items.Add(line);
            }
            line.Quantity = item.Quantity;
        }

        row.Name = name;
        row.NormalizedName = key;
        row.Revision++;
    }

    private IQueryable<Recipe> WithItems() => db.Recipes.Include(row => row.Items).ThenInclude(item => item.Ingredient);

    private async Task<Recipe> FindAsync(Guid id, CancellationToken ct) =>
        await WithItems().SingleOrDefaultAsync(row => row.Id == id, ct)
        ?? throw DomainException.Missing("Техкарта не найдена.");

    private static RecipeDto ToDto(Recipe row) => new(row.Id, row.Name, row.Revision,
        row.Items.OrderBy(item => item.Ingredient.Name, StringComparer.CurrentCultureIgnoreCase)
            .Select(item => new RecipeItemDto(item.IngredientId, item.Ingredient.Name, item.Ingredient.Unit, item.Quantity)).ToList());
}
