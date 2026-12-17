namespace Domain01.Model;

public static class Limits
{
    public const decimal MaxQuantity = 1_000_000m;
    public const int MaxPortions = 10_000;
    public const int MaxRecipeItems = 100;
    public static IReadOnlyList<string> Units { get; } = Array.AsReadOnly(new[] { "кг", "г", "л", "мл", "шт" });

    public static void ValidateQuantity(decimal value, string field, bool allowZero = true)
    {
        if (value < 0 || (!allowZero && value == 0) || value > MaxQuantity || decimal.Round(value, 3) != value)
            throw DomainException.Invalid($"{field}: допустимо число до 1 000 000 с точностью до трёх знаков после запятой.");
    }
}
