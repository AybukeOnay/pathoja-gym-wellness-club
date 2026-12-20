using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.Exceptions
{
    public class LessonConflictException : Exception
    {
        public LessonConflictException() : base("Kayıt değişmiş. Sayfayı yenileyip tekrar kontrol ediniz.") { }
    }
}
