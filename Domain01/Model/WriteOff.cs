namespace Domain01.Model;

public sealed class WriteOff
{
    public Guid Id { get; set; }
    public Guid RecipeId { get; set; }
    public Recipe Recipe { get; set; } = null!;
    public string RecipeName { get; set; } = "";
    public int Portions { get; set; }
    public string Note { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; }
    public int Revision { get; set; }
    public List<WriteOffItem> Items { get; set; } = [];
}

public sealed class WriteOffItem
{
    public Guid WriteOffId { get; set; }
    public Guid IngredientId { get; set; }
    public Ingredient Ingredient { get; set; } = null!;
    public string IngredientName { get; set; } = "";
    public string Unit { get; set; } = "";
    public decimal Quantity { get; set; }
}
