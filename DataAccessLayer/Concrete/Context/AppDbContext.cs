using EntityLayer.Concrete;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DataAccessLayer.Concrete.Context
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options): base(options) { }

        public DbSet<About> About { get; set; }
        public DbSet<About_L> About_L { get; set; }
        public DbSet<Branch> Branch { get; set; }
        public DbSet<Campaign> Campaign { get; set; }
        public DbSet<Campaign_L> Campaign_L { get; set; }
        public DbSet<Category> Category { get; set; }
        public DbSet<Category_L> Category_L { get; set; }
        public DbSet<CategoryBranch> CategoryBranch { get; set; }
        public DbSet<CategoryTeacher> CategoryTeacher { get; set; }
        public DbSet<Currency> Currency { get; set; }
        public DbSet<Language> Language { get; set; }
        public DbSet<Member> Member { get; set; }
        public DbSet<MemberTeacher> MemberTeacher { get; set; }
        public DbSet<Option> Option { get; set; }
        public DbSet<Option_L> Option_L { get; set; }
        public DbSet<Payment> Payment { get; set; }
        public DbSet<PaymentMethod> PaymentMethod { get; set; }
        public DbSet<Policy> Policy { get; set; }
        public DbSet<Policy_L> Policy_L { get; set; }
        public DbSet<Product> Product { get; set; }
        public DbSet<Product_L> Product_L { get; set; }
        public DbSet<ProductOption> ProductOption { get; set; }
        public DbSet<ProductPrice> ProductPrice { get; set; }
        public DbSet<Teacher> Teacher { get; set; }
        public DbSet<TeacherEarningAgreement> TeacherEarningAgreement {get;set;}
        public DbSet<LessonEarningBatch> LessonEarningBatch {get;set;}
        public DbSet<LessonEarningPayout> LessonEarningPayout {get;set;}
        public DbSet<FixedLessonRate> FixedLessonRate { get; set; }
        public DbSet<FixedLessonEarning> FixedLessonEarning { get; set; }
        public DbSet<TeacherCommissionRule> TeacherCommissionRule { get; set; }
        public DbSet<User> User { get; set; }
        public DbSet<TeacherCategoryBranch> TeacherCategoryBranch { get; set; }
        public DbSet<TeacherCertification> TeacherCertification { get; set; }
        public DbSet<TeacherBranch> TeacherBranch { get; set; }
        public DbSet<Contact> Contact { get; set; }
        public DbSet<ProductFeature> ProductFeature { get; set; }
        public DbSet<Skill> Skill { get; set; }
        public DbSet<Skill_L> Skill_L { get; set; }
        public DbSet<TeacherSkill> TeacherSkill { get; set; }
        public DbSet<LowLessonNotification> LowLessonNotification { get; set; }
        public DbSet<LessonSession> LessonSession { get; set; }
        public DbSet<LessonParticipant> LessonParticipant { get; set; }
        public DbSet<LessonHistory> LessonHistory { get; set; }
        public DbSet<MemberPackageGroup> MemberPackageGroup { get; set; }
        public DbSet<MemberPackageMovement> MemberPackageMovement { get; set; }
        public DbSet<MemberPackage> MemberPackage { get; set; }
        public DbSet<MemberPackageGroupTeacher> MemberPackageGroupTeacher { get; set; }

        public DbSet<LessonGroup> LessonGroup { get; set; }
        public DbSet<LessonGroupMember> LessonGroupMember { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {

            modelBuilder.Entity<Category>()
                .HasOne(c => c.ParentCategory)
                .WithMany(c => c.SubCategories)
                .HasForeignKey(c => c.ParentCategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            //About
            modelBuilder.Entity<About_L>()
                .HasKey(al => new { al.AboutId, al.LanguageId });

            modelBuilder.Entity<About_L>()
               .HasOne(al => al.About)
               .WithMany(a => a.About_L)
               .HasForeignKey(al => al.AboutId);

            modelBuilder.Entity<About_L>()
                .HasOne(x => x.Language)
                .WithMany(x => x.About_L)
                .HasForeignKey(x => x.LanguageId);

            //CAMPAIGN
            modelBuilder.Entity<Campaign_L>()
                .HasKey(cl => new { cl.CampaignId, cl.LanguageId });

            modelBuilder.Entity<Campaign_L>()
               .HasOne(cl => cl.Campaign)
               .WithMany(c => c.Campaign_L)
               .HasForeignKey(cl => cl.CampaignId);

            modelBuilder.Entity<Campaign_L>()
                .HasOne(x => x.Language)
                .WithMany(x => x.Campaign_L)
                .HasForeignKey(x => x.LanguageId);

            //CATEGORY
            modelBuilder.Entity<Category_L>()
                .HasKey(cl => new { cl.CategoryId, cl.LanguageId });

            modelBuilder.Entity<Category_L>()
               .HasOne(cl => cl.Category)
               .WithMany(c => c.Category_L)
               .HasForeignKey(cl => cl.CategoryId);

            modelBuilder.Entity<Category_L>()
                .HasOne(x => x.Language)
                .WithMany(x => x.Category_L)
                .HasForeignKey(x => x.LanguageId);

            //OPTION
            modelBuilder.Entity<Option_L>()
                .HasKey(ol => new { ol.OptionId, ol.LanguageId });

            modelBuilder.Entity<Option_L>()
               .HasOne(ol => ol.Option)
               .WithMany(o => o.Option_L)
               .HasForeignKey(ol => ol.OptionId);

            modelBuilder.Entity<Option_L>()
                .HasOne(x => x.Language)
                .WithMany(x => x.Option_L)
                .HasForeignKey(x => x.LanguageId);

            //POLICY
            modelBuilder.Entity<Policy_L>()
                .HasKey(pl => new { pl.PolicyId, pl.LanguageId });

            modelBuilder.Entity<Policy_L>()
               .HasOne(pl => pl.Policy)
               .WithMany(p => p.Policy_L)
               .HasForeignKey(pl => pl.PolicyId);

            modelBuilder.Entity<Policy_L>()
                .HasOne(x => x.Language)
                .WithMany(x => x.Policy_L)
                .HasForeignKey(x => x.LanguageId);

            //PRODUCT
            modelBuilder.Entity<Product_L>()
                .HasKey(pl => new { pl.ProductId, pl.LanguageId });

            modelBuilder.Entity<Product_L>()
               .HasOne(pl => pl.Product)
               .WithMany(p => p.Product_L)
               .HasForeignKey(pl => pl.ProductId);

            modelBuilder.Entity<Product_L>()
                .HasOne(pl => pl.Language)
                .WithMany(l => l.Product_L)
                .HasForeignKey(pl => pl.LanguageId);

            modelBuilder.Entity<Product>()
                .HasOne(x => x.ParentProduct)
                .WithMany(x => x.SubProducts)
                .HasForeignKey(x => x.ParentProductId)
                .OnDelete(DeleteBehavior.Restrict);

            //SKILL
            modelBuilder.Entity<Skill_L>()
                .HasKey(cl => new { cl.SkillId, cl.LanguageId });

            modelBuilder.Entity<Skill_L>()
               .HasOne(cl => cl.Skill)
               .WithMany(c => c.Skill_L)
               .HasForeignKey(cl => cl.SkillId);

            modelBuilder.Entity<Skill_L>()
                .HasOne(x => x.Language)
                .WithMany(x => x.Skill_L)
                .HasForeignKey(x => x.LanguageId);

            modelBuilder.Entity<TeacherSkill>()
                .HasKey(x => new { x.TeacherId, x.SkillId });

            modelBuilder.Entity<TeacherSkill>()
                .HasOne(x => x.Teacher)
                .WithMany(t => t.TeacherSkills)
                .HasForeignKey(x => x.TeacherId);

            modelBuilder.Entity<TeacherSkill>()
                .HasOne(x => x.Skill)
                .WithMany(s => s.TeacherSkills)
                .HasForeignKey(x => x.SkillId);

            //TEACHER SKILL
            modelBuilder.Entity<TeacherSkill>()
                .HasKey(x => new { x.TeacherId, x.SkillId });

            modelBuilder.Entity<TeacherSkill>()
                .HasOne(x => x.Teacher)
                .WithMany(t => t.TeacherSkills)
                .HasForeignKey(x => x.TeacherId);

            modelBuilder.Entity<TeacherSkill>()
                .HasOne(x => x.Skill)
                .WithMany(s => s.TeacherSkills)
                .HasForeignKey(x => x.SkillId);

            modelBuilder.Entity<ProductPrice>()
                .HasOne(price => price.ProductFeature)
                .WithMany(feature => feature.ProductPrices)
                .HasForeignKey(price => price.ProductFeatureId)
                .OnDelete(DeleteBehavior.Restrict);

            // Lesson
            modelBuilder.Entity<LessonSession>()
                .HasOne(lesson => lesson.Teacher)
                .WithMany()
                .HasForeignKey(lesson => lesson.TeacherId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<LessonSession>()
                .HasOne(lesson => lesson.CategoryBranch)
                .WithMany()
                .HasForeignKey(lesson => lesson.CategoryBranchId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<LessonSession>()
                .HasOne(lesson => lesson.ReviewedByUser)
                .WithMany()
                .HasForeignKey(lesson => lesson.ReviewedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<LessonSession>()
                .Property(lesson => lesson.Notes)
                .HasMaxLength(1000);

            modelBuilder.Entity<LessonSession>()
                .Property(lesson => lesson.ReviewNote)
                .HasMaxLength(500);

            modelBuilder.Entity<LessonSession>()
                .HasIndex(lesson => new { lesson.TeacherId, lesson.StartTime });

            modelBuilder.Entity<LessonParticipant>()
                .HasOne(participant => participant.LessonSession)
                .WithMany(lesson => lesson.Participants)
                .HasForeignKey(participant => participant.LessonSessionId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<LessonParticipant>()
                .HasOne(participant => participant.Member)
                .WithMany()
                .HasForeignKey(participant => participant.MemberId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<LessonParticipant>()
                .HasIndex(participant => new
                {
                    participant.LessonSessionId,
                    participant.MemberId
                })
                .IsUnique();

            modelBuilder.Entity<LessonHistory>().HasOne(x => x.LessonSession)
                .WithMany(x => x.History).HasForeignKey(x => x.LessonSessionId)
                .OnDelete(DeleteBehavior.Restrict);
                        modelBuilder.Entity<LessonHistory>().HasOne(x => x.ActorUser)
                            .WithMany().HasForeignKey(x => x.ActorUserId)
                            .OnDelete(DeleteBehavior.Restrict);
                        modelBuilder.Entity<LessonHistory>()
                            .HasIndex(x => new { x.LessonSessionId, x.Revision }).IsUnique();
                        modelBuilder.Entity<LessonHistory>().Property(x => x.BeforeJson).HasColumnType("text");
                        modelBuilder.Entity<LessonHistory>().Property(x => x.AfterJson).HasColumnType("text");

            modelBuilder.Entity<LessonSession>().HasOne(x => x.LessonGroup).WithMany().HasForeignKey(x => x.LessonGroupId).OnDelete(DeleteBehavior.Restrict);

            // Teaching groups are independent of package sales and instructor assignments.
            modelBuilder.Entity<LessonGroup>().HasOne(x => x.Branch).WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<LessonGroup>().HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<LessonGroup>().HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<LessonGroup>().HasOne(x => x.CreatedByUser).WithMany().HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<LessonGroup>().HasIndex(x => new { x.BranchId, x.Active });
            modelBuilder.Entity<LessonGroupMember>().HasOne(x => x.LessonGroup).WithMany(x => x.Members).HasForeignKey(x => x.LessonGroupId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<LessonGroupMember>().HasOne(x => x.MemberPackage).WithMany().HasForeignKey(x => x.MemberPackageId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<LessonGroupMember>().HasIndex(x => x.MemberPackageId).IsUnique().HasFilter("\"Active\" = TRUE");

            //ÜYE-PAKET İLİŞKİLERİ
            modelBuilder.Entity<MemberPackageGroup>()
                .HasOne(x => x.Product)
                .WithMany()
                .HasForeignKey(x => x.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<MemberPackageGroup>()
                .HasOne(x => x.ProductFeature)
                .WithMany()
                .HasForeignKey(x => x.ProductFeatureId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<MemberPackageGroup>()
                .HasOne(x => x.ProductPrice)
                .WithMany()
                .HasForeignKey(x => x.ProductPriceId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<MemberPackageGroup>()
                .HasOne(x => x.Branch)
                .WithMany()
                .HasForeignKey(x => x.BranchId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<MemberPackageGroup>()
                .HasOne(x => x.Currency)
                .WithMany()
                .HasForeignKey(x => x.CurrencyId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<MemberPackageGroup>()
                .HasOne(x => x.CreatedByUser)
                .WithMany()
                .HasForeignKey(x => x.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<MemberPackage>()
                .HasOne(x => x.MemberPackageGroup)
                .WithMany(x => x.MemberPackages)
                .HasForeignKey(x => x.MemberPackageGroupId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<MemberPackage>()
                .HasOne(x => x.Member)
                .WithMany()
                .HasForeignKey(x => x.MemberId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<MemberPackageGroup>()
                .HasIndex(x => x.RequestId)
                .IsUnique();

            modelBuilder.Entity<MemberPackageGroup>()
                .HasIndex(x => new { x.ProductId, x.SoldAt });

            modelBuilder.Entity<MemberPackage>()
                .HasIndex(x => new { x.MemberPackageGroupId, x.MemberId })
                .IsUnique();

            modelBuilder.Entity<MemberPackageGroup>()
                .Property(x => x.ReferencePricePerPerson)
                .HasPrecision(18, 2);

            modelBuilder.Entity<MemberPackageGroup>()
                .Property(x => x.ReferenceNetPricePerPerson)
                .HasPrecision(18, 2);

            modelBuilder.Entity<MemberPackageGroup>()
                .Property(x => x.TotalSalePrice)
                .HasPrecision(18, 2);

            modelBuilder.Entity<MemberPackage>()
                .Property(x => x.SalePrice)
                .HasPrecision(18, 2);

            modelBuilder.Entity<LessonSession>().HasOne(x => x.PackageSnapshot).WithMany().HasForeignKey(x => x.PackageSnapshotId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<LessonParticipant>().HasOne(x => x.MemberPackage).WithMany().HasForeignKey(x => x.MemberPackageId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<TeacherEarningAgreement>().HasOne(a=>a.Teacher).WithMany().HasForeignKey(a=>a.TeacherId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<TeacherEarningAgreement>().HasOne(a=>a.CreatedByUser).WithMany().HasForeignKey(a=>a.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<TeacherEarningAgreement>().HasIndex(a=>a.RequestId).IsUnique();
            modelBuilder.Entity<TeacherEarningAgreement>().HasIndex(a=>new{a.TeacherId,a.StartDate}).IsUnique();
            modelBuilder.Entity<TeacherEarningAgreement>().Property(a=>a.FixedAmount).HasPrecision(18,2);
            modelBuilder.Entity<TeacherEarningAgreement>().HasOne(a=>a.FixedCurrency).WithMany().HasForeignKey(a=>a.FixedCurrencyId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<TeacherEarningAgreement>().ToTable(t=>t.HasCheckConstraint("CK_TeacherAgreement_FixedAmount","(\"FixedAmount\" IS NULL AND \"FixedCurrencyId\" IS NULL) OR (\"UseFixedRate\" AND \"FixedAmount\" IS NOT NULL AND \"FixedAmount\" >= 0 AND \"FixedCurrencyId\" IS NOT NULL)"));
            modelBuilder.Entity<TeacherEarningAgreement>().Property(a=>a.ReferralPercentage).HasPrecision(5,2);
            modelBuilder.Entity<TeacherEarningAgreement>().ToTable(t=>{t.HasCheckConstraint("CK_TeacherAgreement_Percentage","\"ReferralPercentage\" IS NULL OR \"ReferralPercentage\" BETWEEN 0 AND 100");t.HasCheckConstraint("CK_TeacherAgreement_Dates","\"EndDate\" IS NULL OR \"EndDate\">\"StartDate\"");});
            modelBuilder.Entity<LessonEarningBatch>().HasOne(b=>b.LessonSession).WithMany().HasForeignKey(b=>b.LessonSessionId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<LessonEarningBatch>().HasOne(b=>b.PerformingTeacher).WithMany().HasForeignKey(b=>b.PerformingTeacherId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<LessonEarningBatch>().HasOne(b=>b.FixedLessonRate).WithMany().HasForeignKey(b=>b.FixedLessonRateId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<LessonEarningBatch>().HasOne(b=>b.ActorUser).WithMany().HasForeignKey(b=>b.ActorUserId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<LessonEarningBatch>().HasOne(b=>b.ReversesBatch).WithMany().HasForeignKey(b=>b.ReversesBatchId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<LessonEarningBatch>().HasIndex(b=>b.ReversesBatchId).IsUnique().HasFilter("\"ReversesBatchId\" IS NOT NULL");
            modelBuilder.Entity<LessonEarningBatch>().HasIndex(b=>new{b.LessonSessionId,b.LessonRevision,b.IsReturn}).IsUnique();
            modelBuilder.Entity<LessonEarningBatch>().Property(b=>b.Revenue).HasPrecision(18,2);modelBuilder.Entity<LessonEarningBatch>().Property(b=>b.TeacherTotal).HasPrecision(18,2);modelBuilder.Entity<LessonEarningBatch>().Property(b=>b.ClubAmount).HasPrecision(18,2);
            modelBuilder.Entity<LessonEarningBatch>().ToTable(t=>t.HasCheckConstraint("CK_LessonEarningBatch_Balance","\"Revenue\"=\"TeacherTotal\"+\"ClubAmount\""));
            modelBuilder.Entity<LessonEarningPayout>().HasOne(p=>p.Batch).WithMany(b=>b.Payouts).HasForeignKey(p=>p.LessonEarningBatchId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<LessonEarningPayout>().HasOne(p=>p.Teacher).WithMany().HasForeignKey(p=>p.TeacherId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<LessonEarningPayout>().HasOne(p=>p.Agreement).WithMany().HasForeignKey(p=>p.TeacherEarningAgreementId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<LessonEarningPayout>().HasIndex(p=>new{p.LessonEarningBatchId,p.TeacherId}).IsUnique();
            modelBuilder.Entity<LessonEarningPayout>().Property(p=>p.FixedAmount).HasPrecision(18,2);modelBuilder.Entity<LessonEarningPayout>().Property(p=>p.ReferralAmount).HasPrecision(18,2);modelBuilder.Entity<LessonEarningPayout>().Property(p=>p.BasisAmount).HasPrecision(18,2);modelBuilder.Entity<LessonEarningPayout>().Property(p=>p.ReferralPercentage).HasPrecision(5,2);
            modelBuilder.Entity<MemberPackage>().Property(p=>p.SaleBaseAmount).HasPrecision(18,2);modelBuilder.Entity<MemberPackage>().Property(p=>p.VatAmount).HasPrecision(18,2);modelBuilder.Entity<MemberPackage>().Property(p=>p.VatPercentage).HasPrecision(5,2);
            modelBuilder.Entity<MemberPackage>().ToTable(t=>{t.HasCheckConstraint("CK_MemberPackage_Gift","\"GiftLessonCount\">=0 AND \"GiftLessonCount\"<=\"OriginalLessonCount\"");t.HasCheckConstraint("CK_MemberPackage_VAT","\"VatPercentage\" IS NULL OR \"VatPercentage\" BETWEEN 0 AND 100");t.HasCheckConstraint("CK_MemberPackage_State","\"State\" BETWEEN 0 AND 2");});
            modelBuilder.Entity<FixedLessonRate>().HasOne(r=>r.Category).WithMany().HasForeignKey(r=>r.CategoryId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<FixedLessonRate>().HasOne(r=>r.Currency).WithMany().HasForeignKey(r=>r.CurrencyId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<FixedLessonRate>().HasOne(r=>r.CreatedByUser).WithMany().HasForeignKey(r=>r.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<FixedLessonRate>().Property(r=>r.Amount).HasPrecision(18,2);
            modelBuilder.Entity<FixedLessonRate>().HasIndex(r=>r.RequestId).IsUnique();
            modelBuilder.Entity<FixedLessonRate>().HasIndex(r=>new{r.CategoryId,r.ParticipantCount,r.CurrencyId,r.StartDate}).IsUnique();
            modelBuilder.Entity<FixedLessonRate>().ToTable(t=>{t.HasCheckConstraint("CK_FixedLessonRate_Amount","\"Amount\" >= 0");t.HasCheckConstraint("CK_FixedLessonRate_Capacity","\"ParticipantCount\" BETWEEN 1 AND 100");t.HasCheckConstraint("CK_FixedLessonRate_Dates","\"EndDate\" IS NULL OR \"EndDate\" > \"StartDate\"");});
            modelBuilder.Entity<FixedLessonEarning>().HasOne(e=>e.LessonSession).WithMany().HasForeignKey(e=>e.LessonSessionId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<FixedLessonEarning>().HasOne(e=>e.Teacher).WithMany().HasForeignKey(e=>e.TeacherId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<FixedLessonEarning>().HasOne(e=>e.FixedLessonRate).WithMany().HasForeignKey(e=>e.FixedLessonRateId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<FixedLessonEarning>().HasOne(e=>e.ActorUser).WithMany().HasForeignKey(e=>e.ActorUserId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<FixedLessonEarning>().HasOne(e=>e.ReversesEarning).WithMany().HasForeignKey(e=>e.ReversesEarningId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<FixedLessonEarning>().HasIndex(e=>e.ReversesEarningId).IsUnique().HasFilter("\"ReversesEarningId\" IS NOT NULL");
            modelBuilder.Entity<FixedLessonEarning>().HasIndex(e=>new{e.LessonSessionId,e.LessonRevision,e.IsReturn}).IsUnique();
            modelBuilder.Entity<FixedLessonEarning>().Property(e=>e.Revenue).HasPrecision(18,2);
            modelBuilder.Entity<FixedLessonEarning>().Property(e=>e.TeacherAmount).HasPrecision(18,2);
            modelBuilder.Entity<FixedLessonEarning>().Property(e=>e.ClubAmount).HasPrecision(18,2);
            modelBuilder.Entity<FixedLessonEarning>().ToTable(t=>t.HasCheckConstraint("CK_FixedLessonEarning_Balance","\"Revenue\" = \"TeacherAmount\" + \"ClubAmount\""));
            modelBuilder.Entity<TeacherCommissionRule>().HasOne(r=>r.Teacher).WithMany().HasForeignKey(r=>r.TeacherId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<TeacherCommissionRule>().HasOne(r=>r.CreatedByUser).WithMany().HasForeignKey(r=>r.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<TeacherCommissionRule>().HasIndex(r=>r.RequestId).IsUnique();
            modelBuilder.Entity<TeacherCommissionRule>().HasIndex(r=>new{r.TeacherId,r.StartDate}).IsUnique();
            modelBuilder.Entity<TeacherCommissionRule>().Property(r=>r.Percentage).HasPrecision(5,2);
            modelBuilder.Entity<TeacherCommissionRule>().ToTable(t=>{
                t.HasCheckConstraint("CK_TeacherCommissionRule_Percentage","\"Percentage\" >= 0 AND \"Percentage\" <= 100");
                t.HasCheckConstraint("CK_TeacherCommissionRule_Dates","\"EndDate\" IS NULL OR \"EndDate\" > \"StartDate\"");
            });
            modelBuilder.Entity<MemberPackageMovement>().HasOne(m=>m.TeacherCommissionRule).WithMany().HasForeignKey(m=>m.TeacherCommissionRuleId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<MemberPackageMovement>().Property(m=>m.TeacherShareRate).HasPrecision(5,2);
            modelBuilder.Entity<MemberPackageMovement>().Property(m=>m.TeacherShareAmount).HasPrecision(18,2);
            modelBuilder.Entity<MemberPackageMovement>().Property(m=>m.ClubShareAmount).HasPrecision(18,2);
            modelBuilder.Entity<Member>().HasOne(m=>m.ReferredByTeacher).WithMany().HasForeignKey(m=>m.ReferredByTeacherId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<MemberPackageMovement>().HasOne(x => x.LessonSession).WithMany().HasForeignKey(x => x.LessonSessionId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<MemberPackageMovement>().HasOne(x => x.ReversesMovement).WithMany().HasForeignKey(x => x.ReversesMovementId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<MemberPackageMovement>().Property(x => x.UnitAmount).HasPrecision(18, 2);
            modelBuilder.Entity<MemberPackageMovement>().HasIndex(x => x.ReversesMovementId).IsUnique().HasFilter("\"ReversesMovementId\" IS NOT NULL");
            modelBuilder.Entity<MemberPackageMovement>().HasIndex(x => new { x.LessonSessionId, x.MemberPackageId, x.LessonRevision, x.Type }).IsUnique().HasFilter("\"LessonSessionId\" IS NOT NULL");
            modelBuilder.Entity<LowLessonNotification>().HasOne(x => x.Member).WithMany().HasForeignKey(x => x.MemberId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<LowLessonNotification>().HasOne(x => x.CreatedByUser).WithMany().HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<LowLessonNotification>().HasIndex(x => new { x.BatchId, x.MemberId, x.Channel }).IsUnique();
            modelBuilder.Entity<LowLessonNotification>().HasIndex(x => new { x.Status, x.Id });
            modelBuilder.Entity<LowLessonNotification>().Property(x => x.Body).HasColumnType("text");

            modelBuilder.Entity<MemberPackage>().Property(x => x.CurrentPrice).HasPrecision(18, 2);
            modelBuilder.Entity<MemberPackageMovement>().HasOne(x => x.MemberPackage).WithMany(x => x.Movements).HasForeignKey(x => x.MemberPackageId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<MemberPackageMovement>().HasOne(x => x.ActorUser).WithMany().HasForeignKey(x => x.ActorUserId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<MemberPackageMovement>().HasIndex(x => x.RequestId).IsUnique();
            modelBuilder.Entity<MemberPackageMovement>().HasIndex(x => new { x.MemberPackageId, x.Revision }).IsUnique();
            modelBuilder.Entity<MemberPackageMovement>().Property(x => x.BeforeAmount).HasPrecision(18, 2);
            modelBuilder.Entity<MemberPackageMovement>().Property(x => x.AfterAmount).HasPrecision(18, 2);
            modelBuilder.Entity<MemberPackageMovement>().Property(x => x.UsedAmountAtChange).HasPrecision(18, 2);
            modelBuilder.Entity<MemberPackageMovement>().Property(x => x.BeforeLotsJson).HasColumnType("text");
            modelBuilder.Entity<MemberPackageMovement>().Property(x => x.AfterLotsJson).HasColumnType("text");

            //PAKET-EĞİTMEN İLİŞKİSİ
            modelBuilder.Entity<MemberPackageGroupTeacher>()
                .HasOne(x => x.MemberPackageGroup)
                .WithMany(x => x.TeacherAssignments)
                .HasForeignKey(x => x.MemberPackageGroupId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<MemberPackageGroupTeacher>()
                .HasOne(x => x.Teacher)
                .WithMany()
                .HasForeignKey(x => x.TeacherId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<MemberPackageGroupTeacher>()
                .HasOne(x => x.CategoryBranch)
                .WithMany()
                .HasForeignKey(x => x.CategoryBranchId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<MemberPackageGroupTeacher>()
                .HasOne(x => x.AssignedByUser)
                .WithMany()
                .HasForeignKey(x => x.AssignedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Bir satış grubunun yalnızca bir aktif eğitmen ataması olabilir.
            modelBuilder.Entity<MemberPackageGroupTeacher>()
                .HasIndex(x => x.MemberPackageGroupId)
                .IsUnique()
                .HasFilter("\"Active\" = TRUE");
        }

        private void EnsureHistoryIsAppendOnly()
        {
            if(ChangeTracker.Entries<LessonGroup>().Any(e=>e.State==EntityState.Deleted) || ChangeTracker.Entries<LessonGroupMember>().Any(e=>e.State==EntityState.Deleted) || ChangeTracker.Entries<MemberPackageGroup>().Any(e=>e.State==EntityState.Deleted) || ChangeTracker.Entries<MemberPackage>().Any(e=>e.State==EntityState.Deleted))
                throw new InvalidOperationException("Grup, eşleşme ve satılan paket geçmişi silinemez. Grubu pasife alınız.");
            if(ChangeTracker.Entries<LessonGroup>().Any(e=>e.State==EntityState.Modified && (bool)e.OriginalValues[nameof(EntityLayer.Concrete.LessonGroup.HasLessonHistory)]! && !(bool)e.CurrentValues[nameof(EntityLayer.Concrete.LessonGroup.HasLessonHistory)]!))
                throw new InvalidOperationException("Grubun ders geçmişi bilgisi kaldırılamaz.");
            if(ChangeTracker.Entries<LessonEarningBatch>().Any(e=>e.State is EntityState.Modified or EntityState.Deleted) || ChangeTracker.Entries<LessonEarningPayout>().Any(e=>e.State is EntityState.Modified or EntityState.Deleted))throw new InvalidOperationException("Hakediş hareketleri değiştirilemez veya silinemez.");
            if(ChangeTracker.Entries<TeacherEarningAgreement>().Any(e=>e.State==EntityState.Deleted || e.State==EntityState.Modified && e.Properties.Any(p=>p.IsModified && p.Metadata.Name!=nameof(EntityLayer.Concrete.TeacherEarningAgreement.EndDate))))throw new InvalidOperationException("Geçmiş eğitmen anlaşması değiştirilemez. Yeni dönem ekleyiniz.");
            if(ChangeTracker.Entries<FixedLessonEarning>().Any(e=>e.State is EntityState.Modified or EntityState.Deleted))throw new InvalidOperationException("Hakediş geçmişi değiştirilemez veya silinemez.");
            if(ChangeTracker.Entries<FixedLessonRate>().Any(e=>e.State==EntityState.Deleted || e.State==EntityState.Modified && e.Properties.Any(p=>p.IsModified && p.Metadata.Name!=nameof(EntityLayer.Concrete.FixedLessonRate.EndDate))))throw new InvalidOperationException("Geçmiş tarife değiştirilemez. Yeni dönem ekleyiniz.");
            foreach(var rule in ChangeTracker.Entries<TeacherCommissionRule>()){
                if(rule.State==EntityState.Deleted || rule.State==EntityState.Modified && rule.Properties.Any(p=>p.IsModified && p.Metadata.Name!=nameof(EntityLayer.Concrete.TeacherCommissionRule.EndDate)))
                    throw new InvalidOperationException("Geçmiş oran tanımı değiştirilemez. Yeni başlangıç tarihiyle yeni bir oran tanımlayınız.");
            }
            if (ChangeTracker.Entries<MemberPackageMovement>().Any(entry => entry.State is EntityState.Modified or EntityState.Deleted))
                throw new InvalidOperationException("Paket hareket geçmişi değiştirilemez veya silinemez.");
            foreach (var entry in ChangeTracker.Entries<MemberPackage>().Where(x => x.State == EntityState.Modified))
                if (new[]{nameof(EntityLayer.Concrete.MemberPackage.GiftLessonCount),nameof(EntityLayer.Concrete.MemberPackage.SaleBaseAmount),nameof(EntityLayer.Concrete.MemberPackage.VatPercentage),nameof(EntityLayer.Concrete.MemberPackage.VatAmount)}.Any(n=>!Equals(entry.OriginalValues[n],entry.CurrentValues[n])) || !Equals(entry.OriginalValues[nameof(EntityLayer.Concrete.MemberPackage.SalePrice)], entry.CurrentValues[nameof(EntityLayer.Concrete.MemberPackage.SalePrice)]) ||
                    !Equals(entry.OriginalValues[nameof(EntityLayer.Concrete.MemberPackage.OriginalLessonCount)], entry.CurrentValues[nameof(EntityLayer.Concrete.MemberPackage.OriginalLessonCount)]))
                    throw new InvalidOperationException("İlk paket satışı değiştirilemez. Yeni bir paket hareketi oluşturunuz.");
            if (ChangeTracker.Entries<LessonHistory>().Any(entry =>
                entry.State == EntityState.Modified || entry.State == EntityState.Deleted))
                throw new InvalidOperationException("Ders işlem geçmişi değiştirilemez veya silinemez.");
        }

        public override int SaveChanges(bool acceptAllChangesOnSuccess)
        {
            EnsureHistoryIsAppendOnly();
            return base.SaveChanges(acceptAllChangesOnSuccess);
        }

        public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess,CancellationToken cancellationToken = default)
        {
            EnsureHistoryIsAppendOnly();
            return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }
    }
}


