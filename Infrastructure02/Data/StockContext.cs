using Domain01.Model;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure02.Data;

public sealed class StockContext(DbContextOptions<StockContext> options) : DbContext(options)
{
    public DbSet<Ingredient> Ingredients => Set<Ingredient>();
    public DbSet<Recipe> Recipes => Set<Recipe>();
    public DbSet<WriteOff> WriteOffs => Set<WriteOff>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        var ingredients = model.Entity<Ingredient>();
        ingredients.HasIndex(item => item.NormalizedName).IsUnique();
        ingredients.Property(item => item.Name).HasMaxLength(120);
        ingredients.Property(item => item.NormalizedName).HasMaxLength(120);
        ingredients.Property(item => item.Unit).HasMaxLength(4);
        ingredients.Property(item => item.Revision).IsConcurrencyToken();

        var recipes = model.Entity<Recipe>();
        recipes.HasIndex(item => item.NormalizedName).IsUnique();
        recipes.Property(item => item.Name).HasMaxLength(120);
        recipes.Property(item => item.NormalizedName).HasMaxLength(120);
        recipes.Property(item => item.Revision).IsConcurrencyToken();
        recipes.HasMany(item => item.Items).WithOne().HasForeignKey(item => item.RecipeId).OnDelete(DeleteBehavior.Cascade);
        model.Entity<RecipeItem>().HasKey(item => new { item.RecipeId, item.IngredientId });
        model.Entity<RecipeItem>().HasOne(item => item.Ingredient).WithMany().OnDelete(DeleteBehavior.Restrict);

        var writeOffs = model.Entity<WriteOff>();
        writeOffs.HasIndex(item => item.CreatedAtUtc);
        writeOffs.Property(item => item.RecipeName).HasMaxLength(120);
        writeOffs.Property(item => item.Note).HasMaxLength(500);
        writeOffs.Property(item => item.Revision).IsConcurrencyToken();
        writeOffs.Property(item => item.CreatedAtUtc)
            .HasConversion(value => value, value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
        writeOffs.HasOne(item => item.Recipe).WithMany().OnDelete(DeleteBehavior.Restrict);
        writeOffs.HasMany(item => item.Items).WithOne().HasForeignKey(item => item.WriteOffId).OnDelete(DeleteBehavior.Cascade);
        model.Entity<WriteOffItem>().HasKey(item => new { item.WriteOffId, item.IngredientId });
        model.Entity<WriteOffItem>().HasOne(item => item.Ingredient).WithMany().OnDelete(DeleteBehavior.Restrict);

        DemoData.Configure(model);
    }
}
