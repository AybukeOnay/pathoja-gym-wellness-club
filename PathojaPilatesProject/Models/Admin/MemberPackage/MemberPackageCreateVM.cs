using BusinessLayer.DTOs.MemberPackage.Admin;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.Text.Json.Serialization;

namespace PathojaPilatesProject.Models.Admin.MemberPackage
{
    public class MemberQuickCreateVM
    {
        public MemberPackageSaleCreateDto Sale { get; set; } = new();
        
        [JsonIgnore, ValidateNever]
        public MemberPackageSaleOptionsDto Options { get; set; } = new();

        [JsonIgnore, ValidateNever]
        public List<MemberPackageMemberOptionDto> SelectedMembers { get; set; } = new();
    }
}
