using BusinessLayer.Abstract;
using BusinessLayer.DTOs.CategoryBranch.Admin;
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
    public class CategoryBranchManager : GenericManager<CategoryBranch>, ICategoryBranchService
    {
        private readonly ICategoryBranchDal _categoryBranchDal;
        private readonly IValidator<CategoryBranchUpdateDto> _validator;

        public CategoryBranchManager(ICategoryBranchDal categoryBranchDal,IValidator<CategoryBranchUpdateDto> validator): base(categoryBranchDal)
        {
            _categoryBranchDal = categoryBranchDal;
            _validator = validator;
        }

        public async Task<CategoryBranchAssignmentDto?> GetAssignmentAsync(int? branchId)
        {
            var branches =await _categoryBranchDal.GetActiveBranchesForAdminAsync();

            var result = new CategoryBranchAssignmentDto
            {
                BranchId = branchId,
                Branches = branches.Select(branch =>
                    new CategoryBranchItemDto
                    {
                        Id = branch.Id,
                        Name = branch.Name
                    }).ToList()
            };

            if (!branchId.HasValue)
                return result;

            if (!branches.Any(branch => branch.Id == branchId.Value))
                return null;

            var categories = await _categoryBranchDal.GetCategoriesForBranchAsync(branchId.Value);
            var selectedIds =await _categoryBranchDal.GetActiveCategoryIdsAsync(branchId.Value);

            result.Categories = categories
                .Select(category =>
                {
                    var name = GetCategoryName(category);
                    if (category.ParentCategory != null)
                    {
                        name =$"{GetCategoryName(category.ParentCategory)} / {name}";
                    }

                    return new CategoryBranchItemDto
                    {
                        Id = category.Id,
                        Name = name,
                        Active = category.Active,
                        Selected = selectedIds.Contains(category.Id)
                    };
                })
                .OrderBy(category => category.Name)
                .ThenBy(category => category.Id)
                .ToList();

            return result;
        }

        public async Task UpdateAssignmentAsync(CategoryBranchUpdateDto dto)
        {
            var normalized = new CategoryBranchUpdateDto
            {
                BranchId = dto.BranchId,
                CategoryIds = dto.CategoryIds?.Distinct().ToList() ?? new()
            };

            var validation =await _validator.ValidateAsync(normalized);

            if (!validation.IsValid)
                throw new ValidationException(validation.Errors);

            var result = await _categoryBranchDal.SaveBranchCategoriesAsync(normalized.BranchId,normalized.CategoryIds);

            if (result == CategoryBranchSaveResult.Saved)
                return;

            var error = result switch
            {
                CategoryBranchSaveResult.InvalidBranch => new ValidationFailure( nameof(dto.BranchId), "Seçilen şube bulunamadı veya pasif."),
                _ => new ValidationFailure(nameof(dto.CategoryIds),"Seçilen kategorilerden biri bulunamadı veya artık kullanılamıyor. Sayfayı yenileyiniz.")
            };

            throw new ValidationException(new[] { error });
        }

        private static string GetCategoryName(Category category)
        {
            return category.Category_L.FirstOrDefault(item => item.Language?.Code == "TR") ?.Name ?? category.Slug;
        }
    }
}

