using Domain01.Contracts;
using Domain01.Model;
using Infrastructure02.Data;
using Infrastructure02.Repository;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Tests05;

public sealed class StockRepositoryTests : IAsyncLifetime
{
    private static readonly CancellationToken Ct = CancellationToken.None;
    private readonly string _database = Path.Combine(Path.GetTempPath(), $"inventory-{Guid.NewGuid():N}.sqlite");

    public async Task InitializeAsync()
    {
        await using var db = OpenDatabase();
        await db.Database.MigrateAsync(Ct);
    }

    public Task DisposeAsync()
    {
        File.Delete(_database);
        return Task.CompletedTask;
    }

    [Fact]
    public async Task IngredientsAndRecipesSupportCrud()
    {
        await using var db = OpenDatabase();
        var ingredients = new IngredientRepository(db);
        var recipes = new RecipeRepository(db);
        var flour = await ingredients.CreateAsync(new() { Name = " Мука ", Unit = "кг" }, Ct);
        Assert.Equal("Мука", (await ingredients.GetAsync(flour.Id, Ct)).Name);
        var revised = await ingredients.UpdateAsync(flour.Id, new() { Name = "Мука высшего сорта", Unit = "кг", Revision = flour.Revision }, Ct);
        var coffee = Assert.Single(await ingredients.GetAllAsync(Ct), item => item.Name == "Кофе в зёрнах");

        var card = await recipes.CreateAsync(new()
        {
            Name = "Тестовая карта", Items = [new() { IngredientId = flour.Id, Quantity = 0.125m }],
        }, Ct);
        Assert.Equal(revised.Name, Assert.Single((await recipes.GetAsync(card.Id, Ct)).Items).IngredientName);
        var revisedCard = await recipes.UpdateAsync(card.Id, new()
        {
            Name = "Тестовая карта", Revision = card.Revision, Items = [new() { IngredientId = coffee.Id, Quantity = 0.020m }],
        }, Ct);
        Assert.Equal(coffee.Id, Assert.Single(revisedCard.Items).IngredientId);

        await recipes.DeleteAsync(card.Id, Ct);
        await ingredients.DeleteAsync(flour.Id, Ct);
        Assert.DoesNotContain(await recipes.GetAllAsync(Ct), row => row.Id == card.Id);
        Assert.DoesNotContain(await ingredients.GetAllAsync(Ct), row => row.Id == flour.Id);
    }

    [Fact]
    public async Task PreviewPostCorrectAndDeleteMaintainBalances()
    {
        var recipe = await FindRecipeAsync("Капучино 300 мл");
        var original = await SnapshotAsync();
        var input = new WriteOffInput { RecipeId = recipe.Id, RecipeRevision = recipe.Revision, Portions = 2, OperationId = Guid.NewGuid() };
        await using var db = OpenDatabase();
        var repository = new WriteOffRepository(db);

        Assert.True((await repository.PreviewAsync(input, null, Ct)).CanPost);
        Assert.Equal(original, await SnapshotAsync());
        var posted = await repository.CreateAsync(input, Ct);
        Assert.Equal(posted.Id, (await repository.CreateAsync(input, Ct)).Id);
        Assert.Single(await repository.GetAllAsync(Ct));
        var afterPost = await SnapshotAsync();
        foreach (var item in posted.Items)
            Assert.Equal(original[item.IngredientId] - item.Quantity, afterPost[item.IngredientId]);

        input.Portions = 1;
        input.Revision = posted.Revision;
        var corrected = await repository.UpdateAsync(posted.Id, input, Ct);
        var afterCorrection = await SnapshotAsync();
        foreach (var item in corrected.Items)
            Assert.Equal(original[item.IngredientId] - item.Quantity, afterCorrection[item.IngredientId]);
        Assert.Equal(1, (await repository.GetAsync(posted.Id, Ct)).Portions);

        await repository.DeleteAsync(posted.Id, Ct);
        Assert.Empty(await repository.GetAllAsync(Ct));
        Assert.Equal(original, await SnapshotAsync());
    }

