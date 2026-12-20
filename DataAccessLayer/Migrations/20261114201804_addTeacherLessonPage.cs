using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace DataAccessLayer.Migrations
{
    /// <inheritdoc />
    public partial class addTeacherLessonPage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LessonSession",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TeacherId = table.Column<int>(type: "integer", nullable: false),
                    CategoryBranchId = table.Column<int>(type: "integer", nullable: false),
                    StartTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    EndTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    ReviewedByUserId = table.Column<int>(type: "integer", nullable: true),
                    ReviewedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ReviewNote = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LessonSession", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LessonSession_CategoryBranch_CategoryBranchId",
                        column: x => x.CategoryBranchId,
                        principalTable: "CategoryBranch",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LessonSession_Teacher_TeacherId",
                        column: x => x.TeacherId,
                        principalTable: "Teacher",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LessonSession_User_ReviewedByUserId",
                        column: x => x.ReviewedByUserId,
                        principalTable: "User",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LessonParticipant",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    LessonSessionId = table.Column<int>(type: "integer", nullable: false),
                    MemberId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LessonParticipant", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LessonParticipant_LessonSession_LessonSessionId",
                        column: x => x.LessonSessionId,
                        principalTable: "LessonSession",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LessonParticipant_Member_MemberId",
                        column: x => x.MemberId,
                        principalTable: "Member",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LessonParticipant_LessonSessionId_MemberId",
                table: "LessonParticipant",
                columns: new[] { "LessonSessionId", "MemberId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LessonParticipant_MemberId",
                table: "LessonParticipant",
                column: "MemberId");

            migrationBuilder.CreateIndex(
                name: "IX_LessonSession_CategoryBranchId",
                table: "LessonSession",
                column: "CategoryBranchId");

            migrationBuilder.CreateIndex(
                name: "IX_LessonSession_ReviewedByUserId",
                table: "LessonSession",
                column: "ReviewedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_LessonSession_TeacherId_StartTime",
                table: "LessonSession",
                columns: new[] { "TeacherId", "StartTime" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LessonParticipant");

            migrationBuilder.DropTable(
                name: "LessonSession");
        }
    }
}
