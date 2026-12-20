using DataAccessLayer.Abstract;
using DataAccessLayer.Concrete.Context;
using DataAccessLayer.Repositories;
using EntityLayer.Concrete;
using Microsoft.EntityFrameworkCore;

namespace DataAccessLayer.Concrete.EntityFramework
{
    // DEĞİŞEN
    public class EfCategoryBranchRepository : GenericRepository<CategoryBranch>, ICategoryBranchDal
    {
        public EfCategoryBranchRepository(AppDbContext context): base(context){}

        public async Task<List<Branch>> GetActiveBranchesForAdminAsync()
        {
            return await _context.Branch
                .AsNoTracking()
                .Where(branch => branch.Active)
                .OrderBy(branch => branch.Name)
                .ThenBy(branch => branch.Id)
                .ToListAsync();
        }

        public async Task<List<Category>> GetCategoriesForBranchAsync(int branchId)
        {
            return await _context.Category
                .AsNoTracking()
                .Where(category =>
                    category.Active ||
                    _context.CategoryBranch.Any(relation =>
                        relation.BranchId == branchId &&
                        relation.CategoryId == category.Id &&
                        relation.Active))
                .Include(category => category.Category_L)
                    .ThenInclude(localized => localized.Language)
                .Include(category => category.ParentCategory)
                    .ThenInclude(parent => parent!.Category_L)
                        .ThenInclude(localized => localized.Language)
                .AsSplitQuery()
                .ToListAsync();
        }

        public async Task<List<int>> GetActiveCategoryIdsAsync(int branchId)
        {
            return await _context.CategoryBranch
                .AsNoTracking()
                .Where(relation =>
                    relation.BranchId == branchId &&
                    relation.Active)
                .Select(relation => relation.CategoryId)
                .Distinct()
                .ToListAsync();
        }

        public async Task<CategoryBranchSaveResult> SaveBranchCategoriesAsync(int branchId, List<int> categoryIds)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();
            await _context.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM \"Branch\" WHERE \"Id\" = {branchId} FOR UPDATE");
            var validBranch = await _context.Branch.AnyAsync(branch => branch.Id == branchId && branch.Active);

            if (!validBranch)
                return CategoryBranchSaveResult.InvalidBranch;

            var relations = await _context.CategoryBranch.Where(relation => relation.BranchId == branchId).ToListAsync();
            var previouslyAssignedIds = relations.Where(relation => relation.Active).Select(relation => relation.CategoryId).Distinct().ToArray();
            var selectedIds = categoryIds.Distinct().OrderBy(id => id).ToArray();

            if (selectedIds.Length > 0)
            {
                await _context.Database.ExecuteSqlInterpolatedAsync(
                    $"SELECT 1 FROM \"Category\" WHERE \"Id\" = ANY({selectedIds}) ORDER BY \"Id\" FOR UPDATE");
            }

            var validCategoryCount = await _context.Category.CountAsync(category => selectedIds.Contains(category.Id) && (category.Active || previouslyAssignedIds.Contains(category.Id)));

            if (validCategoryCount != selectedIds.Length)
                return CategoryBranchSaveResult.InvalidCategory;

            foreach (var relation in relations)
            {
                relation.Active =selectedIds.Contains(relation.CategoryId);
            }

            var existingCategoryIds = relations.Select(relation => relation.CategoryId).ToHashSet();

            foreach (var categoryId in selectedIds)
            {
                if (!existingCategoryIds.Contains(categoryId))
                {
                    _context.CategoryBranch.Add(new CategoryBranch
                    {
                        BranchId = branchId,
                        CategoryId = categoryId,
                        Active = true
                    });
                }
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            return CategoryBranchSaveResult.Saved;
        }
    }
}