    [Fact]
    public async Task ChangingRecipeReturnsOldIngredientsAndPostsNewOnes()
    {
        var originalRecipe = await FindRecipeAsync("Капучино 300 мл");
        var replacement = await FindRecipeAsync("Куриное филе гриль");
        var original = await SnapshotAsync();
        await using var db = OpenDatabase();
        var repository = new WriteOffRepository(db);
        var posted = await repository.CreateAsync(new() { RecipeId = originalRecipe.Id, RecipeRevision = originalRecipe.Revision }, Ct);
        var corrected = await repository.UpdateAsync(posted.Id, new()
        {
            RecipeId = replacement.Id, RecipeRevision = replacement.Revision, Revision = posted.Revision,
        }, Ct);

        var correction = Assert.Single(corrected.Items);
        Assert.Equal(Assert.Single(replacement.Items).IngredientId, correction.IngredientId);
        var after = await SnapshotAsync();
        foreach (var item in posted.Items)
            Assert.Equal(original[item.IngredientId], after[item.IngredientId]);
        Assert.Equal(original[correction.IngredientId] - correction.Quantity, after[correction.IngredientId]);
    }

    [Fact]
    public async Task InsufficientOrMissingRecipeLeavesDatabaseUnchanged()
    {
        var recipe = await FindRecipeAsync("Капучино 300 мл");
        var original = await SnapshotAsync();
        var input = new WriteOffInput { RecipeId = recipe.Id, RecipeRevision = recipe.Revision, Portions = 30 };
        await using var db = OpenDatabase();
        var repository = new WriteOffRepository(db);
        Assert.False((await repository.PreviewAsync(input, null, Ct)).CanPost);
        var insufficient = await Assert.ThrowsAsync<DomainException>(() => repository.CreateAsync(input, Ct));
        Assert.Equal(DomainError.Conflict, insufficient.Error);
        input.RecipeId = Guid.NewGuid();
        var missing = await Assert.ThrowsAsync<DomainException>(() => repository.CreateAsync(input, Ct));
        Assert.Equal(DomainError.Missing, missing.Error);

        Assert.Equal(original, await SnapshotAsync());
        Assert.Empty(await repository.GetAllAsync(Ct));
    }

    [Fact]
    public async Task ConcurrentOperationsCannotOverspendTheSameIngredient()
    {
        var recipe = await FindRecipeAsync("Капучино 300 мл");
        async Task<DomainError?> PostAsync()
        {
            await using var db = OpenDatabase();
            try
            {
                await new WriteOffRepository(db).CreateAsync(new() { RecipeId = recipe.Id, RecipeRevision = recipe.Revision, Portions = 20 }, Ct);
                return null;
            }
            catch (DomainException error)
            {
                return error.Error;
            }
        }

        var outcomes = await Task.WhenAll(Task.Run(PostAsync), Task.Run(PostAsync));
        Assert.Single(outcomes, error => error is null);
        Assert.Single(outcomes, error => error == DomainError.Conflict);
        var milk = Assert.Single(recipe.Items, item => item.IngredientName == "Молоко");
        Assert.Equal(1.40m, (await SnapshotAsync())[milk.IngredientId]);
    }

    [Fact]
    public async Task ChangedRecipeInvalidatesDraftAndOldOperationsKeepTheirSnapshot()
    {
        var recipe = await FindRecipeAsync("Куриное филе гриль");
        await using var db = OpenDatabase();
        var writeOffs = new WriteOffRepository(db);
        var input = new WriteOffInput { RecipeId = recipe.Id, RecipeRevision = recipe.Revision, Portions = 1 };
        var posted = await writeOffs.CreateAsync(input, Ct);
        var item = Assert.Single(recipe.Items);
        await new RecipeRepository(db).UpdateAsync(recipe.Id, new()
        {
            Name = "Филе с гриля", Revision = recipe.Revision,
            Items = [new() { IngredientId = item.IngredientId, Quantity = item.Quantity + 0.050m }],
        }, Ct);
        Assert.Equal(DomainError.Conflict, (await Assert.ThrowsAsync<DomainException>(() => writeOffs.CreateAsync(input, Ct))).Error);
        var saved = await writeOffs.GetAsync(posted.Id, Ct);
        Assert.Equal(recipe.Name, saved.RecipeName);
        Assert.Equal(item.Quantity, Assert.Single(saved.Items).Quantity);
    }

