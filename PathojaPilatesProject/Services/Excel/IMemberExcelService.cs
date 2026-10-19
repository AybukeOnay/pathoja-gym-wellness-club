using BusinessLayer.DTOs.Member.Admin;

namespace PathojaPilatesProject.Services.Excel
{
    public interface IMemberExcelService
    {
        byte[] CreateMemberList(IReadOnlyList<MemberExportDto> members);
    }
}
