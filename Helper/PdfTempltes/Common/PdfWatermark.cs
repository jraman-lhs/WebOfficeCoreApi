using iTextSharp.text;
using iTextSharp.text.pdf;

namespace LHS_WEB_API.Helper.PdfTempltes.Common
{
    public class PdfWatermark : PdfPageEventHelper
    {
        public string WatermarkText { get; set; } = "CONFIDENTIAL";

        public override void OnEndPage(PdfWriter writer, Document document)
        {
            PdfContentByte cb = writer.DirectContentUnder;
            cb.BeginText();
            BaseFont font = BaseFont.CreateFont(BaseFont.HELVETICA_BOLD, BaseFont.CP1252, BaseFont.NOT_EMBEDDED);
            cb.SetColorFill(new BaseColor(200, 200, 200)); // light gray
            cb.SetFontAndSize(font, 60);
            cb.ShowTextAligned(Element.ALIGN_CENTER, WatermarkText,
                document.PageSize.Width / 2, document.PageSize.Height / 2, 45);
            cb.EndText();
        }
    }
}
