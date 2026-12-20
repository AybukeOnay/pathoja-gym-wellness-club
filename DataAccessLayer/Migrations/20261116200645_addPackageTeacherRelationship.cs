using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace DataAccessLayer.Migrations
{
    /// <inheritdoc />
    public partial class addPackageTeacherRelationship : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MemberPackageGroupTeacher",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MemberPackageGroupId = table.Column<int>(type: "integer", nullable: false),
                    TeacherId = table.Column<int>(type: "integer", nullable: false),
                    CategoryBranchId = table.Column<int>(type: "integer", nullable: false),
                    AssignedByUserId = table.Column<int>(type: "integer", nullable: false),
                    TeacherNameAtAssignment = table.Column<string>(type: "character varying(201)", maxLength: 201, nullable: false),
                    AssignedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UnassignedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Active = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MemberPackageGroupTeacher", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MemberPackageGroupTeacher_CategoryBranch_CategoryBranchId",
                        column: x => x.CategoryBranchId,
                        principalTable: "CategoryBranch",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MemberPackageGroupTeacher_MemberPackageGroup_MemberPackageG~",
                        column: x => x.MemberPackageGroupId,
                        principalTable: "MemberPackageGroup",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MemberPackageGroupTeacher_Teacher_TeacherId",
                        column: x => x.TeacherId,
                        principalTable: "Teacher",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MemberPackageGroupTeacher_User_AssignedByUserId",
                        column: x => x.AssignedByUserId,
                        principalTable: "User",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MemberPackageGroupTeacher_AssignedByUserId",
                table: "MemberPackageGroupTeacher",
                column: "AssignedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_MemberPackageGroupTeacher_CategoryBranchId",
                table: "MemberPackageGroupTeacher",
                column: "CategoryBranchId");

            migrationBuilder.CreateIndex(
                name: "IX_MemberPackageGroupTeacher_MemberPackageGroupId",
                table: "MemberPackageGroupTeacher",
                column: "MemberPackageGroupId",
                unique: true,
                filter: "\"Active\" = TRUE");

            migrationBuilder.CreateIndex(
                name: "IX_MemberPackageGroupTeacher_TeacherId",
                table: "MemberPackageGroupTeacher",
                column: "TeacherId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MemberPackageGroupTeacher");
        }
    }
}
