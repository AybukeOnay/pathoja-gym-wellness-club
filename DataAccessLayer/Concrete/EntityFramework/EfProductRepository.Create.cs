using EntityLayer.Concrete;
using Microsoft.EntityFrameworkCore;
namespace DataAccessLayer.Concrete.EntityFramework;
public partial class EfProductRepository
{
    public Task<bool> HasSalesAsync(int productId)=>_context.MemberPackageGroup.AnyAsync(s=>s.ProductId==productId);
    public async Task<bool> CreateProductForBranchAsync(Product product,int branchId){
        await using var tx=await _context.Database.BeginTransactionAsync();
        await _context.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM \"Branch\" WHERE \"Id\"={branchId} FOR SHARE");
        await _context.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM \"Category\" WHERE \"Id\"={product.CategoryId} FOR SHARE");
        var categories=await _context.Category.AsNoTracking().Select(c=>new{c.Id,c.ParentCategoryId,c.Active}).ToListAsync();
        var category=categories.FirstOrDefault(c=>c.Id==product.CategoryId);var seen=new HashSet<int>();
        while(category!=null){if(!category.Active || !seen.Add(category.Id))return false;if(category.ParentCategoryId==null)break;category=categories.FirstOrDefault(c=>c.Id==category.ParentCategoryId);if(category==null)return false;}
        if(category==null || categories.Any(c=>c.ParentCategoryId==product.CategoryId) || !await _context.CategoryBranch.AnyAsync(b=>b.CategoryId==product.CategoryId && b.BranchId==branchId && b.Active && b.Branch.Active))return false;
        _context.Product.Add(product);await _context.SaveChangesAsync();await tx.CommitAsync();return true;
    }
}
