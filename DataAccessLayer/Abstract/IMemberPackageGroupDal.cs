using EntityLayer.Concrete;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DataAccessLayer.Abstract
{
    public enum MemberPackageSaleResult
    {
        Saved,
        AlreadySaved,
        InvalidUser,
        PriceUnavailable,
        FeatureChanged,
        InvalidMembers,
        MemberCountMismatch,
        InvalidAmount,
        DiscountReasonRequired,
        RequestConflict,
        AmbiguousPrice,
        InvalidDates,
        InvalidTeacher
    }

    public interface IMemberPackageGroupDal : IGenericDal<MemberPackageGroup>
    {
        Task<Product?> GetProductForSaleAsync(int productId);
        Task<List<ProductPrice>> GetSalePricesAsync(int productId);
        Task<List<Member>> SearchMembersAsync(string term, int page);
        Task<List<Member>> GetMembersByIdsAsync(List<int> ids);
        Task<(MemberPackageSaleResult Result, int GroupId)> CreateSaleAsync(MemberPackageGroup draft);
        Task<List<DataAccessLayer.Models.MemberPackageVariantOption>> GetSaleVariantsAsync(int productId,int? memberId,int? branchId);
        Task<List<string>> GetSaleCategoriesAsync(int? productId,int? memberId,int? branchId);
        Task<(List<MemberPackageGroup> Items,int TotalCount,int PageNumber,Dictionary<string,decimal> Balances)> GetSalesAsync(int? productId, int? memberId, int? groupId, int page, int? branchId = null, DataAccessLayer.Models.MemberPackageSalesFilter? filter = null);
    }
}

