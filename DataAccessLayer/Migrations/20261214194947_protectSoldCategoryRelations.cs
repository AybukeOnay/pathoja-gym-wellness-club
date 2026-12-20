using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DataAccessLayer.Migrations
{
    /// <inheritdoc />
    public partial class protectSoldCategoryRelations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                LOCK TABLE "Branch", "Category", "CategoryBranch" IN ACCESS EXCLUSIVE MODE;
                -- Re-establish only branch/category pairs documented by actual sales. Keep every existing row.
                UPDATE "CategoryBranch" cb SET "Active"=TRUE
                WHERE cb."Id"=(SELECT MIN(candidate."Id") FROM "CategoryBranch" candidate WHERE candidate."CategoryId"=cb."CategoryId" AND candidate."BranchId"=cb."BranchId")
                  AND NOT EXISTS(SELECT 1 FROM "CategoryBranch" live WHERE live."CategoryId"=cb."CategoryId" AND live."BranchId"=cb."BranchId" AND live."Active")
                  AND EXISTS(SELECT 1 FROM "MemberPackageGroup" sale JOIN "Product" p ON p."Id"=sale."ProductId" WHERE p."CategoryId"=cb."CategoryId" AND sale."BranchId"=cb."BranchId");
                INSERT INTO "CategoryBranch" ("CategoryId","BranchId","Active")
                SELECT DISTINCT p."CategoryId",sale."BranchId",TRUE FROM "MemberPackageGroup" sale JOIN "Product" p ON p."Id"=sale."ProductId"
                WHERE NOT EXISTS(SELECT 1 FROM "CategoryBranch" cb WHERE cb."CategoryId"=p."CategoryId" AND cb."BranchId"=sale."BranchId");
                """);
            migrationBuilder.Sql("""
                CREATE OR REPLACE FUNCTION pathoja_category_has_sales(category_id integer) RETURNS boolean LANGUAGE sql STABLE AS $guard$
                    WITH RECURSIVE subtree("Id") AS (
                        SELECT category_id
                        UNION SELECT c."Id" FROM "Category" c JOIN subtree parent ON c."ParentCategoryId"=parent."Id"
                    )
                    SELECT EXISTS(SELECT 1 FROM "MemberPackageGroup" s JOIN "Product" p ON p."Id"=s."ProductId" WHERE p."CategoryId" IN(SELECT "Id" FROM subtree));
                $guard$;
                
                CREATE OR REPLACE FUNCTION pathoja_protect_sold_category() RETURNS trigger LANGUAGE plpgsql AS $guard$
                BEGIN
                    IF TG_OP='DELETE' THEN
                        IF pathoja_category_has_sales(OLD."Id") THEN RAISE EXCEPTION 'Satis gecmisi bulunan kategori silinemez.' USING ERRCODE='23514';END IF;
                        RETURN OLD;
                    END IF;
                    IF NEW."ParentCategoryId" IS DISTINCT FROM OLD."ParentCategoryId" AND pathoja_category_has_sales(OLD."Id") THEN
                        RAISE EXCEPTION 'Satis gecmisi bulunan kategorinin ust kategorisi degistirilemez.' USING ERRCODE='23514';
                    END IF;
                    RETURN NEW;
                END $guard$;
                CREATE TRIGGER TR_Category_SalesHistory BEFORE DELETE OR UPDATE OF "ParentCategoryId" ON "Category" FOR EACH ROW EXECUTE FUNCTION pathoja_protect_sold_category();
                
                CREATE OR REPLACE FUNCTION pathoja_protect_sold_category_branch() RETURNS trigger LANGUAGE plpgsql AS $guard$
                BEGIN
                    IF TG_OP='DELETE' THEN
                        IF pathoja_category_has_sales(OLD."CategoryId") THEN RAISE EXCEPTION 'Satilmis kategorinin sube gecmisi silinemez.' USING ERRCODE='23514';END IF;
                        RETURN OLD;
                    END IF;
                    IF ((OLD."Active" AND NOT NEW."Active") OR ROW(OLD."Id",OLD."CategoryId",OLD."BranchId") IS DISTINCT FROM ROW(NEW."Id",NEW."CategoryId",NEW."BranchId")) AND pathoja_category_has_sales(OLD."CategoryId") THEN
                        RAISE EXCEPTION 'Satilmis kategorinin mevcut subesi kaldirilamaz; ek sube ekleyebilirsiniz.' USING ERRCODE='23514';
                    END IF;
                    RETURN NEW;
                END $guard$;
                CREATE TRIGGER TR_CategoryBranch_SalesHistory BEFORE DELETE OR UPDATE ON "CategoryBranch" FOR EACH ROW EXECUTE FUNCTION pathoja_protect_sold_category_branch();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $guard$ BEGIN
                    IF EXISTS(SELECT 1 FROM "MemberPackageGroup") THEN RAISE EXCEPTION 'Satis gecmisi mevcut; kategori korumasi kaldirilamaz.';END IF;
                END $guard$;
                DROP TRIGGER TR_CategoryBranch_SalesHistory ON "CategoryBranch";
                DROP TRIGGER TR_Category_SalesHistory ON "Category";
                DROP FUNCTION pathoja_protect_sold_category_branch();
                DROP FUNCTION pathoja_protect_sold_category();
                DROP FUNCTION pathoja_category_has_sales(integer);
                -- Restored historical branch links are intentionally retained.
                """);
        }
    }
}
