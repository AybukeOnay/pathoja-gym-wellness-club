using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DataAccessLayer.Migrations
{
    /// <inheritdoc />
    public partial class addLessonGroupSelectionAndSaleCampaign : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CampaignNameAtSale",
                table: "MemberPackageGroup",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "LessonGroupId",
                table: "LessonSession",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_LessonSession_LessonGroupId",
                table: "LessonSession",
                column: "LessonGroupId");

            migrationBuilder.AddForeignKey(
                name: "FK_LessonSession_LessonGroup_LessonGroupId",
                table: "LessonSession",
                column: "LessonGroupId",
                principalTable: "LessonGroup",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            // Preserve campaign labels and expose old unmatched purchases, including 1/2 and 1/3 groups.
            migrationBuilder.Sql("""
                UPDATE "MemberPackageGroup" AS sale
                SET "CampaignNameAtSale" = (
                    SELECT localized."Name"
                    FROM "ProductPrice" AS price
                    JOIN "Campaign_L" AS localized ON localized."CampaignId" = price."CampaignId"
                    JOIN "Language" AS language ON language."Id" = localized."LanguageId"
                    WHERE price."Id" = sale."ProductPriceId" AND language."Code" = 'TR'
                    LIMIT 1
                )
                WHERE sale."CampaignNameAtSale" IS NULL;

                DO $groups$
                DECLARE purchase RECORD; new_group_id integer;
                BEGIN
                    FOR purchase IN
                        SELECT sale.*, product."CategoryId" AS category_id
                        FROM "MemberPackageGroup" AS sale
                        JOIN "Product" AS product ON product."Id" = sale."ProductId"
                        WHERE sale."ParticipantCount" > 1
                    LOOP
                        -- Historical memberships, even closed ones, are never silently recreated.
                        IF EXISTS (
                            SELECT 1 FROM "MemberPackage" AS package
                            WHERE package."MemberPackageGroupId" = purchase."Id"
                              AND NOT EXISTS (SELECT 1 FROM "LessonGroupMember" AS membership WHERE membership."MemberPackageId" = package."Id")
                        ) THEN
                            INSERT INTO "LessonGroup" ("Name", "BranchId", "ProductId", "CategoryId", "ParticipantCount", "LessonDurationMinutes", "IsCancellable", "Active", "Revision", "CreatedByUserId", "CreatedAt", "UpdatedAt")
                            VALUES (purchase."ProductName", purchase."BranchId", purchase."ProductId", purchase.category_id, purchase."ParticipantCount", purchase."LessonDurationMinutes", purchase."IsCancellable", TRUE, 1, purchase."CreatedByUserId", now(), now())
                            RETURNING "Id" INTO new_group_id;
                            INSERT INTO "LessonGroupMember" ("LessonGroupId", "MemberPackageId", "Active", "JoinedAt", "LeftAt")
                            SELECT new_group_id, package."Id", TRUE, now(), NULL
                            FROM "MemberPackage" AS package
                            WHERE package."MemberPackageGroupId" = purchase."Id"
                              AND NOT EXISTS (SELECT 1 FROM "LessonGroupMember" AS membership WHERE membership."MemberPackageId" = package."Id");
                        END IF;
                    END LOOP;
                END $groups$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_LessonSession_LessonGroup_LessonGroupId",
                table: "LessonSession");

            migrationBuilder.DropIndex(
                name: "IX_LessonSession_LessonGroupId",
                table: "LessonSession");

            migrationBuilder.DropColumn(
                name: "CampaignNameAtSale",
                table: "MemberPackageGroup");

            migrationBuilder.DropColumn(
                name: "LessonGroupId",
                table: "LessonSession");
        }
    }
}
