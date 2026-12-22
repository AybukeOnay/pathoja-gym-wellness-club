using BusinessLayer.DTOs.MemberPackage.Admin;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.Abstract
{
    public interface IMemberPackageService
    {
        Task<MemberPackageSaleOptionsDto?> GetSaleOptionsAsync(int productId, int? branchId = null);
        Task<List<MemberPackageMemberOptionDto>> SearchMembersAsync(string term, int page);
        Task<List<MemberPackageMemberOptionDto>> GetSelectedMembersAsync(List<int> ids);
        Task<int> CreateSaleAsync(MemberPackageSaleCreateDto dto, int actorUserId);
        Task<List<DataAccessLayer.Models.MemberPackageVariantOption>> GetSaleVariantsAsync(int productId,int? memberId,int? branchId);
        Task<List<string>> GetSaleCategoriesAsync(int? productId,int? memberId,int? branchId);
        Task<MemberPackageSalesPageDto> GetSalesAsync(int? productId, int? memberId, int? groupId, int page, int? branchId = null, DataAccessLayer.Models.MemberPackageSalesFilter? filter = null);
    }
}
