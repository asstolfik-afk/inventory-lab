using Domain01.Model;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure02.Data;

public static class DemoData
{
    public static void Configure(ModelBuilder model)
    {
        var chicken = Ingredient(1, "Куриное филе", "кг", 8, 2);
        var salad = Ingredient(2, "Салат ромэн", "кг", 3.8m, 1);
        var sauce = Ingredient(3, "Соус цезарь", "кг", 0.6m, 0.75m);
        var cheese = Ingredient(4, "Пармезан", "кг", 1.2m, 0.3m);
        var milk = Ingredient(5, "Молоко", "л", 6, 2);
        var coffee = Ingredient(6, "Кофе в зёрнах", "кг", 2.4m, 0.5m);
        var croutons = Ingredient(7, "Сухарики", "кг", 1.5m, null);
        var cups = Ingredient(8, "Стакан 300 мл", "шт", 48, 10);

        model.Entity<Ingredient>().HasData(chicken, salad, sauce, cheese, milk, coffee, croutons, cups);
        Recipe(model, 21, "Цезарь с курицей", (chicken, 0.120m), (salad, 0.085m), (sauce, 0.035m), (cheese, 0.020m), (croutons, 0.025m));
        Recipe(model, 22, "Капучино 300 мл", (milk, 0.230m), (coffee, 0.018m), (cups, 1m));
        Recipe(model, 23, "Куриное филе гриль", (chicken, 0.180m));
    }

    private static Ingredient Ingredient(int id, string name, string unit, decimal stock, decimal? minimum) => new()
    {
        Id = Id(id), Name = name, NormalizedName = name.ToUpperInvariant(),
        Unit = unit, Stock = stock, Minimum = minimum, Revision = 1,
    };

    private static void Recipe(ModelBuilder model, int id, string name, params (Ingredient Ingredient, decimal Quantity)[] items)
    {
        var recipeId = Id(id);
        model.Entity<Recipe>().HasData(new { Id = recipeId, Name = name, NormalizedName = name.ToUpperInvariant(), Revision = 1 });
        model.Entity<RecipeItem>().HasData(items.Select(item => new
        {
            RecipeId = recipeId, IngredientId = item.Ingredient.Id, item.Quantity,
        }).ToArray());
    }

    private static Guid Id(int value) => new(value, 0, 0, new byte[8]);
}
