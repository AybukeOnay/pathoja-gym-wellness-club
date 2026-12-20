using AutoMapper;
using AutoMapper.Features;
using BusinessLayer.Abstract;
using BusinessLayer.DTOs.Product;
using BusinessLayer.DTOs.Product.Admin;
using DataAccessLayer.Abstract;
using EntityLayer.Concrete;
using FluentValidation;
using FluentValidation.Results;

namespace BusinessLayer.Concrete
{
    public class ProductManager : GenericManager<Product>, IProductService
    {
        private readonly IProductDal _productDal;
        private readonly IMapper _mapper;
        private readonly ICategoryDal _categoryDal;
        private readonly ILanguageDal _languageDal;
        private readonly IValidator<ProductCreateDto> _createValidator;
        private readonly IValidator<ProductUpdateDto> _updateValidator;

        public ProductManager(IProductDal productDal, IMapper mapper, ICategoryDal categoryDal, ILanguageDal languageDal, IValidator<ProductCreateDto>createValidator, IValidator<ProductUpdateDto> updateValidator): base(productDal)
        {
            _productDal = productDal;
            _mapper = mapper;
            _categoryDal = categoryDal;
            _languageDal = languageDal;
            _createValidator = createValidator;
            _updateValidator = updateValidator;
        }

        public async Task CreateProductAsync(ProductCreateDto dto)
        {
            var normalizedDto = new ProductCreateDto
            {
                BranchId = dto.BranchId,
                CategoryId = dto.CategoryId,
                Name = dto.Name?.Trim() ?? string.Empty,
                Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim(),
                Features = dto.Features ?? new List<ProductFeatureCreateDto>()
            };

            var validationResult = await _createValidator.ValidateAsync(normalizedDto);

            if (!validationResult.IsValid)
                throw new ValidationException(validationResult.Errors);

            var category =await _categoryDal.GetByIdAsync(normalizedDto.CategoryId);

            if (category == null || !category.Active)
            {
                throw new ValidationException(new[]
                {new ValidationFailure(nameof(ProductCreateDto.CategoryId),"Seçilen kategori bulunamadı veya pasif.")});
            }
            await EnsureProductCategoryIsLeafAsync(normalizedDto.CategoryId);

            var languages = await _languageDal.GetAllAsync();
            var language = languages.FirstOrDefault(l =>l.Active && l.Code == "TR");
            if (language == null)
            {
                throw new ValidationException(new[]
                {new ValidationFailure(string.Empty, "Aktif Türkçe dil tanımı bulunamadı.")});
            }

            var product = new Product
            {
                CategoryId = normalizedDto.CategoryId,
                ParentProductId = null,
                Active = true,
                Product_L = new List<Product_L>
            {
                new Product_L
                {
                    LanguageId = language.Id,
                    Name = normalizedDto.Name,
                    Description = normalizedDto.Description
                }
            },
                ProductFeatures = normalizedDto.Features
                    .Select(feature => new ProductFeature
                    {
                        TotalLessonCount = feature.TotalLessonCount,
                        ProductHours = feature.LessonDurationMinutes,
                        IsCancellable = feature.IsCancellable,
                        Active = true,
                        ParticipantCount = feature.ParticipantCount,
                    })
                    .ToList(),

                ProductPrices = new List<ProductPrice>()
            };

            if (!await _productDal.CreateProductForBranchAsync(product, normalizedDto.BranchId))
                throw new ValidationException(new[] { new ValidationFailure(nameof(ProductCreateDto.CategoryId), "Kategori seçilen şubede sunulmuyor, pasif veya alt kategori içeriyor. Şube ve kategoriyi yeniden seçiniz.") });
        }

        public async Task DeactivateProductAsync(int id)
        {
            var product = await _productDal.GetByIdAsync(id);
            
            if (product == null)
                throw new KeyNotFoundException("Paket bulunamadı.");

            if (!product.Active) return;
            product.Active = false;
            await _productDal.UpdateAsync(product);
        }

