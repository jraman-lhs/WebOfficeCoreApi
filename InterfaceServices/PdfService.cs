using iTextSharp.text;
using iTextSharp.text.pdf;
using LHS_WEB_API.Helper.PdfTempltes.Common;

namespace LHS_WEB_API.InterfaceServices
{
    public class PdfService
    {
        // This is the PDF generator method
        public byte[] GeneratePdfAsync(PdfBaseTemplate template)
        {
            using var ms = new MemoryStream();
            Document doc = new Document(PageSize.A4, 35, 35, 40, 60);
            PdfWriter.GetInstance(doc, ms);
            doc.Open();
            template.Build(doc);
            doc.Close();
            return ms.ToArray();
        }
    }
}
