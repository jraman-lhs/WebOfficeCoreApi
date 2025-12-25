using iTextSharp.text;
using iTextSharp.text.pdf;

namespace LHS_WEB_API.Helper.PdfTempltes.Common
{
    public class PdfPageEvents : PdfPageEventHelper
    {
        private BaseFont _baseFont = BaseFont.CreateFont(BaseFont.HELVETICA, BaseFont.CP1252, BaseFont.NOT_EMBEDDED);

        public string FooterText { get; set; } = "";

        public override void OnEndPage(PdfWriter writer, Document document)
        {
            int pageN = writer.PageNumber;
            string text = !string.IsNullOrEmpty(FooterText) ? FooterText + $" - Page {pageN}" : $"Page {pageN}";

            PdfContentByte cb = writer.DirectContent;
            float len = _baseFont.GetWidthPoint(text, 8);

            cb.BeginText();
            cb.SetFontAndSize(_baseFont, 8);
            cb.SetTextMatrix((document.PageSize.Width - len) / 2, document.BottomMargin / 2);
            cb.ShowText(text);
            cb.EndText();
        }
    }
}
