using BusinessLayer.DTOs.Lesson.Teacher;
using FluentValidation;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.ValidationRules.Lesson
{
    public class TeacherLessonCreateDtoValidator : AbstractValidator<TeacherLessonCreateDto>
    {
        public TeacherLessonCreateDtoValidator()
        {
            RuleFor(x => x.LessonGroupId).GreaterThan(0).When(x => x.LessonGroupId.HasValue).WithMessage("Geçerli bir ders grubu seçiniz.");
            RuleFor(x => x.CategoryBranchId).GreaterThan(0).WithMessage("Şube ve branş seçiniz.");
            RuleFor(x => x.StartTime).NotNull().WithMessage("Ders başlangıcını giriniz.");


            RuleFor(x => x.PackageSnapshotId).NotNull().GreaterThan(0).WithMessage("Branşa ait paketi seçiniz.");
            RuleFor(x => x.AttendedPackageIds).NotNull();
            RuleForEach(x => x.AttendedPackageIds).GreaterThan(0);
            RuleFor(x=>x.AbsentPackageIds).NotNull().Must(ids=>ids!=null && ids.Count<=100).WithMessage("En fazla 100 katılmayan üye seçilebilir.");
            RuleForEach(x=>x.AbsentPackageIds).GreaterThan(0);
            RuleFor(x => x.ExceptionReason).MaximumLength(500);
            RuleForEach(x => x.MemberIds).GreaterThan(0).WithMessage("Geçersiz üye seçimi.");
            RuleFor(x => x.Notes).MaximumLength(1000).WithMessage("Not en fazla 1000 karakter olabilir.");
        }
    }
}
