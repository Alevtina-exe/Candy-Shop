using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WEB_453502_OGIENKO.Infrastructure.Migrations
{
    /// <summary>
    /// Adds indexes whose definitions were introduced with the current commerce model.
    /// The preceding AddCommerceEntities migration creates/renames all prerequisite tables.
    /// </summary>
    public partial class Edit : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_user_role_role_id",
                table: "user_role",
                column: "role_id");

            migrationBuilder.CreateIndex(
                name: "IX_order_status_history_changed_by_user_id",
                table: "order_status_history",
                column: "changed_by_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_order_item_product_id",
                table: "order_item",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "IX_cart_item_product_id",
                table: "cart_item",
                column: "product_id");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(name: "IX_user_role_role_id", table: "user_role");
            migrationBuilder.DropIndex(name: "IX_order_status_history_changed_by_user_id", table: "order_status_history");
            migrationBuilder.DropIndex(name: "IX_order_item_product_id", table: "order_item");
            migrationBuilder.DropIndex(name: "IX_cart_item_product_id", table: "cart_item");
        }
    }
}
