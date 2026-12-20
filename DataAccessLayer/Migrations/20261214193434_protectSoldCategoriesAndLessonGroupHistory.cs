using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DataAccessLayer.Migrations
{
    /// <inheritdoc />
    public partial class protectSoldCategoriesAndLessonGroupHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "HasLessonHistory",
                table: "LessonGroup",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.Sql("""
                UPDATE "LessonGroup" AS g SET "HasLessonHistory"=TRUE
                WHERE EXISTS (SELECT 1 FROM "LessonSession" AS l WHERE l."LessonGroupId"=g."Id")
                OR EXISTS (
                    SELECT 1 FROM "LessonHistory" AS h
                    CROSS JOIN LATERAL (VALUES (h."BeforeJson"::jsonb ->> 'Ders grubu'),(h."AfterJson"::jsonb ->> 'Ders grubu')) AS reference(group_id)
                    WHERE reference.group_id=g."Id"::text
                );
                """);

            migrationBuilder.Sql("""
                CREATE OR REPLACE FUNCTION pathoja_protect_lesson_group() RETURNS trigger LANGUAGE plpgsql AS $guard$
                BEGIN
                    IF TG_OP='DELETE' THEN
                        RAISE EXCEPTION 'Ders grubu silinemez. Pasife aliniz.' USING ERRCODE='23514';
                    END IF;
                    IF OLD."HasLessonHistory" AND NOT NEW."HasLessonHistory" THEN
                        RAISE EXCEPTION 'Grubun ders gecmisi kaldirilamaz.' USING ERRCODE='23514';
                    END IF;
                    IF NOT OLD."Active" AND NEW."Active" THEN
                        RAISE EXCEPTION 'Pasif grup yeniden acilamaz; yeni grup olusturunuz.' USING ERRCODE='23514';
                    END IF;
                    IF OLD."HasLessonHistory" AND
                       ROW(OLD."Name",OLD."BranchId",OLD."ProductId",OLD."CategoryId",OLD."ParticipantCount",OLD."LessonDurationMinutes",OLD."IsCancellable",OLD."CreatedByUserId",OLD."CreatedAt") IS DISTINCT FROM
                       ROW(NEW."Name",NEW."BranchId",NEW."ProductId",NEW."CategoryId",NEW."ParticipantCount",NEW."LessonDurationMinutes",NEW."IsCancellable",NEW."CreatedByUserId",NEW."CreatedAt") THEN
                        RAISE EXCEPTION 'Ders gecmisi olan grup duzenlenemez. Pasife alip yeni grup olusturunuz.' USING ERRCODE='23514';
                    END IF;
                    RETURN NEW;
                END $guard$;
                CREATE TRIGGER TR_LessonGroup_History BEFORE DELETE OR UPDATE ON "LessonGroup" FOR EACH ROW EXECUTE FUNCTION pathoja_protect_lesson_group();
                
                CREATE OR REPLACE FUNCTION pathoja_preserve_sale_and_membership() RETURNS trigger LANGUAGE plpgsql AS $guard$
                BEGIN
                    RAISE EXCEPTION 'Grup eslesmesi veya satilan paket gecmisi silinemez.' USING ERRCODE='23514';
                END $guard$;
                CREATE TRIGGER TR_LessonGroupMember_NoDelete BEFORE DELETE ON "LessonGroupMember" FOR EACH ROW EXECUTE FUNCTION pathoja_preserve_sale_and_membership();
                CREATE TRIGGER TR_MemberPackageGroup_NoDelete BEFORE DELETE ON "MemberPackageGroup" FOR EACH ROW EXECUTE FUNCTION pathoja_preserve_sale_and_membership();
                CREATE TRIGGER TR_MemberPackage_NoDelete BEFORE DELETE ON "MemberPackage" FOR EACH ROW EXECUTE FUNCTION pathoja_preserve_sale_and_membership();
                
                CREATE OR REPLACE FUNCTION pathoja_preserve_sold_product_category() RETURNS trigger LANGUAGE plpgsql AS $guard$
                BEGIN
                    IF NEW."CategoryId" IS DISTINCT FROM OLD."CategoryId" AND EXISTS(SELECT 1 FROM "MemberPackageGroup" WHERE "ProductId"=OLD."Id") THEN
                        RAISE EXCEPTION 'Satilmis paketin kategorisi degistirilemez.' USING ERRCODE='23514';
                    END IF;
                    RETURN NEW;
                END $guard$;
                CREATE TRIGGER TR_Product_SoldCategory BEFORE UPDATE OF "CategoryId" ON "Product" FOR EACH ROW EXECUTE FUNCTION pathoja_preserve_sold_product_category();
                CREATE OR REPLACE FUNCTION pathoja_mark_group_used() RETURNS trigger LANGUAGE plpgsql AS $guard$
                DECLARE ids integer[];
                BEGIN
                    IF TG_OP='UPDATE' THEN ids=ARRAY[OLD."LessonGroupId",NEW."LessonGroupId"];
                    ELSE ids=ARRAY[NEW."LessonGroupId"];END IF;
                    PERFORM 1 FROM "LessonGroup" WHERE "Id"=ANY(ids) ORDER BY "Id" FOR UPDATE;
                    UPDATE "LessonGroup" SET "HasLessonHistory"=TRUE WHERE "Id"=ANY(ids);
                    RETURN NEW;
                END $guard$;
                CREATE TRIGGER TR_LessonSession_MarkGroupUsed BEFORE INSERT OR UPDATE OF "LessonGroupId" ON "LessonSession" FOR EACH ROW EXECUTE FUNCTION pathoja_mark_group_used();
                
                CREATE OR REPLACE FUNCTION pathoja_protect_used_membership() RETURNS trigger LANGUAGE plpgsql AS $guard$
                DECLARE old_used boolean; old_active boolean; new_used boolean;
                BEGIN
                    IF TG_OP='UPDATE' THEN
                        SELECT "HasLessonHistory","Active" INTO old_used,old_active FROM "LessonGroup" WHERE "Id"=OLD."LessonGroupId";
                        IF old_used THEN
                            IF OLD IS NOT DISTINCT FROM NEW THEN RETURN NEW;END IF;
                            IF NOT old_active AND OLD."Active" AND NOT NEW."Active" AND NEW."LeftAt" IS NOT NULL AND
                               ROW(OLD."Id",OLD."LessonGroupId",OLD."MemberPackageId",OLD."JoinedAt") IS NOT DISTINCT FROM
                               ROW(NEW."Id",NEW."LessonGroupId",NEW."MemberPackageId",NEW."JoinedAt") THEN RETURN NEW;END IF;
                            RAISE EXCEPTION 'Ders gecmisi olan grubun uyeleri degistirilemez. Grubu pasife alip yeni grup olusturunuz.' USING ERRCODE='23514';
                        END IF;
                    END IF;
                    SELECT "HasLessonHistory" INTO new_used FROM "LessonGroup" WHERE "Id"=NEW."LessonGroupId";
                    IF new_used THEN RAISE EXCEPTION 'Ders gecmisi olan gruba yeni uye eklenemez.' USING ERRCODE='23514';END IF;
                    RETURN NEW;
                END $guard$;
                CREATE TRIGGER TR_LessonGroupMember_Used BEFORE INSERT OR UPDATE ON "LessonGroupMember" FOR EACH ROW EXECUTE FUNCTION pathoja_protect_used_membership();
                """);

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $guard$ BEGIN
                    IF EXISTS(SELECT 1 FROM "LessonGroup" WHERE "HasLessonHistory") THEN
                        RAISE EXCEPTION 'Ders grubu gecmisi mevcut; koruma kaldirilamaz.';
                    END IF;
                END $guard$;
                DROP TRIGGER TR_LessonSession_MarkGroupUsed ON "LessonSession";
                DROP TRIGGER TR_LessonGroupMember_Used ON "LessonGroupMember";
                DROP FUNCTION pathoja_mark_group_used();
                DROP FUNCTION pathoja_protect_used_membership();
                DROP TRIGGER TR_Product_SoldCategory ON "Product";
                DROP TRIGGER TR_MemberPackage_NoDelete ON "MemberPackage";
                DROP TRIGGER TR_MemberPackageGroup_NoDelete ON "MemberPackageGroup";
                DROP TRIGGER TR_LessonGroupMember_NoDelete ON "LessonGroupMember";
                DROP TRIGGER TR_LessonGroup_History ON "LessonGroup";
                DROP FUNCTION pathoja_preserve_sold_product_category();
                DROP FUNCTION pathoja_preserve_sale_and_membership();
                DROP FUNCTION pathoja_protect_lesson_group();
                """);

            migrationBuilder.DropColumn(
                name: "HasLessonHistory",
                table: "LessonGroup");
        }
    }
}
