using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DataAccessLayer.Migrations
{
    /// <inheritdoc />
    public partial class updateProductPriceOptionRelations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ProductPrice_ProductOption_ProductOptionId",
                table: "ProductPrice");

            migrationBuilder.DropForeignKey(
                name: "FK_ProductPrice_Teacher_TeacherId",
                table: "ProductPrice");

            migrationBuilder.AlterColumn<int>(
                name: "TeacherId",
                table: "ProductPrice",
                type: "integer",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<int>(
                name: "ProductOptionId",
                table: "ProductPrice",
                type: "integer",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AddForeignKey(
                name: "FK_ProductPrice_ProductOption_ProductOptionId",
                table: "ProductPrice",
                column: "ProductOptionId",
                principalTable: "ProductOption",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_ProductPrice_Teacher_TeacherId",
                table: "ProductPrice",
                column: "TeacherId",
                principalTable: "Teacher",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ProductPrice_ProductOption_ProductOptionId",
                table: "ProductPrice");

            migrationBuilder.DropForeignKey(
                name: "FK_ProductPrice_Teacher_TeacherId",
                table: "ProductPrice");

            migrationBuilder.AlterColumn<int>(
                name: "TeacherId",
                table: "ProductPrice",
                type: "integer",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "ProductOptionId",
                table: "ProductPrice",
                type: "integer",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_ProductPrice_ProductOption_ProductOptionId",
                table: "ProductPrice",
                column: "ProductOptionId",
                principalTable: "ProductOption",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ProductPrice_Teacher_TeacherId",
                table: "ProductPrice",
                column: "TeacherId",
                principalTable: "Teacher",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
