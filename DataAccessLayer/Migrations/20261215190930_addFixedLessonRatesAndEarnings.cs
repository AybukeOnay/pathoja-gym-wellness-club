using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace DataAccessLayer.Migrations
{
    /// <inheritdoc />
    public partial class addFixedLessonRatesAndEarnings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FixedLessonRate",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    RequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    CategoryId = table.Column<int>(type: "integer", nullable: false),
                    ParticipantCount = table.Column<int>(type: "integer", nullable: false),
                    CurrencyId = table.Column<int>(type: "integer", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: true),
                    CreatedByUserId = table.Column<int>(type: "integer", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FixedLessonRate", x => x.Id);
                    table.CheckConstraint("CK_FixedLessonRate_Amount", "\"Amount\" >= 0");
                    table.CheckConstraint("CK_FixedLessonRate_Capacity", "\"ParticipantCount\" BETWEEN 1 AND 100");
                    table.CheckConstraint("CK_FixedLessonRate_Dates", "\"EndDate\" IS NULL OR \"EndDate\" > \"StartDate\"");
                    table.ForeignKey(
                        name: "FK_FixedLessonRate_Category_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "Category",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FixedLessonRate_Currency_CurrencyId",
                        column: x => x.CurrencyId,
                        principalTable: "Currency",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FixedLessonRate_User_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "User",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FixedLessonEarning",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    LessonSessionId = table.Column<int>(type: "integer", nullable: false),
                    LessonRevision = table.Column<int>(type: "integer", nullable: false),
                    TeacherId = table.Column<int>(type: "integer", nullable: false),
                    LessonTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CategoryId = table.Column<int>(type: "integer", nullable: false),
                    ParticipantCount = table.Column<int>(type: "integer", nullable: false),
                    CurrencyId = table.Column<int>(type: "integer", nullable: false),
                    CurrencyCode = table.Column<string>(type: "text", nullable: false),
                    FixedLessonRateId = table.Column<int>(type: "integer", nullable: false),
                    Revenue = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    TeacherAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    ClubAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    IsReturn = table.Column<bool>(type: "boolean", nullable: false),
                    ReversesEarningId = table.Column<int>(type: "integer", nullable: true),
                    SourceMovementIds = table.Column<string>(type: "text", nullable: false),
                    MemberNames = table.Column<string>(type: "text", nullable: false),
                    PackageName = table.Column<string>(type: "text", nullable: false),
                    ReferralSharePending = table.Column<bool>(type: "boolean", nullable: false),
                    ActorUserId = table.Column<int>(type: "integer", nullable: false),
                    RecordedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Reason = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FixedLessonEarning", x => x.Id);
                    table.CheckConstraint("CK_FixedLessonEarning_Balance", "\"Revenue\" = \"TeacherAmount\" + \"ClubAmount\"");
                    table.ForeignKey(
                        name: "FK_FixedLessonEarning_FixedLessonEarning_ReversesEarningId",
                        column: x => x.ReversesEarningId,
                        principalTable: "FixedLessonEarning",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FixedLessonEarning_FixedLessonRate_FixedLessonRateId",
                        column: x => x.FixedLessonRateId,
                        principalTable: "FixedLessonRate",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FixedLessonEarning_LessonSession_LessonSessionId",
                        column: x => x.LessonSessionId,
                        principalTable: "LessonSession",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FixedLessonEarning_Teacher_TeacherId",
                        column: x => x.TeacherId,
                        principalTable: "Teacher",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FixedLessonEarning_User_ActorUserId",
                        column: x => x.ActorUserId,
                        principalTable: "User",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FixedLessonEarning_ActorUserId",
                table: "FixedLessonEarning",
                column: "ActorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_FixedLessonEarning_FixedLessonRateId",
                table: "FixedLessonEarning",
                column: "FixedLessonRateId");

            migrationBuilder.CreateIndex(
                name: "IX_FixedLessonEarning_LessonSessionId_LessonRevision_IsReturn",
                table: "FixedLessonEarning",
                columns: new[] { "LessonSessionId", "LessonRevision", "IsReturn" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FixedLessonEarning_ReversesEarningId",
                table: "FixedLessonEarning",
                column: "ReversesEarningId",
                unique: true,
                filter: "\"ReversesEarningId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_FixedLessonEarning_TeacherId",
                table: "FixedLessonEarning",
                column: "TeacherId");

            migrationBuilder.CreateIndex(
                name: "IX_FixedLessonRate_CategoryId_ParticipantCount_CurrencyId_Star~",
                table: "FixedLessonRate",
                columns: new[] { "CategoryId", "ParticipantCount", "CurrencyId", "StartDate" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FixedLessonRate_CreatedByUserId",
                table: "FixedLessonRate",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_FixedLessonRate_CurrencyId",
                table: "FixedLessonRate",
                column: "CurrencyId");

            migrationBuilder.CreateIndex(
                name: "IX_FixedLessonRate_RequestId",
                table: "FixedLessonRate",
                column: "RequestId",
                unique: true);
            migrationBuilder.Sql("""
                -- Initial owner-provided 2026 TRY tariffs. IDs are resolved only for uniquely named categories.
                WITH defaults(family,capacity,amount) AS (VALUES
                 ('pilates',1,465),('pilates',2,555),('pilates',3,580),('pilates',4,660),('pilates',5,750),('pilates',6,800),('pilates',7,850),
                 ('fitness',1,490),('fitness',2,585),('fitness',3,580),
                 ('padel',1,1000),('padel',2,1500),('padel',3,1800),('padel',4,2100)),
                 categories AS (SELECT lower(trim(l."Name")) AS family, min(c."Id") AS id FROM "Category" c JOIN "Category_L" l ON l."CategoryId"=c."Id" JOIN "Language" language ON language."Id"=l."LanguageId"
                 WHERE language."Code"='TR' AND lower(trim(l."Name")) IN ('pilates','fitness','padel') GROUP BY lower(trim(l."Name")) HAVING count(DISTINCT c."Id")=1),
                 currency AS (SELECT min("Id") AS id FROM "Currency" WHERE "Code"='TRY' HAVING count(*)=1)
                INSERT INTO "FixedLessonRate" ("RequestId","CategoryId","ParticipantCount","CurrencyId","Amount","StartDate","EndDate","CreatedByUserId","CreatedAt")
                SELECT gen_random_uuid(),c.id,d.capacity,m.id,d.amount,DATE '2026-01-01',NULL,NULL,CURRENT_TIMESTAMP
                FROM defaults d JOIN categories c ON c.family=d.family CROSS JOIN currency m;
                
                CREATE FUNCTION pathoja_fixed_earning_immutable() RETURNS trigger LANGUAGE plpgsql AS $guard$
                BEGIN RAISE EXCEPTION 'Ders hakedis gecmisi degistirilemez veya silinemez. Duzeltme/iade kaydi ekleyiniz.' USING ERRCODE='23514'; END $guard$;
                CREATE TRIGGER TR_FixedLessonEarning_Immutable BEFORE UPDATE OR DELETE ON "FixedLessonEarning" FOR EACH ROW EXECUTE FUNCTION pathoja_fixed_earning_immutable();
                CREATE FUNCTION pathoja_fixed_rate_immutable() RETURNS trigger LANGUAGE plpgsql AS $guard$
                BEGIN
                 IF TG_OP='DELETE' THEN RAISE EXCEPTION 'Tarife gecmisi silinemez.' USING ERRCODE='23514'; END IF;
                 IF (to_jsonb(OLD)-'EndDate') IS DISTINCT FROM (to_jsonb(NEW)-'EndDate') THEN RAISE EXCEPTION 'Tarife gecmisi degistirilemez. Yeni donem tanimlayiniz.' USING ERRCODE='23514'; END IF;
                 RETURN NEW;
                END $guard$;
                CREATE TRIGGER TR_FixedLessonRate_Immutable BEFORE UPDATE OR DELETE ON "FixedLessonRate" FOR EACH ROW EXECUTE FUNCTION pathoja_fixed_rate_immutable();
                
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $guard$ BEGIN
                    IF EXISTS(SELECT 1 FROM "FixedLessonEarning") OR EXISTS(SELECT 1 FROM "FixedLessonRate" WHERE "CreatedByUserId" IS NOT NULL) THEN
                        RAISE EXCEPTION 'Hakediş/tarife kayıtları mevcut. Veri kaybını önlemek için migration geri alınamaz.';
                    END IF;
                END $guard$;
                DROP TRIGGER TR_FixedLessonEarning_Immutable ON "FixedLessonEarning";
                DROP TRIGGER TR_FixedLessonRate_Immutable ON "FixedLessonRate";
                DROP FUNCTION pathoja_fixed_earning_immutable();
                DROP FUNCTION pathoja_fixed_rate_immutable();
                """);
            migrationBuilder.DropTable(
                name: "FixedLessonEarning");

            migrationBuilder.DropTable(
                name: "FixedLessonRate");
        }
    }
}
