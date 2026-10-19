using BusinessLayer.Abstract;
using BusinessLayer.DTOs.ProductPrice.Admin;
using DataAccessLayer.Abstract;
using EntityLayer.Concrete;
using FluentValidation;
using FluentValidation.Results;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.Concrete
{
    public class ProductPriceManager : IProductPriceService
    {
        private readonly IProductPriceDal _productPriceDal;
        private readonly IBranchDal _branchDal;
        private readonly ICurrencyDal _currencyDal;
        private readonly ICampaignDal _campaignDal;
        private readonly IValidator<ProductPriceCreateDto> _createValidator;

        public ProductPriceManager(IProductPriceDal productPriceDal ,IBranchDal branchDal, ICurrencyDal currencyDal, ICampaignDal campaignDal, IValidator<ProductPriceCreateDto> createValidator)
        {
            _productPriceDal = productPriceDal;
            _branchDal = branchDal;
            _currencyDal = currencyDal;
            _campaignDal = campaignDal;
            _createValidator = createValidator;
        }

        public async Task CreatePriceAsync(ProductPriceCreateDto dto)
        {
            var validationResult = await _createValidator.ValidateAsync(dto);

            if (!validationResult.IsValid)
                throw new ValidationException(validationResult.Errors);

            var options = await GetCreateOptionsAsync(dto.ProductId);

            if (options == null || !options.CanDefinePrice)
            {
                throw PriceValidation(string.Empty, "Bu paket için yeni fiyat tanımlanamıyor.");
            }

            var errors = new List<ValidationFailure>();

            if (!options.Features.Any(item => item.Id == dto.ProductFeatureId))
            {
                errors.Add(new ValidationFailure(nameof(dto.ProductFeatureId), "Ders seçeneği bu pakete ait değil veya pasif."));
            }

            if (!options.Branches.Any(item => item.Id == dto.BranchId))
            {
                errors.Add(new ValidationFailure( nameof(dto.BranchId), "Şube bulunamadı veya pasif."));
            }

            if (!options.Currencies.Any(item => item.Id == dto.CurrencyId))
            {
                errors.Add(new ValidationFailure(nameof(dto.CurrencyId), "Para birimi bulunamadı veya pasif."));
            }

            if (errors.Count > 0)
                throw new ValidationException(errors);

            Campaign? campaign = null;
            var normalPrice = dto.Price!.Value;
            var netPrice = normalPrice;

            if (dto.CampaignId.HasValue)
            {
                campaign = await _campaignDal.GetByIdAsync(dto.CampaignId.Value);
                var now = DateTime.UtcNow;
                if (campaign == null ||
                    !campaign.Active ||
                    campaign.CampaignStartTime > now ||
                    (campaign.CampaignEndTime.HasValue &&
                     campaign.CampaignEndTime.Value <= now))
                {
                    throw PriceValidation(nameof(dto.CampaignId), "Kampanya bulunamadı, pasif veya geçerlilik süresi dışında.");
                }

                if (campaign.CurrencyId != dto.CurrencyId)
                {
                    throw PriceValidation(nameof(dto.CampaignId), "Kampanyanın para birimi seçilen para birimiyle aynı olmalıdır.");
                }

                netPrice = CalculateNetPrice(normalPrice, campaign);
            }

            var price = new ProductPrice
            {
                ProductId = dto.ProductId,
                ProductFeatureId = dto.ProductFeatureId,
                BranchId = dto.BranchId,
                CurrencyId = dto.CurrencyId,

                Price = normalPrice,
                NetPrice = netPrice,
                CampaignId = campaign?.Id,

                TeacherId = null,
                ProductOptionId = null
            };

            var result = await _productPriceDal.CreateNextPriceAsync(price, campaign);

            if (result == ProductPriceSaveResult.Saved)
                return;

            var message = result switch
            {
                ProductPriceSaveResult.InvalidSelection =>"Paket, ders seçeneği, şube veya para birimi artık uygun değil.",
                ProductPriceSaveResult.CampaignChanged =>"Kampanya bilgileri değişti veya süresi doldu. " + "Formu yeniden açıp kontrol ediniz.",
                ProductPriceSaveResult.UnmatchedLegacyPrice =>"Ders seçeneğiyle eşleştirilmemiş eski fiyat kaydı var. " + "Önce bu kayıt eşleştirilmelidir.",
                ProductPriceSaveResult.ConflictingPricePeriod =>"Bu tarife için çakışan veya ileri tarihli kampanyalı kayıt var.",
                ProductPriceSaveResult.UnchangedPrice =>"Aynı fiyat ve kampanya zaten tanımlı.",
                _ => "Fiyat kaydedilemedi."
            };

            throw PriceValidation(string.Empty, message);
        }

        public async Task<ProductPriceListPageDto?> GetAdminPriceListAsync(int productId, int page = 1)
        {
            var product =await _productPriceDal.GetProductForPriceListAsync(productId);
            if (product == null)
                return null;

            const int pageSize = 10;
            var result = await _productPriceDal.GetAdminPricesPageAsync(productId, page, pageSize);

            return new ProductPriceListPageDto
            {
                ProductId = product.Id,
                ProductName = product.Product_L.FirstOrDefault(item => item.Language?.Code == "TR") ?.Name ?? $"Paket #{product.Id}",
                CategoryName = product.Category.Category_L .FirstOrDefault(item => item.Language?.Code == "TR") ?.Name ?? $"Kategori #{product.CategoryId}",
                ProductActive = product.Active,
                //Ana kategori,pasif pakete ekletmemek için
                CanDefinePrice = product.Active && product.Category.Active && !product.Category.SubCategories.Any() && product.ProductFeatures.Any(feature => feature.Active),
                PageNumber = result.pageNumber,
                PageSize = pageSize,
                TotalCount = result.totalCount,

                Items = result.items.Select(price => new ProductPriceListDto
                {
                    Id = price.Id,
                    ProductFeatureId = price.ProductFeatureId,
                    TotalLessonCount = price.ProductFeature?.TotalLessonCount,
                    LessonDurationMinutes = price.ProductFeature?.ProductHours,
                    IsCancellable = price.ProductFeature?.IsCancellable,
                    BranchName = price.Branch.Name,
                    TeacherName = price.Teacher?.User == null ? null : $"{price.Teacher.User.Name} {price.Teacher.User.LastName}".Trim(),
                    CurrencyCode = price.Currency.Code,
                    CampaignName = price.Campaign?.Campaign_L.FirstOrDefault(item => item.Language?.Code == "TR") ?.Name,
                    Price = price.Price,
                    NetPrice = price.NetPrice,
                    StartDate = price.PackagePriceStartDate,
                    EndDate = price.PackagePriceEndDate,
                    Active = price.Active
                }).ToList()
            };
        }

        public async Task<ProductPriceCreateOptionsDto?> GetCreateOptionsAsync(int productId)
        {
            var product =await _productPriceDal.GetProductForPriceListAsync(productId);

            if (product == null)
                return null;

            var branches = await _branchDal.GetAllAsync();
            var currencies = await _currencyDal.GetAllAsync();
            var campaigns = await _campaignDal.GetAvailableForPriceAsync(DateTime.UtcNow);

            return new ProductPriceCreateOptionsDto
            {
                ProductName = product.Product_L.FirstOrDefault(item => item.Language?.Code == "TR") ?.Name ?? $"Paket #{product.Id}",
                CategoryName = product.Category.Category_L.FirstOrDefault(item => item.Language?.Code == "TR") ?.Name ?? $"Kategori #{product.CategoryId}",
                CanDefinePrice =product.Active && product.Category.Active && !product.Category.SubCategories.Any() && product.ProductFeatures.Any(feature => feature.Active),
                Features = product.ProductFeatures
                    .Where(feature => feature.Active)
                    .OrderBy(feature => feature.TotalLessonCount)
                    .ThenBy(feature => feature.ProductHours)
                    .ThenBy(feature => feature.Id)
                    .Select(feature => new ProductPriceOptionDto
                    {
                        Id = feature.Id,
                        Text =
                            $"{feature.TotalLessonCount?.ToString() ?? "—"} ders · " +
                            $"{feature.ProductHours?.ToString() ?? "—"} dk · " +
                            (feature.IsCancellable.HasValue
                                ? (feature.IsCancellable.Value
                                    ? "İptal hakkı var"
                                    : "İptal hakkı yok")
                                : "İptal hakkı belirtilmemiş")
                    })
                    .ToList(),

                Branches = branches
                    .Where(branch => branch.Active)
                    .OrderBy(branch => branch.Name)
                    .Select(branch => new ProductPriceOptionDto
                    {
                        Id = branch.Id,
                        Text = branch.Name
                    })
                    .ToList(),

                Currencies = currencies
                    .Where(currency => currency.Active)
                    .OrderBy(currency => currency.Code)
                    .Select(currency => new ProductPriceOptionDto
                    {
                        Id = currency.Id,
                        Text = currency.Code
                    })
                    .ToList(),

                Campaigns = campaigns
                    .Select(campaign => new ProductPriceCampaignOptionDto
                    {
                        Id = campaign.Id,
                        CurrencyId = campaign.CurrencyId,

                        Name = campaign.Campaign_L
                            .FirstOrDefault(item => item.Language?.Code == "TR")
                            ?.Name ?? $"Kampanya #{campaign.Id}",

                        DiscountPercentage = campaign.Discount,
                        DiscountAmount = campaign.Price
                    })
                    .ToList()
            };
        }

        private static decimal CalculateNetPrice(decimal normalPrice, Campaign campaign)
        {
            var hasPercentage = campaign.Discount.HasValue;
            var hasAmount = campaign.Price.HasValue;

            if (hasPercentage == hasAmount)
            {
                throw PriceValidation(nameof(ProductPriceCreateDto.CampaignId), "Kampanyada yalnızca yüzde indirim veya sabit tutar tanımlanmalıdır.");
            }

            decimal netPrice;

            if (hasPercentage)
            {
                var percentage = campaign.Discount!.Value;

                if (percentage <= 0 || percentage >= 100)
                {
                    throw PriceValidation( nameof(ProductPriceCreateDto.CampaignId), "Kampanya yüzdesi sıfırdan büyük, yüzden küçük olmalıdır.");
                }

                netPrice = normalPrice * (1 - percentage / 100m);
            }
            else
            {
                var discountAmount = campaign.Price!.Value;
                if (discountAmount <= 0 || discountAmount >= normalPrice)
                {
                    throw PriceValidation(nameof(ProductPriceCreateDto.CampaignId), "İndirim tutarı sıfırdan büyük ve normal fiyattan küçük olmalıdır.");
                }
                netPrice = normalPrice - discountAmount;
            }

            netPrice = decimal.Round(netPrice, 2, MidpointRounding.AwayFromZero);

            if (netPrice <= 0)
            {
                throw PriceValidation(nameof(ProductPriceCreateDto.CampaignId), "Kampanya sonrası satış fiyatı sıfırdan büyük olmalıdır.");
            }

            return netPrice;
        }

        private static ValidationException PriceValidation(string propertyName,string message)
        {
            return new ValidationException(new[]
            {new ValidationFailure(propertyName, message)});
        }
    }
}
