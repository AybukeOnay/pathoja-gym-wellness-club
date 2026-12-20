using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace DataAccessLayer.Migrations
{
    /// <inheritdoc />
    public partial class addLessonGroups : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LessonGroup",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    BranchId = table.Column<int>(type: "integer", nullable: false),
                    ProductId = table.Column<int>(type: "integer", nullable: false),
                    CategoryId = table.Column<int>(type: "integer", nullable: false),
                    ParticipantCount = table.Column<int>(type: "integer", nullable: false),
                    LessonDurationMinutes = table.Column<int>(type: "integer", nullable: true),
                    IsCancellable = table.Column<bool>(type: "boolean", nullable: false),
                    Active = table.Column<bool>(type: "boolean", nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    CreatedByUserId = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LessonGroup", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LessonGroup_Branch_BranchId",
                        column: x => x.BranchId,
                        principalTable: "Branch",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LessonGroup_Category_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "Category",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LessonGroup_Product_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Product",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LessonGroup_User_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "User",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LessonGroupMember",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    LessonGroupId = table.Column<int>(type: "integer", nullable: false),
                    MemberPackageId = table.Column<int>(type: "integer", nullable: false),
                    Active = table.Column<bool>(type: "boolean", nullable: false),
                    JoinedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LeftAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LessonGroupMember", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LessonGroupMember_LessonGroup_LessonGroupId",
                        column: x => x.LessonGroupId,
                        principalTable: "LessonGroup",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LessonGroupMember_MemberPackage_MemberPackageId",
                        column: x => x.MemberPackageId,
                        principalTable: "MemberPackage",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LessonGroup_BranchId_Active",
                table: "LessonGroup",
                columns: new[] { "BranchId", "Active" });

            migrationBuilder.CreateIndex(
                name: "IX_LessonGroup_CategoryId",
                table: "LessonGroup",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_LessonGroup_CreatedByUserId",
                table: "LessonGroup",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_LessonGroup_ProductId",
                table: "LessonGroup",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_LessonGroupMember_LessonGroupId",
                table: "LessonGroupMember",
                column: "LessonGroupId");

            migrationBuilder.CreateIndex(
                name: "IX_LessonGroupMember_MemberPackageId",
                table: "LessonGroupMember",
                column: "MemberPackageId",
                unique: true,
                filter: "\"Active\" = TRUE");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LessonGroupMember");

            migrationBuilder.DropTable(
                name: "LessonGroup");
        }
    }
}
