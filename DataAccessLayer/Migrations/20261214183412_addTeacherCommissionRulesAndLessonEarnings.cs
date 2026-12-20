using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace DataAccessLayer.Migrations
{
    /// <inheritdoc />
    public partial class addTeacherCommissionRulesAndLessonEarnings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "ClubShareAmount",
                table: "MemberPackageMovement",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EarningRuleCode",
                table: "MemberPackageMovement",
                type: "character varying(60)",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "LessonStartTimeAtUse",
                table: "MemberPackageMovement",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PerformingTeacherIdAtUse",
                table: "MemberPackageMovement",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ReferredByTeacherIdAtUse",
                table: "MemberPackageMovement",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TeacherCommissionRuleId",
                table: "MemberPackageMovement",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "TeacherShareAmount",
                table: "MemberPackageMovement",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "TeacherShareRate",
                table: "MemberPackageMovement",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "TeacherCommissionRule",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TeacherId = table.Column<int>(type: "integer", nullable: false),
                    RequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    Percentage = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: true),
                    CreatedByUserId = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeacherCommissionRule", x => x.Id);
                    table.CheckConstraint("CK_TeacherCommissionRule_Dates", "\"EndDate\" IS NULL OR \"EndDate\" > \"StartDate\"");
                    table.CheckConstraint("CK_TeacherCommissionRule_Percentage", "\"Percentage\" >= 0 AND \"Percentage\" <= 100");
                    table.ForeignKey(
                        name: "FK_TeacherCommissionRule_Teacher_TeacherId",
                        column: x => x.TeacherId,
                        principalTable: "Teacher",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TeacherCommissionRule_User_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "User",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MemberPackageMovement_TeacherCommissionRuleId",
                table: "MemberPackageMovement",
                column: "TeacherCommissionRuleId");

            migrationBuilder.CreateIndex(
                name: "IX_TeacherCommissionRule_CreatedByUserId",
                table: "TeacherCommissionRule",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_TeacherCommissionRule_RequestId",
                table: "TeacherCommissionRule",
                column: "RequestId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TeacherCommissionRule_TeacherId_StartDate",
                table: "TeacherCommissionRule",
                columns: new[] { "TeacherId", "StartDate" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_MemberPackageMovement_TeacherCommissionRule_TeacherCommissi~",
                table: "MemberPackageMovement",
                column: "TeacherCommissionRuleId",
                principalTable: "TeacherCommissionRule",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $guard$ BEGIN
                    IF EXISTS (SELECT 1 FROM "TeacherCommissionRule") OR EXISTS (SELECT 1 FROM "MemberPackageMovement" WHERE "EarningRuleCode" IS NOT NULL) THEN
                        RAISE EXCEPTION 'Hakediş veya oran geçmişi mevcut. Veri kaybini onlemek icin migration geri alinamaz.';
                    END IF;
                END $guard$;
                """);
            migrationBuilder.DropForeignKey(
                name: "FK_MemberPackageMovement_TeacherCommissionRule_TeacherCommissi~",
                table: "MemberPackageMovement");

            migrationBuilder.DropTable(
                name: "TeacherCommissionRule");

            migrationBuilder.DropIndex(
                name: "IX_MemberPackageMovement_TeacherCommissionRuleId",
                table: "MemberPackageMovement");

            migrationBuilder.DropColumn(
                name: "ClubShareAmount",
                table: "MemberPackageMovement");

            migrationBuilder.DropColumn(
                name: "EarningRuleCode",
                table: "MemberPackageMovement");

            migrationBuilder.DropColumn(
                name: "LessonStartTimeAtUse",
                table: "MemberPackageMovement");

            migrationBuilder.DropColumn(
                name: "PerformingTeacherIdAtUse",
                table: "MemberPackageMovement");

            migrationBuilder.DropColumn(
                name: "ReferredByTeacherIdAtUse",
                table: "MemberPackageMovement");

            migrationBuilder.DropColumn(
                name: "TeacherCommissionRuleId",
                table: "MemberPackageMovement");

            migrationBuilder.DropColumn(
                name: "TeacherShareAmount",
                table: "MemberPackageMovement");

            migrationBuilder.DropColumn(
                name: "TeacherShareRate",
                table: "MemberPackageMovement");
        }
    }
}
