namespace Domain01.Model;

public sealed class Ingredient
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string NormalizedName { get; set; } = "";
    public string Unit { get; set; } = "";
    public decimal Stock { get; set; }
    public decimal? Minimum { get; set; }
    public int Revision { get; set; }

    public void ValidateAdjustment(decimal difference)
    {
        var balance = Stock + difference;
        if (balance < 0)
            throw DomainException.Conflict($"Недостаточно ингредиента «{Name}»: остаток {Stock:0.###} {Unit}, требуется {-difference:0.###} {Unit}.");
        if (balance > Limits.MaxQuantity)
            throw DomainException.Conflict($"Остаток ингредиента «{Name}» превысит допустимый предел.");
    }

    public void AdjustStock(decimal difference)
    {
        ValidateAdjustment(difference);
        Stock += difference;
        Revision++;
    }
}
