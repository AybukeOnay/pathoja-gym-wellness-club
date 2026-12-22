using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.DTOs.Member.Admin
{
    public class MemberListPageDto
    {
        public DataAccessLayer.Models.MemberListFilter Filter {get;set;}=new();
        public List<DataAccessLayer.Models.MemberFilterOption> Categories {get;set;}=new();
        public List<DataAccessLayer.Models.MemberFilterOption> Branches {get;set;}=new();
        public List<MemberListDto> Items { get; set; } = new();
        public string? Search { get; set; }
        public bool? Active { get; set; }
        public int PageNumber { get; set; }
        public int PageSize { get; set; } = 10;
        public int TotalCount { get; set; }
        public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
        public int FirstItem => TotalCount == 0 ? 0 : (PageNumber - 1) * PageSize + 1;
        public int LastItem => TotalCount == 0 ? 0 : FirstItem + Items.Count - 1;
    }
}
