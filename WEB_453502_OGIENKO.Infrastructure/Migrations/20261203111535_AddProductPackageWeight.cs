using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WEB_453502_OGIENKO.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddProductPackageWeight : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal?>(
                name: "weight_grams",
                table: "product",
                type: "numeric(8,2)",
                precision: 8,
                scale: 2,
                nullable: true);

            migrationBuilder.Sql("UPDATE product SET weight_grams = 100 WHERE weight_grams IS NULL;");

            migrationBuilder.AlterColumn<decimal>(
                name: "weight_grams",
                table: "product",
                type: "numeric(8,2)",
                precision: 8,
                scale: 2,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(8,2)",
                oldPrecision: 8,
                oldScale: 2,
                oldNullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "weight_grams",
                table: "product");
        }
    }
}
