using Domain01.Contracts;
using Domain01.Model;
using Infrastructure02.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure02.Repository;

public sealed class IngredientRepository(StockContext db)
{
    public async Task<List<IngredientDto>> GetAllAsync(CancellationToken ct)
    {
        var rows = await db.Ingredients.AsNoTracking().ToListAsync(ct);
        return rows.OrderBy(item => item.Name, StringComparer.CurrentCultureIgnoreCase).Select(ToDto).ToList();
    }

    public async Task<IngredientDto> GetAsync(Guid id, CancellationToken ct) => ToDto(await FindAsync(id, ct));

    public async Task<IngredientDto> CreateAsync(IngredientInput input, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var row = new Ingredient { Id = Guid.NewGuid() };
        await ApplyAsync(row, input, ct);
        db.Ingredients.Add(row);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return ToDto(row);
    }

    public async Task<IngredientDto> UpdateAsync(Guid id, IngredientInput input, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var row = await FindAsync(id, ct);
        if (row.Revision != input.Revision)
            throw DomainException.Conflict("Остаток или карточка ингредиента изменились. Откройте карточку заново.");
        if (row.Unit != input.Unit && (row.Stock != 0 || await IsUsedAsync(id, ct)))
            throw DomainException.Conflict("Единицу измерения можно изменить при нулевом остатке и отсутствии связанных записей.");

        await ApplyAsync(row, input, ct);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return ToDto(row);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var row = await FindAsync(id, ct);
        if (await IsUsedAsync(id, ct))
            throw DomainException.Conflict("Ингредиент используется в техкарте или журнале списаний.");
        if (row.Stock != 0)
            throw DomainException.Conflict("Удаление доступно при нулевом остатке.");

        db.Ingredients.Remove(row);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    private async Task ApplyAsync(Ingredient row, IngredientInput input, CancellationToken ct)
    {
        var name = input.Name.Trim();
        if (name.Length == 0)
            throw DomainException.Invalid("Укажите наименование ингредиента.");
        if (!Limits.Units.Contains(input.Unit))
            throw DomainException.Invalid("Выберите единицу измерения из справочника.");
        Limits.ValidateQuantity(input.Stock, "Остаток");
        if (input.Minimum is decimal minimum)
            Limits.ValidateQuantity(minimum, "Порог остатка");

        var key = name.ToUpperInvariant();
        if (await db.Ingredients.AnyAsync(item => item.NormalizedName == key && item.Id != row.Id, ct))
            throw DomainException.Conflict("Ингредиент с таким наименованием уже есть.");

        row.Name = name;
        row.NormalizedName = key;
        row.Unit = input.Unit;
        row.Stock = input.Stock;
        row.Minimum = input.Minimum;
        row.Revision++;
    }

    private async Task<bool> IsUsedAsync(Guid id, CancellationToken ct) =>
        await db.Set<RecipeItem>().AnyAsync(item => item.IngredientId == id, ct) ||
        await db.Set<WriteOffItem>().AnyAsync(item => item.IngredientId == id, ct);

    private async Task<Ingredient> FindAsync(Guid id, CancellationToken ct) =>
        await db.Ingredients.SingleOrDefaultAsync(item => item.Id == id, ct)
        ?? throw DomainException.Missing("Ингредиент не найден.");

    private static IngredientDto ToDto(Ingredient row) =>
        new(row.Id, row.Name, row.Unit, row.Stock, row.Minimum, row.Revision);
}
