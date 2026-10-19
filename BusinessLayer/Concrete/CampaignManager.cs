using BusinessLayer.Abstract;
using BusinessLayer.DTOs.Campaign.Admin;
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
    public class CampaignManager : ICampaignService
    {
        private static readonly TimeZoneInfo TurkeyTimeZone =TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");
        private readonly ICampaignDal _campaignDal;
        private readonly ICurrencyDal _currencyDal;
        private readonly ILanguageDal _languageDal;
        private readonly IValidator<CampaignCreateDto> _createValidator;

        public CampaignManager(ICampaignDal campaignDal, ICurrencyDal currencyDal, ILanguageDal languageDal, IValidator<CampaignCreateDto> createValidator)
        {
            _campaignDal = campaignDal;
            _currencyDal = currencyDal;
            _languageDal = languageDal;
            _createValidator = createValidator;
        }

        public async Task CreateCampaignAsync(CampaignCreateDto dto)
        {
            var normalized = new CampaignCreateDto
            {
                Name = dto.Name?.Trim() ?? string.Empty,
                Details = string.IsNullOrWhiteSpace(dto.Details) ? null : dto.Details.Trim(),
                CurrencyId = dto.CurrencyId,
                DiscountType = dto.DiscountType,
                DiscountValue = dto.DiscountValue,
                StartTime = dto.StartTime,
                EndTime = dto.EndTime,
                Active = dto.Active
            };

            var validationResult =await _createValidator.ValidateAsync(normalized);

            if (!validationResult.IsValid)
                throw new ValidationException(validationResult.Errors);

            var currency =await _currencyDal.GetByIdAsync(normalized.CurrencyId);

            if (currency == null || !currency.Active)
            {
                throw Validation(nameof(normalized.CurrencyId), "Para birimi bulunamadı veya pasif.");
            }

            var languages = await _languageDal.GetAllAsync();
            var language = languages.FirstOrDefault(item => item.Active && item.Code == "TR");

            if (language == null)
            {
                throw Validation(string.Empty, "Aktif Türkçe dil tanımı bulunamadı.");
            }

            var startUtc = ConvertToUtc(normalized.StartTime!.Value, nameof(normalized.StartTime));
            DateTime? endUtc = normalized.EndTime.HasValue ? ConvertToUtc(normalized.EndTime.Value, nameof(normalized.EndTime)) : null;

            if (endUtc.HasValue && endUtc.Value <= startUtc)
            {
                throw Validation(nameof(normalized.EndTime), "Bitiş tarihi başlangıçtan sonra olmalıdır.");
            }

            var campaign = new Campaign
            {
                CurrencyId = normalized.CurrencyId,
                Discount = normalized.DiscountType == "percentage" ? normalized.DiscountValue : null,
                Price = normalized.DiscountType == "amount" ? normalized.DiscountValue : null,
                CampaignStartTime = startUtc,
                CampaignEndTime = endUtc,
                Active = normalized.Active,
                Campaign_L = new List<Campaign_L>
                {
                    new Campaign_L
                    {
                        LanguageId = language.Id,
                        Name = normalized.Name,
                        Details = normalized.Details
                    }
                },

                ProductPrices = new List<ProductPrice>()
            };

            await _campaignDal.InsertAsync(campaign);
        }

        public async Task DeactivateCampaignAsync(int id)
        {
            if (id <= 0 || !await _campaignDal.DeactivateCampaignAsync(id))
            {
                throw new KeyNotFoundException("Kampanya bulunamadı.");
            }
        }

        public async Task<CampaignListPageDto> GetAdminCampaignListAsync(string? search, string status, int page = 1)
        {
            const int pageSize = 10;
            var now = DateTime.UtcNow;
            var result = await _campaignDal.GetAdminCampaignsPageAsync(search, status, now, page, pageSize);

            return new CampaignListPageDto
            {
                PageNumber = result.pageNumber,
                PageSize = pageSize,
                TotalCount = result.totalCount,
                Items = result.items.Select(campaign =>
                {
                    var localized = campaign.Campaign_L.FirstOrDefault(item => item.Language?.Code == "TR");
                    var hasPercentage = campaign.Discount.HasValue;
                    var hasAmount = campaign.Price.HasValue;
                    var discountType = hasPercentage == hasAmount ? "invalid" : hasPercentage ? "percentage" : "amount";
                    var statusText = !campaign.Active ? "Pasif" : campaign.CampaignEndTime.HasValue && campaign.CampaignEndTime.Value <= now ? "Süresi doldu"
                            : campaign.CampaignStartTime > now
                                ? "Planlandı"
                                : "Devam ediyor";

                    return new CampaignListDto
                    {
                        Id = campaign.Id,
                        Name = string.IsNullOrWhiteSpace(localized?.Name) ? "Adı tanımlanmamış" : localized.Name,
                        Details = localized?.Details,
                        CurrencyCode = campaign.Currency.Code,
                        CurrencyActive = campaign.Currency.Active,
                        DiscountType = discountType,
                        DiscountValue = discountType switch
                        {
                            "percentage" => campaign.Discount,
                            "amount" => campaign.Price,
                            _ => null
                        },

                        StartTime = campaign.CampaignStartTime,
                        EndTime = campaign.CampaignEndTime,
                        Active = campaign.Active,
                        Status = statusText
                    };
                }).ToList()
            };
        }

        public async Task<List<CampaignCurrencyDto>> GetCurrenciesAsync()
        {
            var currencies = await _currencyDal.GetAllAsync();

            return currencies.Where(currency => currency.Active).OrderBy(currency => currency.Code)
                .Select(currency => new CampaignCurrencyDto
                {
                    Id = currency.Id,
                    Code = currency.Code
                })
                .ToList();
        }

        private static DateTime ConvertToUtc(DateTime localTime, string propertyName)
        {
            if (localTime.Kind != DateTimeKind.Unspecified || TurkeyTimeZone.IsInvalidTime(localTime) || TurkeyTimeZone.IsAmbiguousTime(localTime))
            {
                throw Validation(propertyName, "Geçerli bir Türkiye tarihi ve saati giriniz.");
            }

            return TimeZoneInfo.ConvertTimeToUtc(localTime, TurkeyTimeZone);
        }

        private static ValidationException Validation(string propertyName, string message)
        {
            return new ValidationException(new[]
            {
                new ValidationFailure(propertyName, message)
            });
        }
    }
}
