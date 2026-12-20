using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.DTOs.Product.Admin
{
    public class ProductFeatureUpdateDto
    {
        public int Id { get; set; }
        public int? TotalLessonCount { get; set; }
        public int? LessonDurationMinutes { get; set; }
        public bool? IsCancellable { get; set; }
        public int ParticipantCount { get; set; } = 1;
    }
}
