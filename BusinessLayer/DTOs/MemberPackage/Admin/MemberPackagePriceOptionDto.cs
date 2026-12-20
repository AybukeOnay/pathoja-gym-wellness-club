using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.DTOs.MemberPackage.Admin
{
    public class MemberPackagePriceOptionDto
    {
        public int Id { get; set; }
        public int FeatureRevision { get; set; }
        public int TotalLessonCount {get;set;}
        public int ParticipantCount { get; set; }
        public decimal NetPrice { get; set; }
        public string CurrencyCode { get; set; } = string.Empty;
        public string Text { get; set; } = string.Empty;
    }
}
