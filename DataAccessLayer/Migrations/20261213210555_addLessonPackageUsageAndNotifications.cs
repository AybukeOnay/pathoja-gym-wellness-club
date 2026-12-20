using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace DataAccessLayer.Migrations
{
    /// <inheritdoc />
    public partial class addLessonPackageUsageAndNotifications : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "LessonRevision",
                table: "MemberPackageMovement",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "LessonSessionId",
                table: "MemberPackageMovement",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ReversesMovementId",
                table: "MemberPackageMovement",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "UnitAmount",
                table: "MemberPackageMovement",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "UsageSource",
                table: "MemberPackageMovement",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ExceptionReason",
                table: "LessonSession",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsException",
                table: "LessonSession",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "PackageSnapshotId",
                table: "LessonSession",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Attended",
                table: "LessonParticipant",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<int>(
                name: "MemberPackageId",
                table: "LessonParticipant",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "LowLessonNotification",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    BatchId = table.Column<Guid>(type: "uuid", nullable: false),
                    BatchHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    MemberId = table.Column<int>(type: "integer", nullable: false),
                    Channel = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    MemberName = table.Column<string>(type: "character varying(201)", maxLength: 201, nullable: false),
                    Recipient = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Subject = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Body = table.Column<string>(type: "text", nullable: false),
                    PackageStateHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    BranchId = table.Column<int>(type: "integer", nullable: true),
                    Threshold = table.Column<int>(type: "integer", nullable: false),
                    CreatedByUserId = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    SentAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Result = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LowLessonNotification", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LowLessonNotification_Member_MemberId",
                        column: x => x.MemberId,
                        principalTable: "Member",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LowLessonNotification_User_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "User",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MemberPackageMovement_LessonSessionId_MemberPackageId_Lesso~",
                table: "MemberPackageMovement",
                columns: new[] { "LessonSessionId", "MemberPackageId", "LessonRevision", "Type" },
                unique: true,
                filter: "\"LessonSessionId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_MemberPackageMovement_ReversesMovementId",
                table: "MemberPackageMovement",
                column: "ReversesMovementId",
                unique: true,
                filter: "\"ReversesMovementId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_LessonSession_PackageSnapshotId",
                table: "LessonSession",
                column: "PackageSnapshotId");

            migrationBuilder.CreateIndex(
                name: "IX_LessonParticipant_MemberPackageId",
                table: "LessonParticipant",
                column: "MemberPackageId");

            migrationBuilder.CreateIndex(
                name: "IX_LowLessonNotification_BatchId_MemberId_Channel",
                table: "LowLessonNotification",
                columns: new[] { "BatchId", "MemberId", "Channel" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LowLessonNotification_CreatedByUserId",
                table: "LowLessonNotification",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_LowLessonNotification_MemberId",
                table: "LowLessonNotification",
                column: "MemberId");

            migrationBuilder.CreateIndex(
                name: "IX_LowLessonNotification_Status_Id",
                table: "LowLessonNotification",
                columns: new[] { "Status", "Id" });

            migrationBuilder.AddForeignKey(
                name: "FK_LessonParticipant_MemberPackage_MemberPackageId",
                table: "LessonParticipant",
                column: "MemberPackageId",
                principalTable: "MemberPackage",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_LessonSession_MemberPackageGroup_PackageSnapshotId",
                table: "LessonSession",
                column: "PackageSnapshotId",
                principalTable: "MemberPackageGroup",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_MemberPackageMovement_LessonSession_LessonSessionId",
                table: "MemberPackageMovement",
                column: "LessonSessionId",
                principalTable: "LessonSession",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_MemberPackageMovement_MemberPackageMovement_ReversesMovemen~",
                table: "MemberPackageMovement",
                column: "ReversesMovementId",
                principalTable: "MemberPackageMovement",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $guard$ BEGIN
                    IF EXISTS (SELECT 1 FROM "MemberPackageMovement" WHERE "LessonSessionId" IS NOT NULL)
                       OR EXISTS (SELECT 1 FROM "LessonSession" WHERE "PackageSnapshotId" IS NOT NULL)
                       OR EXISTS (SELECT 1 FROM "LowLessonNotification") THEN
                        RAISE EXCEPTION 'Ders paket baglantisi, hak hareketi veya bildirim gecmisi var. Veri kaybini onlemek icin migration geri alinamaz.';
                    END IF;
                END $guard$;
                """);
            migrationBuilder.DropForeignKey(
                name: "FK_LessonParticipant_MemberPackage_MemberPackageId",
                table: "LessonParticipant");

            migrationBuilder.DropForeignKey(
                name: "FK_LessonSession_MemberPackageGroup_PackageSnapshotId",
                table: "LessonSession");

            migrationBuilder.DropForeignKey(
                name: "FK_MemberPackageMovement_LessonSession_LessonSessionId",
                table: "MemberPackageMovement");

            migrationBuilder.DropForeignKey(
                name: "FK_MemberPackageMovement_MemberPackageMovement_ReversesMovemen~",
                table: "MemberPackageMovement");

            migrationBuilder.DropTable(
                name: "LowLessonNotification");

            migrationBuilder.DropIndex(
                name: "IX_MemberPackageMovement_LessonSessionId_MemberPackageId_Lesso~",
                table: "MemberPackageMovement");

            migrationBuilder.DropIndex(
                name: "IX_MemberPackageMovement_ReversesMovementId",
                table: "MemberPackageMovement");

            migrationBuilder.DropIndex(
                name: "IX_LessonSession_PackageSnapshotId",
                table: "LessonSession");

            migrationBuilder.DropIndex(
                name: "IX_LessonParticipant_MemberPackageId",
                table: "LessonParticipant");

            migrationBuilder.DropColumn(
                name: "LessonRevision",
                table: "MemberPackageMovement");

            migrationBuilder.DropColumn(
                name: "LessonSessionId",
                table: "MemberPackageMovement");

            migrationBuilder.DropColumn(
                name: "ReversesMovementId",
                table: "MemberPackageMovement");

            migrationBuilder.DropColumn(
                name: "UnitAmount",
                table: "MemberPackageMovement");

            migrationBuilder.DropColumn(
                name: "UsageSource",
                table: "MemberPackageMovement");

            migrationBuilder.DropColumn(
                name: "ExceptionReason",
                table: "LessonSession");

            migrationBuilder.DropColumn(
                name: "IsException",
                table: "LessonSession");

            migrationBuilder.DropColumn(
                name: "PackageSnapshotId",
                table: "LessonSession");

            migrationBuilder.DropColumn(
                name: "Attended",
                table: "LessonParticipant");

            migrationBuilder.DropColumn(
                name: "MemberPackageId",
                table: "LessonParticipant");
        }
    }
}