        public async Task<ProductListPageDto> GetAdminProductListAsync(int? categoryId, bool? active, int page = 1, int? branchId = null)
        {
            const int pageSize = 5;
            var result = await _productDal.GetAdminProductsPageAsync(categoryId, active ,page, pageSize, branchId);
            var items = result.items.Select(product => new ProductListDto
            {
                Id = product.Id,
                Name = product.Product_L.FirstOrDefault(l => l.Language?.Code == "TR")?.Name ?? $"Paket #{product.Id}",
                CategoryName = product.Category.Category_L .FirstOrDefault(l => l.Language?.Code == "TR")?.Name ?? $"Kategori #{product.CategoryId}",
                Active = product.Active,
                IsSubProduct = product.ParentProductId.HasValue,
                Features = product.ProductFeatures
                    .Where(f => f.Active)
                    .OrderBy(f => f.Id)
                    .Select(f => new ProductFeatureSummaryDto
                    {
                        TotalLessonCount = f.TotalLessonCount,
                        ProductHours = f.ProductHours,
                        IsCancellable = f.IsCancellable,
                        ParticipantCount = f.ParticipantCount
                    })
                    .ToList()
            }).ToList();

            return new ProductListPageDto
            {
                Items = items,
                PageNumber = result.pageNumber,
                PageSize = pageSize,
                TotalCount = result.totalCount
            };
        }

        public async Task<ProductUpdateDto?> GetProductForUpdateAsync(int id)
        {
            var product = await _productDal.GetProductForUpdateAsync(id);

            if (product == null)
                return null;

            var languageId = await GetTurkishLanguageIdForProductAsync();

            var translation = product.Product_L
                .FirstOrDefault(l => l.LanguageId == languageId);

            return new ProductUpdateDto
            {
                Id = product.Id,
                CategoryId = product.CategoryId,
                Name = translation?.Name ?? string.Empty,
                Description = translation?.Description,
                Active = product.Active,

                Features = product.ProductFeatures
                    .Where(f => f.Active)
                    .OrderBy(f => f.Id)
                    .Select(f => new ProductFeatureUpdateDto
                    {
                        Id = f.Id,
                        TotalLessonCount = f.TotalLessonCount,
                        LessonDurationMinutes = f.ProductHours,
                        IsCancellable = f.IsCancellable,
                        ParticipantCount = f.ParticipantCount
                    })
                    .ToList()
            };
        }

        public async Task<List<ProductInfoDto>> GetProductsForCategoryAsync(int categoryId, int languageId)
        {
            var products = await _productDal.GetProductsForCategoryWithLangAsync(categoryId, languageId); 
            var dtos = _mapper.Map<List<ProductInfoDto>>(products);
            return dtos;
        }

