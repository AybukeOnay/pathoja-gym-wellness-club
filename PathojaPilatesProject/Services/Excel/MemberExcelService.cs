using BusinessLayer.DTOs.Member.Admin;
using ClosedXML.Excel;

namespace PathojaPilatesProject.Services.Excel
{
    public class MemberExcelService : IMemberExcelService
    {
        public byte[] CreateMemberList(IReadOnlyList<MemberExportDto> members)
        {
            using var workbook = new XLWorkbook();
            var sheet = workbook.Worksheets.Add("Üyeler");

            string[] headers =
            {
                "Üye No",
                "Ad",
                "Soyad",
                "Telefon",
                "E-posta",
                "Kayıt Durumu",
                "Kayıt Tarihi"
            };

            for (var column = 0; column < headers.Length; column++)
            {
                sheet.Cell(1, column + 1).Value = headers[column];
            }

            sheet.Column(4).Style.NumberFormat.Format = "@";

            var row = 2;

            foreach (var member in members)
            {
                sheet.Cell(row, 1).Value = member.Id;
                sheet.Cell(row, 2).Value = member.Name;
                sheet.Cell(row, 3).Value = member.LastName;
                sheet.Cell(row, 4).Value = member.PhoneNumber ?? "";
                sheet.Cell(row, 5).Value = member.Mail ?? "";
                sheet.Cell(row, 6).Value =
                    member.Active ? "Aktif" : "Pasif";

                if (member.CreateDate.HasValue)
                {
                    sheet.Cell(row, 7).Value = member.CreateDate.Value;
                    sheet.Cell(row, 7).Style.DateFormat.Format =
                        "dd.MM.yyyy HH:mm";
                }

                row++;
            }

            var header = sheet.Range(1, 1, 1, headers.Length);

            header.Style.Font.Bold = true;
            header.Style.Font.FontColor = XLColor.White;
            header.Style.Fill.BackgroundColor =
                XLColor.FromHtml("#B84C2C");

            sheet.Row(1).Height = 26;
            sheet.SheetView.FreezeRows(1);

            if (members.Count > 0)
            {
                sheet.Range(1, 1, row - 1, headers.Length)
                    .SetAutoFilter();
            }

            sheet.Column(1).Hide();
            sheet.Column(2).Width = 24;
            sheet.Column(3).Width = 24;
            sheet.Column(4).Width = 24;
            sheet.Column(5).Width = 36;
            sheet.Column(6).Width = 18;
            sheet.Column(7).Width = 24;

            using var stream = new MemoryStream();

            workbook.SaveAs(stream);

            return stream.ToArray();
        }
    }
}
