using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace DataAccessLayer.Migrations
{
    /// <inheritdoc />
    public partial class addMemberPackageMovements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "CurrentPrice",
                table: "MemberPackage",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "OriginalLessonCount",
                table: "MemberPackage",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Revision",
                table: "MemberPackage",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "MemberPackageMovement",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    RequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    MemberPackageId = table.Column<int>(type: "integer", nullable: false),
                    Type = table.Column<int>(type: "integer", nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    BeforeTotalLessons = table.Column<int>(type: "integer", nullable: false),
                    AfterTotalLessons = table.Column<int>(type: "integer", nullable: false),
                    UsedLessonsAtChange = table.Column<int>(type: "integer", nullable: false),
                    BeforeAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    AfterAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    UsedAmountAtChange = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    BeforeLotsJson = table.Column<string>(type: "text", nullable: false),
                    AfterLotsJson = table.Column<string>(type: "text", nullable: false),
                    Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    ActorUserId = table.Column<int>(type: "integer", nullable: false),
                    ActorName = table.Column<string>(type: "character varying(201)", maxLength: 201, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MemberPackageMovement", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MemberPackageMovement_MemberPackage_MemberPackageId",
                        column: x => x.MemberPackageId,
                        principalTable: "MemberPackage",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MemberPackageMovement_User_ActorUserId",
                        column: x => x.ActorUserId,
                        principalTable: "User",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MemberPackageMovement_ActorUserId",
                table: "MemberPackageMovement",
                column: "ActorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_MemberPackageMovement_MemberPackageId_Revision",
                table: "MemberPackageMovement",
                columns: new[] { "MemberPackageId", "Revision" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MemberPackageMovement_RequestId",
                table: "MemberPackageMovement",
                column: "RequestId",
                unique: true);

            migrationBuilder.Sql("""
                DO $check$
                BEGIN
                    IF EXISTS (SELECT 1 FROM "MemberPackage" WHERE "TotalLessonCount" <= 0 OR "UsedLessonCount" < 0 OR "UsedLessonCount" > "TotalLessonCount" OR "SalePrice" < 0) THEN
                        RAISE EXCEPTION 'Paket ders sayaci veya satis tutari gecersiz. Migration oncesinde kayitlari kontrol ediniz.';
                    END IF;
                END $check$;

                UPDATE "MemberPackage" SET "OriginalLessonCount" = "TotalLessonCount", "CurrentPrice" = "SalePrice";

                INSERT INTO "MemberPackageMovement" ("RequestId", "RequestHash", "MemberPackageId", "Type", "Revision", "BeforeTotalLessons", "AfterTotalLessons", "UsedLessonsAtChange", "BeforeAmount", "AfterAmount", "UsedAmountAtChange", "BeforeLotsJson", "AfterLotsJson", "Reason", "ActorUserId", "ActorName", "CreatedAt")
                SELECT md5('member-package-initial-' || package."Id"::text)::uuid, NULL, package."Id", 0, 0, 0, package."OriginalLessonCount", 0, 0, package."SalePrice", 0, '[]',
                    json_build_array(json_build_object('LessonCount', package."OriginalLessonCount", 'Amount', package."SalePrice", 'Source', 0))::text,
                    'İlk paket satışı', sale."CreatedByUserId", concat_ws(' ', actor."Name", actor."LastName"), sale."SoldAt"
                FROM "MemberPackage" AS package
                JOIN "MemberPackageGroup" AS sale ON sale."Id" = package."MemberPackageGroupId"
                JOIN "User" AS actor ON actor."Id" = sale."CreatedByUserId";
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Never silently discard actual gift/paid/correction history on rollback.
            migrationBuilder.Sql("""
                DO $guard$ BEGIN
                    IF EXISTS (SELECT 1 FROM "MemberPackageMovement" WHERE "Type" <> 0) THEN
                        RAISE EXCEPTION 'Paket hareketleri mevcut. Veri kaybini onlemek icin bu migration geri alinamaz.';
                    END IF;
                END $guard$;
                """);
            migrationBuilder.DropTable(
                name: "MemberPackageMovement");

            migrationBuilder.DropColumn(
                name: "CurrentPrice",
                table: "MemberPackage");

            migrationBuilder.DropColumn(
                name: "OriginalLessonCount",
                table: "MemberPackage");

            migrationBuilder.DropColumn(
                name: "Revision",
                table: "MemberPackage");
        }
    }
}
