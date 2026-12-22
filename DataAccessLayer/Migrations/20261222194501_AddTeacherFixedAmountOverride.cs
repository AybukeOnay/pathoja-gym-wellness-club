using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DataAccessLayer.Migrations
{
    /// <inheritdoc />
    public partial class AddTeacherFixedAmountOverride : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "FixedAmount",
                table: "TeacherEarningAgreement",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "FixedCurrencyId",
                table: "TeacherEarningAgreement",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_TeacherEarningAgreement_FixedCurrencyId",
                table: "TeacherEarningAgreement",
                column: "FixedCurrencyId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_TeacherAgreement_FixedAmount",
                table: "TeacherEarningAgreement",
                sql: "(\"FixedAmount\" IS NULL AND \"FixedCurrencyId\" IS NULL) OR (\"UseFixedRate\" AND \"FixedAmount\" IS NOT NULL AND \"FixedAmount\" >= 0 AND \"FixedCurrencyId\" IS NOT NULL)");

            migrationBuilder.AddForeignKey(
                name: "FK_TeacherEarningAgreement_Currency_FixedCurrencyId",
                table: "TeacherEarningAgreement",
                column: "FixedCurrencyId",
                principalTable: "Currency",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TeacherEarningAgreement_Currency_FixedCurrencyId",
                table: "TeacherEarningAgreement");

            migrationBuilder.DropIndex(
                name: "IX_TeacherEarningAgreement_FixedCurrencyId",
                table: "TeacherEarningAgreement");

            migrationBuilder.DropCheckConstraint(
                name: "CK_TeacherAgreement_FixedAmount",
                table: "TeacherEarningAgreement");

            migrationBuilder.DropColumn(
                name: "FixedAmount",
                table: "TeacherEarningAgreement");

            migrationBuilder.DropColumn(
                name: "FixedCurrencyId",
                table: "TeacherEarningAgreement");
        }
    }
}
