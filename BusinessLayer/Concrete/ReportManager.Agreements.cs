using BusinessLayer.DTOs.Reports;
using EntityLayer.Concrete;
using FluentValidation;
using FluentValidation.Results;
namespace BusinessLayer.Concrete;
public partial class ReportManager
{
    public async Task AddTeacherAgreementAsync(TeacherAgreementEditDto dto,int actor)
    {
        if(!dto.UseFixedRate && !dto.HasReferralPercentage)throw new ValidationException(new[]{new ValidationFailure("Agreement.UseFixedRate","Sabit ücret veya yüzdelik kazanç seçeneklerinden en az birini seçiniz.")});
        if(dto.TeacherId<=0 || dto.RequestId==Guid.Empty || !dto.StartDate.HasValue || dto.StartDate.Value.Year<2000 || dto.StartDate.Value.Year>2100 || dto.HasReferralPercentage && (!dto.ReferralPercentage.HasValue || dto.ReferralPercentage<0 || dto.ReferralPercentage>100 || decimal.Round(dto.ReferralPercentage.Value,2)!=dto.ReferralPercentage))
            throw new ValidationException(new[]{new ValidationFailure("","Başlangıç tarihini ve yüzde seçiliyse 0–100 arasındaki oranı kontrol ediniz.")});
        var error=await _dal.AddTeacherAgreementAsync(new(){TeacherId=dto.TeacherId,RequestId=dto.RequestId,UseFixedRate=dto.UseFixedRate,ReferralPercentage=dto.HasReferralPercentage?dto.ReferralPercentage:null,StartDate=dto.StartDate.Value,CreatedByUserId=actor,CreatedAt=DateTime.UtcNow});
        if(error!=null)throw new ValidationException(new[]{new ValidationFailure("",error)});
    }
}
