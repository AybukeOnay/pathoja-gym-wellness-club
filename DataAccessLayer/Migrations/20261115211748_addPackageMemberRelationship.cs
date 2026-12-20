using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace DataAccessLayer.Migrations
{
    /// <inheritdoc />
    public partial class addPackageMemberRelationship : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ParticipantCount",
                table: "ProductFeature",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Revision",
                table: "ProductFeature",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "MemberPackageGroup",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    RequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductId = table.Column<int>(type: "integer", nullable: false),
                    ProductFeatureId = table.Column<int>(type: "integer", nullable: false),
                    ProductPriceId = table.Column<int>(type: "integer", nullable: false),
                    BranchId = table.Column<int>(type: "integer", nullable: false),
                    CurrencyId = table.Column<int>(type: "integer", nullable: false),
                    CreatedByUserId = table.Column<int>(type: "integer", nullable: false),
                    SoldAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ProductName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    CategoryName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    BranchName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    CurrencyCode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    FeatureRevision = table.Column<int>(type: "integer", nullable: false),
                    ParticipantCount = table.Column<int>(type: "integer", nullable: false),
                    TotalLessonCount = table.Column<int>(type: "integer", nullable: false),
                    LessonDurationMinutes = table.Column<int>(type: "integer", nullable: true),
                    IsCancellable = table.Column<bool>(type: "boolean", nullable: false),
                    ReferencePricePerPerson = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    ReferenceNetPricePerPerson = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    TotalSalePrice = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MemberPackageGroup", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MemberPackageGroup_Branch_BranchId",
                        column: x => x.BranchId,
                        principalTable: "Branch",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MemberPackageGroup_Currency_CurrencyId",
                        column: x => x.CurrencyId,
                        principalTable: "Currency",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MemberPackageGroup_ProductFeature_ProductFeatureId",
                        column: x => x.ProductFeatureId,
                        principalTable: "ProductFeature",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MemberPackageGroup_ProductPrice_ProductPriceId",
                        column: x => x.ProductPriceId,
                        principalTable: "ProductPrice",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MemberPackageGroup_Product_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Product",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MemberPackageGroup_User_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "User",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MemberPackage",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MemberPackageGroupId = table.Column<int>(type: "integer", nullable: false),
                    MemberId = table.Column<int>(type: "integer", nullable: false),
                    MemberNameAtSale = table.Column<string>(type: "character varying(201)", maxLength: 201, nullable: false),
                    SalePrice = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    DiscountReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: true),
                    TotalLessonCount = table.Column<int>(type: "integer", nullable: false),
                    UsedLessonCount = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MemberPackage", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MemberPackage_MemberPackageGroup_MemberPackageGroupId",
                        column: x => x.MemberPackageGroupId,
                        principalTable: "MemberPackageGroup",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MemberPackage_Member_MemberId",
                        column: x => x.MemberId,
                        principalTable: "Member",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MemberPackage_MemberId",
                table: "MemberPackage",
                column: "MemberId");

            migrationBuilder.CreateIndex(
                name: "IX_MemberPackage_MemberPackageGroupId_MemberId",
                table: "MemberPackage",
                columns: new[] { "MemberPackageGroupId", "MemberId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MemberPackageGroup_BranchId",
                table: "MemberPackageGroup",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_MemberPackageGroup_CreatedByUserId",
                table: "MemberPackageGroup",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_MemberPackageGroup_CurrencyId",
                table: "MemberPackageGroup",
                column: "CurrencyId");

            migrationBuilder.CreateIndex(
                name: "IX_MemberPackageGroup_ProductFeatureId",
                table: "MemberPackageGroup",
                column: "ProductFeatureId");

            migrationBuilder.CreateIndex(
                name: "IX_MemberPackageGroup_ProductId_SoldAt",
                table: "MemberPackageGroup",
                columns: new[] { "ProductId", "SoldAt" });

            migrationBuilder.CreateIndex(
                name: "IX_MemberPackageGroup_ProductPriceId",
                table: "MemberPackageGroup",
                column: "ProductPriceId");

            migrationBuilder.CreateIndex(
                name: "IX_MemberPackageGroup_RequestId",
                table: "MemberPackageGroup",
                column: "RequestId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MemberPackage");

            migrationBuilder.DropTable(
                name: "MemberPackageGroup");

            migrationBuilder.DropColumn(
                name: "ParticipantCount",
                table: "ProductFeature");

            migrationBuilder.DropColumn(
                name: "Revision",
                table: "ProductFeature");
        }
    }
}
