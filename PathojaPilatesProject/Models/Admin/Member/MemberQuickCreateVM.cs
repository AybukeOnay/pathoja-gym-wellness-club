using BusinessLayer.DTOs.Member.Admin;

namespace PathojaPilatesProject.Models.Admin.Member
{
    public class MemberQuickCreateVM
    {
        public MemberCreateDto Member { get; set; } = new();
        public bool ConfirmDifferentPerson { get; set; }
    }
}
