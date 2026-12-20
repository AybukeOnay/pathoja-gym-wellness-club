using DataAccessLayer.Abstract;
using DataAccessLayer.Concrete.Context;
using DataAccessLayer.Repositories;
using EntityLayer.Concrete;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DataAccessLayer.Concrete.EntityFramework
{
    public partial class EfProductRepository : GenericRepository<Product>, IProductDal
    {
        public EfProductRepository(AppDbContext context) : base(context){}

        public async Task<(List<Product> items, int totalCount, int pageNumber)> GetAdminProductsPageAsync(int? categoryId, bool? active, int pageNumber, int pageSize, int? branchId = null)
        {
            pageSize = Math.Clamp(pageSize, 1, 100);
            var query = _context.Product.AsNoTracking().Where(product => !product.Category.SubCategories.Any());

            if (categoryId.HasValue)
                query = query.Where(p => p.CategoryId == categoryId.Value);
            
            if (active.HasValue)
            {
                query = query.Where(p => p.Active == active.Value);
            }
            if (branchId.HasValue)
            {
                query = query.Where(product =>
                    product.Category.CategoryBranches.Any(connection =>
                        connection.BranchId == branchId.Value &&
                        connection.Active &&
                        connection.Branch.Active));
            }
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            pageNumber = Math.Clamp(pageNumber, 1, totalPages);

            var items = await query
                .OrderBy(p => p.Category.Category_L.Where(l => l.Language.Code == "TR").Select(l => l.Name).FirstOrDefault())
                    .ThenBy(p => p.Product_L.Where(l => l.Language.Code == "TR").Select(l => l.Name).FirstOrDefault())
                        .ThenBy(p => p.Id).Skip((pageNumber - 1) * pageSize).Take(pageSize)
                            .Include(p => p.Product_L)
                                .ThenInclude(l => l.Language)
                            .Include(p => p.Category)
                                .ThenInclude(c => c.Category_L)
                                    .ThenInclude(l => l.Language)
                            .Include(p => p.ProductFeatures.Where(f => f.Active))
                            .AsSplitQuery()
                            .ToListAsync();

            return (items, totalCount, pageNumber);
        }

        public async Task<Product?> GetProductForUpdateAsync(int id)
        {
            return await _context.Product.Include(p => p.Product_L).Include(p => p.ProductFeatures).Include(p => p.SubProducts)
                                                                                                   .AsSplitQuery()
                                                                                                   .FirstOrDefaultAsync(p => p.Id == id);
        }

        public async Task<List<Product>> GetProductsForCategoryWithLangAsync(int categoryId, int languageId)
        {
            return await _context.Product
                .Where(p => p.CategoryId == categoryId
                         && p.Active
                         && p.ParentProductId == null)   // sadece parent ürünler
                .Include(p => p.Product_L.Where(l => l.LanguageId == languageId))
                .Include(p => p.ProductFeatures.Where(f => f.Active))
                .Include(p => p.SubProducts.Where(sp => sp.Active))
                    .ThenInclude(sp => sp.Product_L.Where(l => l.LanguageId == languageId))
                .Include(p => p.SubProducts.Where(sp => sp.Active))
                    .ThenInclude(sp => sp.ProductFeatures.Where(f => f.Active))
                .OrderBy(p => p.Id)
                .ToListAsync();
        }

    }
}