    [Fact]
    public async Task RejectedWriteOffDoesNotAffectRetryInSameContext()
    {
        var recipe = await FindRecipeAsync("Капучино 300 мл");
        var before = await SnapshotAsync();
        await using var db = OpenDatabase();
        var repository = new WriteOffRepository(db);
        var input = new WriteOffInput { RecipeId = recipe.Id, RecipeRevision = recipe.Revision, Portions = 30 };
        await Assert.ThrowsAsync<DomainException>(() => repository.CreateAsync(input, Ct));

        input.Portions = 1;
        await repository.CreateAsync(input, Ct);
        var after = await SnapshotAsync();
        foreach (var item in recipe.Items)
            Assert.Equal(before[item.IngredientId] - item.Quantity, after[item.IngredientId]);
    }

    [Fact]
    public async Task StaleCorrectionIsRejectedAtPreviewAndPosting()
    {
        var recipe = await FindRecipeAsync("Куриное филе гриль");
        await using var db = OpenDatabase();
        var repository = new WriteOffRepository(db);
        var input = new WriteOffInput { RecipeId = recipe.Id, RecipeRevision = recipe.Revision, Portions = 2 };
        var row = await repository.CreateAsync(input, Ct);
        input.Revision = row.Revision;
        input.Portions = 1;
        await repository.UpdateAsync(row.Id, input, Ct);
        var stock = await SnapshotAsync();

        input.Portions = 3;
        var preview = await Assert.ThrowsAsync<DomainException>(() => repository.PreviewAsync(input, row.Id, Ct));
        var update = await Assert.ThrowsAsync<DomainException>(() => repository.UpdateAsync(row.Id, input, Ct));
        Assert.Equal(DomainError.Conflict, preview.Error);
        Assert.Equal(DomainError.Conflict, update.Error);
        Assert.Equal(stock, await SnapshotAsync());
    }

    [Fact]
    public async Task ReusingOperationIdWithDifferentPortionsCannotChargeTwice()
    {
        var recipe = await FindRecipeAsync("Капучино 300 мл");
        await using var db = OpenDatabase();
        var repository = new WriteOffRepository(db);
        var input = new WriteOffInput
        {
            RecipeId = recipe.Id, RecipeRevision = recipe.Revision, Portions = 1, OperationId = Guid.NewGuid()
        };
        await repository.CreateAsync(input, Ct);
        var stock = await SnapshotAsync();
        input.Portions = 2;
        var error = await Assert.ThrowsAsync<DomainException>(() => repository.CreateAsync(input, Ct));
        Assert.Equal(DomainError.Conflict, error.Error);
        Assert.Single(await repository.GetAllAsync(Ct));
        Assert.Equal(stock, await SnapshotAsync());
    }

    private StockContext OpenDatabase()
    {
        var connectionString = new SqliteConnectionStringBuilder { DataSource = _database, ForeignKeys = true, Pooling = false }.ConnectionString;
        return new StockContext(new DbContextOptionsBuilder<StockContext>().UseSqlite(connectionString).Options);
    }

    private async Task<RecipeDto> FindRecipeAsync(string name)
    {
        await using var db = OpenDatabase();
        return Assert.Single(await new RecipeRepository(db).GetAllAsync(Ct), row => row.Name == name);
    }

    private async Task<Dictionary<Guid, decimal>> SnapshotAsync()
    {
        await using var db = OpenDatabase();
        return await db.Ingredients.OrderBy(item => item.Id).ToDictionaryAsync(item => item.Id, item => item.Stock, Ct);
    }
}
