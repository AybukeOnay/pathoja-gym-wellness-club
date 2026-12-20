using EntityLayer.Concrete;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
namespace EntityLayer.Rules;
public static class CategoryAdminState
{
    public static string Version(Category c) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new {
        c.Id,c.ParentCategoryId,c.Slug,c.Active,
        Languages=c.Category_L.OrderBy(l=>l.LanguageId).Select(l=>new{l.LanguageId,l.Name,l.Header,l.Description}),
        Branches=c.CategoryBranches.OrderBy(b=>b.Id).Select(b=>new{b.Id,b.BranchId,b.Active})
    }))));
}
