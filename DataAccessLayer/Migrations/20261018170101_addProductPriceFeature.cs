using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DataAccessLayer.Migrations
{
    /// <inheritdoc />
    public partial class addProductPriceFeature : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ProductFeatureId",
                table: "ProductPrice",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductPrice_ProductFeatureId",
                table: "ProductPrice",
                column: "ProductFeatureId");

            migrationBuilder.AddForeignKey(
                name: "FK_ProductPrice_ProductFeature_ProductFeatureId",
                table: "ProductPrice",
                column: "ProductFeatureId",
                principalTable: "ProductFeature",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ProductPrice_ProductFeature_ProductFeatureId",
                table: "ProductPrice");

            migrationBuilder.DropIndex(
                name: "IX_ProductPrice_ProductFeatureId",
                table: "ProductPrice");

            migrationBuilder.DropColumn(
                name: "ProductFeatureId",
                table: "ProductPrice");
        }
    }
}
