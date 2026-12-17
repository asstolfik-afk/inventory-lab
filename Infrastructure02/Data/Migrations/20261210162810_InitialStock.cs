using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Infrastructure02.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialStock : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Ingredients",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                    NormalizedName = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                    Unit = table.Column<string>(type: "TEXT", maxLength: 4, nullable: false),
                    Stock = table.Column<decimal>(type: "TEXT", nullable: false),
                    Minimum = table.Column<decimal>(type: "TEXT", nullable: true),
                    Revision = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Ingredients", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Recipes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                    NormalizedName = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                    Revision = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Recipes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RecipeItem",
                columns: table => new
                {
                    RecipeId = table.Column<Guid>(type: "TEXT", nullable: false),
                    IngredientId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Quantity = table.Column<decimal>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecipeItem", x => new { x.RecipeId, x.IngredientId });
                    table.ForeignKey(
                        name: "FK_RecipeItem_Ingredients_IngredientId",
                        column: x => x.IngredientId,
                        principalTable: "Ingredients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RecipeItem_Recipes_RecipeId",
                        column: x => x.RecipeId,
                        principalTable: "Recipes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "WriteOffs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    RecipeId = table.Column<Guid>(type: "TEXT", nullable: false),
                    RecipeName = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                    Portions = table.Column<int>(type: "INTEGER", nullable: false),
                    Note = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Revision = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WriteOffs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WriteOffs_Recipes_RecipeId",
                        column: x => x.RecipeId,
                        principalTable: "Recipes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "WriteOffItem",
                columns: table => new
                {
                    WriteOffId = table.Column<Guid>(type: "TEXT", nullable: false),
                    IngredientId = table.Column<Guid>(type: "TEXT", nullable: false),
                    IngredientName = table.Column<string>(type: "TEXT", nullable: false),
                    Unit = table.Column<string>(type: "TEXT", nullable: false),
                    Quantity = table.Column<decimal>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WriteOffItem", x => new { x.WriteOffId, x.IngredientId });
                    table.ForeignKey(
                        name: "FK_WriteOffItem_Ingredients_IngredientId",
                        column: x => x.IngredientId,
                        principalTable: "Ingredients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WriteOffItem_WriteOffs_WriteOffId",
                        column: x => x.WriteOffId,
                        principalTable: "WriteOffs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Ingredients",
                columns: new[] { "Id", "Minimum", "Name", "NormalizedName", "Revision", "Stock", "Unit" },
                values: new object[,]
                {
                    { new Guid("00000001-0000-0000-0000-000000000000"), 2m, "Куриное филе", "КУРИНОЕ ФИЛЕ", 1, 8m, "кг" },
                    { new Guid("00000002-0000-0000-0000-000000000000"), 1m, "Салат ромэн", "САЛАТ РОМЭН", 1, 3.8m, "кг" },
                    { new Guid("00000003-0000-0000-0000-000000000000"), 0.75m, "Соус цезарь", "СОУС ЦЕЗАРЬ", 1, 0.6m, "кг" },
                    { new Guid("00000004-0000-0000-0000-000000000000"), 0.3m, "Пармезан", "ПАРМЕЗАН", 1, 1.2m, "кг" },
                    { new Guid("00000005-0000-0000-0000-000000000000"), 2m, "Молоко", "МОЛОКО", 1, 6m, "л" },
                    { new Guid("00000006-0000-0000-0000-000000000000"), 0.5m, "Кофе в зёрнах", "КОФЕ В ЗЁРНАХ", 1, 2.4m, "кг" },
                    { new Guid("00000007-0000-0000-0000-000000000000"), null, "Сухарики", "СУХАРИКИ", 1, 1.5m, "кг" },
                    { new Guid("00000008-0000-0000-0000-000000000000"), 10m, "Стакан 300 мл", "СТАКАН 300 МЛ", 1, 48m, "шт" }
                });

            migrationBuilder.InsertData(
                table: "Recipes",
                columns: new[] { "Id", "Name", "NormalizedName", "Revision" },
                values: new object[,]
                {
                    { new Guid("00000015-0000-0000-0000-000000000000"), "Цезарь с курицей", "ЦЕЗАРЬ С КУРИЦЕЙ", 1 },
                    { new Guid("00000016-0000-0000-0000-000000000000"), "Капучино 300 мл", "КАПУЧИНО 300 МЛ", 1 },
                    { new Guid("00000017-0000-0000-0000-000000000000"), "Куриное филе гриль", "КУРИНОЕ ФИЛЕ ГРИЛЬ", 1 }
                });

            migrationBuilder.InsertData(
                table: "RecipeItem",
                columns: new[] { "IngredientId", "RecipeId", "Quantity" },
                values: new object[,]
                {
                    { new Guid("00000001-0000-0000-0000-000000000000"), new Guid("00000015-0000-0000-0000-000000000000"), 0.120m },
                    { new Guid("00000002-0000-0000-0000-000000000000"), new Guid("00000015-0000-0000-0000-000000000000"), 0.085m },
                    { new Guid("00000003-0000-0000-0000-000000000000"), new Guid("00000015-0000-0000-0000-000000000000"), 0.035m },
                    { new Guid("00000004-0000-0000-0000-000000000000"), new Guid("00000015-0000-0000-0000-000000000000"), 0.020m },
                    { new Guid("00000007-0000-0000-0000-000000000000"), new Guid("00000015-0000-0000-0000-000000000000"), 0.025m },
                    { new Guid("00000005-0000-0000-0000-000000000000"), new Guid("00000016-0000-0000-0000-000000000000"), 0.230m },
                    { new Guid("00000006-0000-0000-0000-000000000000"), new Guid("00000016-0000-0000-0000-000000000000"), 0.018m },
                    { new Guid("00000008-0000-0000-0000-000000000000"), new Guid("00000016-0000-0000-0000-000000000000"), 1m },
                    { new Guid("00000001-0000-0000-0000-000000000000"), new Guid("00000017-0000-0000-0000-000000000000"), 0.180m }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Ingredients_NormalizedName",
                table: "Ingredients",
                column: "NormalizedName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RecipeItem_IngredientId",
                table: "RecipeItem",
                column: "IngredientId");

            migrationBuilder.CreateIndex(
                name: "IX_Recipes_NormalizedName",
                table: "Recipes",
                column: "NormalizedName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WriteOffItem_IngredientId",
                table: "WriteOffItem",
                column: "IngredientId");

            migrationBuilder.CreateIndex(
                name: "IX_WriteOffs_CreatedAtUtc",
                table: "WriteOffs",
                column: "CreatedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_WriteOffs_RecipeId",
                table: "WriteOffs",
                column: "RecipeId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RecipeItem");

            migrationBuilder.DropTable(
                name: "WriteOffItem");

            migrationBuilder.DropTable(
                name: "Ingredients");

            migrationBuilder.DropTable(
                name: "WriteOffs");

            migrationBuilder.DropTable(
                name: "Recipes");
        }
    }
}
