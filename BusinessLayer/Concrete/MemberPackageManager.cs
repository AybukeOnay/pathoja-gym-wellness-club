using BusinessLayer.Abstract;
using BusinessLayer.DTOs.MemberPackage.Admin;
using DataAccessLayer.Abstract;
using EntityLayer.Concrete;
using FluentValidation;
using FluentValidation.Results;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.Concrete
{
    public class MemberPackageManager : IMemberPackageService
    {
        private readonly IMemberPackageGroupDal _groupDal;
        private readonly IValidator<MemberPackageSaleCreateDto> _validator;

        public MemberPackageManager(IMemberPackageGroupDal groupDal, IValidator<MemberPackageSaleCreateDto> validator)
        {
            _groupDal = groupDal;
            _validator = validator;
        }

        public async Task<MemberPackageSaleOptionsDto?> GetSaleOptionsAsync(int productId, int? branchId = null)
        {
            var product = await _groupDal.GetProductForSaleAsync(productId);

            if (product == null)
                return null;

            var prices = await _groupDal.GetSalePricesAsync(productId);
            if (branchId.HasValue)
                prices = prices.Where(price => price.BranchId == branchId.Value).ToList();
            var culture = CultureInfo.GetCultureInfo("tr-TR");

            return new MemberPackageSaleOptionsDto
            {
                ProductId = productId,

                ProductName = product.Product_L.FirstOrDefault(item => item.Language?.Code == "TR") ?.Name ?? $"Paket #{productId}",
                Prices = prices.Select(price =>
                    new MemberPackagePriceOptionDto
                    {
                        Id = price.Id,
                        TotalLessonCount=price.ProductFeature!.TotalLessonCount??0, ParticipantCount = price.ProductFeature!.ParticipantCount,
                        FeatureRevision = price.ProductFeature.Revision,
                        NetPrice = price.NetPrice,
                        CurrencyCode = price.Currency.Code,
                        Text =
                            $"{price.Branch.Name} · " +
                            $"{price.ProductFeature.ParticipantCount} kişi · " +
                            $"{price.ProductFeature.TotalLessonCount} ders · " +
                            (price.ProductFeature.IsCancellable == true ? "İptalli · " : "İptalsiz · ") +
                            $"{price.NetPrice.ToString("N2", culture)} " +
                            $"{price.Currency.Code} / kişi"
                    }).ToList()
            };
        }

        public async Task<List<MemberPackageMemberOptionDto>> SearchMembersAsync(string term, int page)
        {
            return (await _groupDal.SearchMembersAsync(term, page)).Select(ToMemberOption).ToList();
        }

        public async Task<List<MemberPackageMemberOptionDto>> GetSelectedMembersAsync(List<int> ids)
        {
            return (await _groupDal.GetMembersByIdsAsync(ids)).Select(ToMemberOption).ToList();
        }

        private static MemberPackageMemberOptionDto ToMemberOption(Member member)
        {
            return new MemberPackageMemberOptionDto
            {
                Id = member.Id,
                Text = $"{member.Name} {member.LastName}" +
                       (!string.IsNullOrWhiteSpace(member.PhoneNumber) ? $" · {member.PhoneNumber}" :
                        !string.IsNullOrWhiteSpace(member.Mail) ? $" · {member.Mail}" : "") +
                       (member.Active ? "" : " (pasif)")
            };
        }

        public async Task<int> CreateSaleAsync(MemberPackageSaleCreateDto dto,int actorUserId)
        {
            var validation = await _validator.ValidateAsync(dto);
            if (!validation.IsValid)
                throw new ValidationException(validation.Errors);

            var draft = new MemberPackageGroup
            {
                RequestId = dto.RequestId,
                ProductId = dto.ProductId,
                ProductPriceId = dto.ProductPriceId,
                FeatureRevision = dto.FeatureRevision,
                CreatedByUserId = actorUserId,
                MemberPackages = dto.Members.Select(item =>
                    new MemberPackage
                    {
                        MemberId = item.MemberId,
                        SalePrice = item.SalePrice!.Value, SaleBaseAmount=item.SalePrice.Value,VatPercentage=item.VatPercentage??0m,GiftLessonCount=item.GiftLessonCount,
                        DiscountReason =string.IsNullOrWhiteSpace(item.DiscountReason) ? null : item.DiscountReason.Trim(),
                        StartDate = dto.StartDate,
                        EndDate = dto.EndDate
                    }).ToList()
            };

            var result = await _groupDal.CreateSaleAsync(draft);

            if (result.Result is MemberPackageSaleResult.Saved or MemberPackageSaleResult.AlreadySaved)
            {
                return result.GroupId;
            }

            var message = result.Result switch
            {
                MemberPackageSaleResult.InvalidUser =>"Yönetici işlem yetkiniz geçerli değil.",
                MemberPackageSaleResult.FeatureChanged =>"Paket seçeneği değişmiş. Güncel bilgileri kontrol ederek yeniden gönderiniz.",
                MemberPackageSaleResult.InvalidMembers =>"Seçilen üyelerden biri bulunamadı veya pasif.",
                MemberPackageSaleResult.MemberCountMismatch =>"En az bir üye seçiniz. Seçilen üye sayısı paketin kişi kapasitesini aşamaz ve aynı üye tekrar seçilemez.",
                MemberPackageSaleResult.InvalidAmount => "Satış tutarını, KDV oranını ve hediye ders sayısını kontrol ediniz. Tutar en fazla iki ondalıklı ve sistem sınırı içinde olmalıdır.",
                MemberPackageSaleResult.InvalidDates => "Paket başlangıç tarihini kontrol ediniz. Bitiş tarihi başlangıçtan önce olamaz.",
                MemberPackageSaleResult.DiscountReasonRequired =>"İndirim gerekçesi en fazla 500 karakter olabilir.",
                MemberPackageSaleResult.AmbiguousPrice => "Bu seçenek için çakışan güncel fiyatlar var. Önce fiyat tanımlarını düzeltiniz.",
                MemberPackageSaleResult.RequestConflict => "Bu formdan daha önce satış oluşturulmuş. Yeni satış için paneli yeniden açınız.",
                _ =>
                    "Paket, fiyat, şube veya kategori artık satışa uygun değil. Paneli yeniden açınız."
            };

            throw new ValidationException(new[]
            {
                new ValidationFailure(string.Empty, message)
            });
        }

        public Task<List<DataAccessLayer.Models.MemberPackageVariantOption>> GetSaleVariantsAsync(int productId,int? memberId,int? branchId)=>_groupDal.GetSaleVariantsAsync(productId,memberId,branchId);
        public Task<List<string>> GetSaleCategoriesAsync(int? productId,int? memberId,int? branchId)=>_groupDal.GetSaleCategoriesAsync(productId,memberId,branchId);
        public async Task<MemberPackageSalesPageDto> GetSalesAsync(int? productId, int? memberId, int? groupId, int page, int? branchId = null, DataAccessLayer.Models.MemberPackageSalesFilter? filter = null)
        {
            var result = await _groupDal.GetSalesAsync(productId, memberId, groupId, page, branchId,filter);

            return new MemberPackageSalesPageDto
            {
                PageNumber = result.PageNumber,Balances=result.Balances,
                TotalCount = result.TotalCount,
                Items = result.Items.Select(group =>
                    new MemberPackageSaleListDto
                    {
                        Id = group.Id,
                        ProductName = group.ProductName,
                        CategoryName = group.CategoryName,
                        BranchName = group.BranchName,
                        CurrencyCode = group.CurrencyCode,
                        SoldAt = group.SoldAt,
                        ParticipantCount = group.ParticipantCount,
                        TotalLessonCount = group.TotalLessonCount,
                        LessonDurationMinutes = group.LessonDurationMinutes,
                        IsCancellable = group.IsCancellable,
                        TotalSalePrice = group.TotalSalePrice,
                        CampaignName = group.CampaignNameAtSale ?? group.ProductPrice.Campaign?.Campaign_L.FirstOrDefault(x => x.Language.Code == "TR")?.Name,
                        
                        TeacherName = group.TeacherAssignments
                            .Where(item => item.Active)
                            .OrderByDescending(item => item.AssignedAt)
                            .Select(item => item.TeacherNameAtAssignment)
                            .FirstOrDefault(),

                        Members = group.MemberPackages
                            .OrderBy(item => item.MemberNameAtSale)
                            .Select(item => new MemberPackageSalePersonDto
                            {
                                MemberPackageId = item.Id, State=item.State,GiftLessonCount=item.GiftLessonCount,VatAmount=item.VatAmount,VatPercentage=item.VatPercentage,BaseSaleAmount=item.SaleBaseAmount??item.SalePrice,PersonalSurcharge=Math.Max(0m,(item.SaleBaseAmount??item.SalePrice)-group.ReferenceNetPricePerPerson),RemainingBalance=EntityLayer.Rules.MemberPackageLedger.Project(item,item.Movements.OrderByDescending(m=>m.Revision).FirstOrDefault()).RemainingAmount,
                                MemberId = item.MemberId,
                                Name = item.MemberNameAtSale,
                                OriginalPrice = group.ReferencePricePerPerson,
                                CampaignDiscount = Math.Max(0, group.ReferencePricePerPerson - group.ReferenceNetPricePerPerson),
                                PersonalDiscount = Math.Max(0, group.ReferenceNetPricePerPerson - (item.SaleBaseAmount??item.SalePrice)),
                                SalePrice = item.SalePrice,
                                DiscountReason = item.DiscountReason,
                                StartDate = item.StartDate,
                                EndDate = item.EndDate,
                                OriginalLessonCount = item.OriginalLessonCount,
                                UsedLessonCount = item.UsedLessonCount,
                                CurrentPrice = item.CurrentPrice,
                                TotalLessonCount = item.TotalLessonCount
                            })
                            .ToList()
                    })
                    .ToList()
            };
        }

    }
}