        public async Task UpdateProductAsync(ProductUpdateDto dto)
        {
            var normalizedDto = new ProductUpdateDto
            {
                Id = dto.Id,
                CategoryId = dto.CategoryId,
                Name = dto.Name?.Trim() ?? string.Empty,
                Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim(),
                Active = dto.Active,
                Features = dto.Features ?? new List<ProductFeatureUpdateDto>()
            };

            var validationResult =await _updateValidator.ValidateAsync(normalizedDto);

            if (!validationResult.IsValid)
                throw new ValidationException(validationResult.Errors);

            var product = await _productDal.GetProductForUpdateAsync(normalizedDto.Id);

            if (product == null)
                throw new KeyNotFoundException("Paket bulunamadı.");
            if(product.CategoryId!=normalizedDto.CategoryId && await _productDal.HasSalesAsync(product.Id))
                throw new ValidationException(new[]{new ValidationFailure(nameof(ProductUpdateDto.CategoryId),"Satışı yapılmış paketin kategorisi değiştirilemez. İsim değişikliği yapabilirsiniz.")});
            await EnsureProductCategoryIsLeafAsync(normalizedDto.CategoryId);

            var category = await _categoryDal.GetByIdAsync(normalizedDto.CategoryId);

            if (category == null || (!category.Active && category.Id != product.CategoryId))
            {
                throw new ValidationException(new[]
                {
                    new ValidationFailure(nameof(ProductUpdateDto.CategoryId),"Seçilen kategori bulunamadı veya pasif.")
                });
            }

            if (product.ParentProductId.HasValue)
            {
                var parent = await _productDal.GetByIdAsync(product.ParentProductId.Value);

                if (parent == null || parent.CategoryId != normalizedDto.CategoryId)
                {
                    throw new ValidationException(new[]
                    {
                        new ValidationFailure(nameof(ProductUpdateDto.CategoryId),"Alt paket, üst paketiyle aynı kategoride olmalıdır.")
                    });
                    }
                }

            if (product.SubProducts.Any(p =>p.CategoryId != normalizedDto.CategoryId))
            {
                throw new ValidationException(new[]
                {
                 new ValidationFailure(nameof(ProductUpdateDto.CategoryId),"Alt paketleri farklı kategoride bırakacak değişiklik yapılamaz.")
                });
            }

            if (normalizedDto.Features.Count == 0 && !product.SubProducts.Any())
            {
                throw new ValidationException(new[]
                {
                    new ValidationFailure(nameof(ProductUpdateDto.Features),"En az bir ders seçeneği ekleyiniz.")
                });
            }

            var existingFeatures = product.ProductFeatures.Where(f => f.Active).ToDictionary(f => f.Id);

            if (normalizedDto.Features.Any(f =>f.Id > 0 && !existingFeatures.ContainsKey(f.Id)))
            {
                throw new ValidationException(new[]
                {
                    new ValidationFailure(nameof(ProductUpdateDto.Features),"Seçenek bilgileri değişmiş olabilir. Paneli yeniden açınız.")
                });
            }

            var languageId = await GetTurkishLanguageIdForProductAsync();
            var translation = product.Product_L.FirstOrDefault(l => l.LanguageId == languageId);

            if (translation == null)
            {
                translation = new Product_L
                {
                    LanguageId = languageId
                };

                product.Product_L.Add(translation);
            }

            translation.Name = normalizedDto.Name;
            translation.Description = normalizedDto.Description;
            product.CategoryId = normalizedDto.CategoryId;
            product.Active = normalizedDto.Active;
            var submittedIds = normalizedDto.Features.Where(f => f.Id > 0).Select(f => f.Id).ToHashSet();

            foreach (var feature in existingFeatures.Values)
            {
                if (!submittedIds.Contains(feature.Id))
                    feature.Active = false;
            }

            foreach (var dtoFeature in normalizedDto.Features)
            {
                ProductFeature feature;

                if (dtoFeature.Id == 0)
                {
                    feature = new ProductFeature { Active = true };
                    product.ProductFeatures.Add(feature);
                }
                else
                {
                    feature = existingFeatures[dtoFeature.Id];
                }

                feature.TotalLessonCount = dtoFeature.TotalLessonCount;
                feature.ProductHours = dtoFeature.LessonDurationMinutes;
                feature.IsCancellable = dtoFeature.IsCancellable;
                feature.ParticipantCount = dtoFeature.ParticipantCount;
                feature.Revision++;
            }

            await _productDal.SaveChangesAsync();
        }

        private async Task<int> GetTurkishLanguageIdForProductAsync()
        {
            var languages = await _languageDal.GetAllAsync();
            var language = languages.FirstOrDefault(l =>l.Active && l.Code == "TR");

            if (language == null)
            {
                throw new ValidationException(new[]
                { new ValidationFailure(string.Empty,"Aktif Türkçe dil tanımı bulunamadı.")});
            }

            return language.Id;
        }

        private async Task EnsureProductCategoryIsLeafAsync(int categoryId)
        {
            var hasSubCategories =await _categoryDal.HasSubCategoriesAsync(categoryId);

            if (hasSubCategories)
            {
                throw new ValidationException(new[]
                {
                    new ValidationFailure("CategoryId","Bu kategori alt kategoriler içeriyor. Paket için ilgili alt kategoriyi seçiniz.")});
                }
            }
        }
}
