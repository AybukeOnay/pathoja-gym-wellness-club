using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace DataAccessLayer.Migrations
{
    /// <inheritdoc />
    public partial class addTeacherAgreementsSaleGiftAndVat : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "GiftLessonCount",
                table: "MemberPackage",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "SaleBaseAmount",
                table: "MemberPackage",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "State",
                table: "MemberPackage",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "VatAmount",
                table: "MemberPackage",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "VatPercentage",
                table: "MemberPackage",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "LessonEarningBatch",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    LessonSessionId = table.Column<int>(type: "integer", nullable: false),
                    LessonRevision = table.Column<int>(type: "integer", nullable: false),
                    PerformingTeacherId = table.Column<int>(type: "integer", nullable: false),
                    LessonTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CategoryId = table.Column<int>(type: "integer", nullable: false),
                    ParticipantCount = table.Column<int>(type: "integer", nullable: false),
                    CurrencyId = table.Column<int>(type: "integer", nullable: false),
                    CurrencyCode = table.Column<string>(type: "text", nullable: false),
                    FixedLessonRateId = table.Column<int>(type: "integer", nullable: true),
                    Revenue = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    TeacherTotal = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    ClubAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    IsReturn = table.Column<bool>(type: "boolean", nullable: false),
                    ReversesBatchId = table.Column<int>(type: "integer", nullable: true),
                    SourceMovementIds = table.Column<string>(type: "text", nullable: false),
                    ReferralSnapshotJson = table.Column<string>(type: "text", nullable: false),
                    MemberNames = table.Column<string>(type: "text", nullable: false),
                    PackageName = table.Column<string>(type: "text", nullable: false),
                    ActorUserId = table.Column<int>(type: "integer", nullable: false),
                    RecordedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Reason = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LessonEarningBatch", x => x.Id);
                    table.CheckConstraint("CK_LessonEarningBatch_Balance", "\"Revenue\"=\"TeacherTotal\"+\"ClubAmount\"");
                    table.ForeignKey(
                        name: "FK_LessonEarningBatch_FixedLessonRate_FixedLessonRateId",
                        column: x => x.FixedLessonRateId,
                        principalTable: "FixedLessonRate",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LessonEarningBatch_LessonEarningBatch_ReversesBatchId",
                        column: x => x.ReversesBatchId,
                        principalTable: "LessonEarningBatch",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LessonEarningBatch_LessonSession_LessonSessionId",
                        column: x => x.LessonSessionId,
                        principalTable: "LessonSession",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LessonEarningBatch_Teacher_PerformingTeacherId",
                        column: x => x.PerformingTeacherId,
                        principalTable: "Teacher",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LessonEarningBatch_User_ActorUserId",
                        column: x => x.ActorUserId,
                        principalTable: "User",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TeacherEarningAgreement",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TeacherId = table.Column<int>(type: "integer", nullable: false),
                    RequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    UseFixedRate = table.Column<bool>(type: "boolean", nullable: false),
                    ReferralPercentage = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: true),
                    CreatedByUserId = table.Column<int>(type: "integer", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeacherEarningAgreement", x => x.Id);
                    table.CheckConstraint("CK_TeacherAgreement_Dates", "\"EndDate\" IS NULL OR \"EndDate\">\"StartDate\"");
                    table.CheckConstraint("CK_TeacherAgreement_Percentage", "\"ReferralPercentage\" IS NULL OR \"ReferralPercentage\" BETWEEN 0 AND 100");
                    table.ForeignKey(
                        name: "FK_TeacherEarningAgreement_Teacher_TeacherId",
                        column: x => x.TeacherId,
                        principalTable: "Teacher",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TeacherEarningAgreement_User_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "User",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LessonEarningPayout",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    LessonEarningBatchId = table.Column<int>(type: "integer", nullable: false),
                    TeacherId = table.Column<int>(type: "integer", nullable: false),
                    TeacherEarningAgreementId = table.Column<int>(type: "integer", nullable: true),
                    FixedAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    ReferralAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    BasisAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    ReferralPercentage = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LessonEarningPayout", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LessonEarningPayout_LessonEarningBatch_LessonEarningBatchId",
                        column: x => x.LessonEarningBatchId,
                        principalTable: "LessonEarningBatch",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LessonEarningPayout_TeacherEarningAgreement_TeacherEarningA~",
                        column: x => x.TeacherEarningAgreementId,
                        principalTable: "TeacherEarningAgreement",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LessonEarningPayout_Teacher_TeacherId",
                        column: x => x.TeacherId,
                        principalTable: "Teacher",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_MemberPackage_Gift",
                table: "MemberPackage",
                sql: "\"GiftLessonCount\">=0 AND \"GiftLessonCount\"<=\"OriginalLessonCount\"");

            migrationBuilder.AddCheckConstraint(
                name: "CK_MemberPackage_State",
                table: "MemberPackage",
                sql: "\"State\" BETWEEN 0 AND 2");

            migrationBuilder.AddCheckConstraint(
                name: "CK_MemberPackage_VAT",
                table: "MemberPackage",
                sql: "\"VatPercentage\" IS NULL OR \"VatPercentage\" BETWEEN 0 AND 100");

            migrationBuilder.CreateIndex(
                name: "IX_LessonEarningBatch_ActorUserId",
                table: "LessonEarningBatch",
                column: "ActorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_LessonEarningBatch_FixedLessonRateId",
                table: "LessonEarningBatch",
                column: "FixedLessonRateId");

            migrationBuilder.CreateIndex(
                name: "IX_LessonEarningBatch_LessonSessionId_LessonRevision_IsReturn",
                table: "LessonEarningBatch",
                columns: new[] { "LessonSessionId", "LessonRevision", "IsReturn" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LessonEarningBatch_PerformingTeacherId",
                table: "LessonEarningBatch",
                column: "PerformingTeacherId");

            migrationBuilder.CreateIndex(
                name: "IX_LessonEarningBatch_ReversesBatchId",
                table: "LessonEarningBatch",
                column: "ReversesBatchId",
                unique: true,
                filter: "\"ReversesBatchId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_LessonEarningPayout_LessonEarningBatchId_TeacherId",
                table: "LessonEarningPayout",
                columns: new[] { "LessonEarningBatchId", "TeacherId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LessonEarningPayout_TeacherEarningAgreementId",
                table: "LessonEarningPayout",
                column: "TeacherEarningAgreementId");

            migrationBuilder.CreateIndex(
                name: "IX_LessonEarningPayout_TeacherId",
                table: "LessonEarningPayout",
                column: "TeacherId");

            migrationBuilder.CreateIndex(
                name: "IX_TeacherEarningAgreement_CreatedByUserId",
                table: "TeacherEarningAgreement",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_TeacherEarningAgreement_RequestId",
                table: "TeacherEarningAgreement",
                column: "RequestId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TeacherEarningAgreement_TeacherId_StartDate",
                table: "TeacherEarningAgreement",
                columns: new[] { "TeacherId", "StartDate" },
                unique: true);
            migrationBuilder.Sql("""
                -- Preserve existing owner-defined referral periods; enable the central fixed tariff alongside them.
                INSERT INTO "TeacherEarningAgreement" ("TeacherId","RequestId","UseFixedRate","ReferralPercentage","StartDate","EndDate","CreatedByUserId","CreatedAt")
                SELECT r."TeacherId",gen_random_uuid(),TRUE,r."Percentage",r."StartDate",r."EndDate",r."CreatedByUserId",CURRENT_TIMESTAMP FROM "TeacherCommissionRule" r;
                INSERT INTO "TeacherEarningAgreement" ("TeacherId","RequestId","UseFixedRate","ReferralPercentage","StartDate","EndDate","CreatedByUserId","CreatedAt")
                SELECT t."Id",gen_random_uuid(),TRUE,NULL,DATE '2026-01-01',NULL,NULL,CURRENT_TIMESTAMP FROM "Teacher" t WHERE NOT EXISTS(SELECT 1 FROM "TeacherEarningAgreement" a WHERE a."TeacherId"=t."Id");
                
                CREATE FUNCTION pathoja_owner_earnings_append_only() RETURNS trigger LANGUAGE plpgsql AS $guard$
                BEGIN RAISE EXCEPTION 'Hakedis gecmisi degistirilemez veya silinemez; iade ve yeni kayit ekleyiniz.' USING ERRCODE='23514'; END $guard$;
                CREATE TRIGGER TR_LessonEarningBatch_Immutable BEFORE UPDATE OR DELETE ON "LessonEarningBatch" FOR EACH ROW EXECUTE FUNCTION pathoja_owner_earnings_append_only();
                CREATE TRIGGER TR_LessonEarningPayout_Immutable BEFORE UPDATE OR DELETE ON "LessonEarningPayout" FOR EACH ROW EXECUTE FUNCTION pathoja_owner_earnings_append_only();
                CREATE FUNCTION pathoja_teacher_agreement_append_only() RETURNS trigger LANGUAGE plpgsql AS $guard$
                BEGIN
                 IF TG_OP='DELETE' OR (to_jsonb(OLD)-'EndDate') IS DISTINCT FROM (to_jsonb(NEW)-'EndDate') THEN RAISE EXCEPTION 'Gecmis egitmen anlasmasi degistirilemez. Yeni donem tanimlayiniz.' USING ERRCODE='23514'; END IF;
                 RETURN NEW;
                END $guard$;
                CREATE TRIGGER TR_TeacherEarningAgreement_Immutable BEFORE UPDATE OR DELETE ON "TeacherEarningAgreement" FOR EACH ROW EXECUTE FUNCTION pathoja_teacher_agreement_append_only();
                CREATE FUNCTION pathoja_preserve_initial_member_sale() RETURNS trigger LANGUAGE plpgsql AS $guard$
                BEGIN
                 IF ROW(OLD."SalePrice",OLD."OriginalLessonCount",OLD."GiftLessonCount",OLD."SaleBaseAmount",OLD."VatAmount",OLD."VatPercentage") IS DISTINCT FROM ROW(NEW."SalePrice",NEW."OriginalLessonCount",NEW."GiftLessonCount",NEW."SaleBaseAmount",NEW."VatAmount",NEW."VatPercentage") THEN
                 RAISE EXCEPTION 'Ilk satis ve vergi/hediye bilgisi degistirilemez; bakiye hareketi ekleyiniz.' USING ERRCODE='23514'; END IF;
                 RETURN NEW;
                END $guard$;
                CREATE TRIGGER TR_MemberPackage_InitialSale BEFORE UPDATE ON "MemberPackage" FOR EACH ROW EXECUTE FUNCTION pathoja_preserve_initial_member_sale();
                CREATE FUNCTION pathoja_check_payout_total() RETURNS trigger LANGUAGE plpgsql AS $guard$
                DECLARE batch_id integer; expected numeric; actual numeric;
                BEGIN
                 IF TG_TABLE_NAME='LessonEarningBatch' THEN batch_id:=NEW."Id"; ELSE batch_id:=NEW."LessonEarningBatchId"; END IF;
                 SELECT "TeacherTotal" INTO expected FROM "LessonEarningBatch" WHERE "Id"=batch_id;
                 SELECT COALESCE(SUM("FixedAmount"+"ReferralAmount"),0) INTO actual FROM "LessonEarningPayout" WHERE "LessonEarningBatchId"=batch_id;
                 IF expected IS DISTINCT FROM actual THEN RAISE EXCEPTION 'Toplam egitmen hakedisi kisi paylariyla uyusmuyor.' USING ERRCODE='23514'; END IF;
                 RETURN NEW;
                END $guard$;
                CREATE CONSTRAINT TRIGGER TR_LessonEarningBatch_PayoutBalance AFTER INSERT ON "LessonEarningBatch" DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION pathoja_check_payout_total();
                CREATE CONSTRAINT TRIGGER TR_LessonEarningPayout_PayoutBalance AFTER INSERT ON "LessonEarningPayout" DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION pathoja_check_payout_total();
                
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $guard$ BEGIN
                    IF EXISTS(SELECT 1 FROM "LessonEarningBatch") OR EXISTS(SELECT 1 FROM "MemberPackage" WHERE "SaleBaseAmount" IS NOT NULL OR "GiftLessonCount">0 OR "State"<>0 OR "VatAmount">0) OR EXISTS(SELECT 1 FROM "TeacherEarningAgreement" WHERE "CreatedByUserId" IS NOT NULL) THEN RAISE EXCEPTION 'Satis/anlasma/hakedis bilgileri var; veri kaybini onlemek icin migration geri alinamaz.'; END IF;
                END $guard$;
                DROP TRIGGER TR_LessonEarningBatch_PayoutBalance ON "LessonEarningBatch";
                DROP TRIGGER TR_LessonEarningPayout_PayoutBalance ON "LessonEarningPayout";
                DROP TRIGGER TR_LessonEarningBatch_Immutable ON "LessonEarningBatch";
                DROP TRIGGER TR_LessonEarningPayout_Immutable ON "LessonEarningPayout";
                DROP TRIGGER TR_TeacherEarningAgreement_Immutable ON "TeacherEarningAgreement";
                DROP TRIGGER TR_MemberPackage_InitialSale ON "MemberPackage";
                DROP FUNCTION pathoja_owner_earnings_append_only();
                DROP FUNCTION pathoja_teacher_agreement_append_only();
                DROP FUNCTION pathoja_preserve_initial_member_sale();
                DROP FUNCTION pathoja_check_payout_total();
                """);
            migrationBuilder.DropTable(
                name: "LessonEarningPayout");

            migrationBuilder.DropTable(
                name: "LessonEarningBatch");

            migrationBuilder.DropTable(
                name: "TeacherEarningAgreement");

            migrationBuilder.DropCheckConstraint(
                name: "CK_MemberPackage_Gift",
                table: "MemberPackage");

            migrationBuilder.DropCheckConstraint(
                name: "CK_MemberPackage_State",
                table: "MemberPackage");

            migrationBuilder.DropCheckConstraint(
                name: "CK_MemberPackage_VAT",
                table: "MemberPackage");

            migrationBuilder.DropColumn(
                name: "GiftLessonCount",
                table: "MemberPackage");

            migrationBuilder.DropColumn(
                name: "SaleBaseAmount",
                table: "MemberPackage");

            migrationBuilder.DropColumn(
                name: "State",
                table: "MemberPackage");

            migrationBuilder.DropColumn(
                name: "VatAmount",
                table: "MemberPackage");

            migrationBuilder.DropColumn(
                name: "VatPercentage",
                table: "MemberPackage");
        }
    }
}
