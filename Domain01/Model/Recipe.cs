namespace Domain01.Model;

public sealed class Recipe
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string NormalizedName { get; set; } = "";
    public int Revision { get; set; }
    public List<RecipeItem> Items { get; set; } = [];
}

public sealed class RecipeItem
{
    public Guid RecipeId { get; set; }
    public Guid IngredientId { get; set; }
    public Ingredient Ingredient { get; set; } = null!;
    public decimal Quantity { get; set; }
}
