using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DataAccessLayer.Migrations
{
    /// <inheritdoc />
    public partial class addMemberRegistrationSource : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ReferralRecordedAt",
                table: "Member",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ReferredByTeacherId",
                table: "Member",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Member_ReferredByTeacherId",
                table: "Member",
                column: "ReferredByTeacherId");

            migrationBuilder.AddForeignKey(
                name: "FK_Member_Teacher_ReferredByTeacherId",
                table: "Member",
                column: "ReferredByTeacherId",
                principalTable: "Teacher",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $guard$ BEGIN
                    IF EXISTS (SELECT 1 FROM "Member" WHERE "ReferralRecordedAt" IS NOT NULL OR "ReferredByTeacherId" IS NOT NULL) THEN
                        RAISE EXCEPTION 'Kayit kaynagi bilgileri mevcut. Veri kaybini onlemek icin migration geri alinamaz.';
                    END IF;
                END $guard$;
                """);
            migrationBuilder.DropForeignKey(
                name: "FK_Member_Teacher_ReferredByTeacherId",
                table: "Member");

            migrationBuilder.DropIndex(
                name: "IX_Member_ReferredByTeacherId",
                table: "Member");

            migrationBuilder.DropColumn(
                name: "ReferralRecordedAt",
                table: "Member");

            migrationBuilder.DropColumn(
                name: "ReferredByTeacherId",
                table: "Member");
        }
    }
}
