using iTextSharp.text;
using LHS_WEB_API.Helper.PdfTempltes.Common;
using static LHS_WEB_API.Models.ViewModel.ViewModel;

namespace LHS_WEB_API.Helper.PdfTempltes.Templates
{
    public class OfferLetterPdf : PdfBaseTemplate
    {
        private readonly EmployeePdfModel _emp;
        private readonly List<string> _paragraphs;

        // Pass webRootPath to base
        public OfferLetterPdf(string webRootPath, EmployeePdfModel emp, List<string> paragraphs)
            : base(webRootPath)
        {
            _emp = emp;
            _paragraphs = paragraphs;
        }

        public override void Build(Document doc)
        {
            AddHeader(doc, "OFFER LETTER");

            doc.Add(new Paragraph($"Date: {DateTime.Now:dd-MMM-yyyy}\n\n", TextFont));

            foreach (var para in _paragraphs)
            {
                doc.Add(new Paragraph(ReplacePlaceholders(para), TextFont)
                { SpacingAfter = 5f, Alignment = Element.ALIGN_JUSTIFIED });
            }
        }

        private string ReplacePlaceholders(string text)
        {
            return text.Replace("{EmpName}", _emp.EmpName)
                       .Replace("{EmpCode}", _emp.EmpCode)
                       .Replace("{Designation}", _emp.Designation)
                       .Replace("{Department}", _emp.Department)
                       .Replace("{JoiningDate}", _emp.JoiningDate.ToString("dd-MMM-yyyy"));
        }
    }

}
