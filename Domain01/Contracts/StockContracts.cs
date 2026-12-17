using System.ComponentModel.DataAnnotations;
using Domain01.Model;

namespace Domain01.Contracts;

public sealed record IngredientDto(Guid Id, string Name, string Unit, decimal Stock, decimal? Minimum, int Revision);

public sealed class IngredientInput
{
    [Required(ErrorMessage = "Укажите наименование."), StringLength(120, ErrorMessage = "Не более 120 символов.")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "Выберите единицу измерения.")]
    public string Unit { get; set; } = "кг";
    public decimal Stock { get; set; }
    public decimal? Minimum { get; set; }
    public int Revision { get; set; }
}

public sealed record RecipeDto(Guid Id, string Name, int Revision, List<RecipeItemDto> Items);
public sealed record RecipeItemDto(Guid IngredientId, string IngredientName, string Unit, decimal Quantity);

public sealed class RecipeInput
{
    [Required(ErrorMessage = "Укажите название блюда."), StringLength(120, ErrorMessage = "Не более 120 символов.")]
    public string Name { get; set; } = "";

    [Required, MinLength(1, ErrorMessage = "Добавьте хотя бы один ингредиент."), MaxLength(Limits.MaxRecipeItems)]
    public List<RecipeItemInput> Items { get; set; } = [];
    public int Revision { get; set; }
}

public sealed class RecipeItemInput
{
    public Guid IngredientId { get; set; }
    public decimal Quantity { get; set; }
}

public sealed record WriteOffDto(Guid Id, Guid RecipeId, string RecipeName, int Portions, string Note,
    DateTime CreatedAtUtc, int Revision, List<RecipeItemDto> Items);

public sealed record WriteOffPreviewDto(string RecipeName, int Portions, List<PreviewItemDto> Items)
{
    public bool CanPost => Items.All(item => item.StockAfter >= 0 && item.StockAfter <= Limits.MaxQuantity);
}

public sealed record PreviewItemDto(string IngredientName, string Unit, decimal Quantity, decimal StockAfter);

public sealed class WriteOffInput
{
    public Guid RecipeId { get; set; }

    [Range(1, Limits.MaxPortions, ErrorMessage = "Укажите от 1 до 10 000 порций.")]
    public int Portions { get; set; } = 1;

    [StringLength(500, ErrorMessage = "Не более 500 символов.")]
    public string? Note { get; set; }
    public int Revision { get; set; }
    public int RecipeRevision { get; set; }
    public Guid? OperationId { get; set; }
}
