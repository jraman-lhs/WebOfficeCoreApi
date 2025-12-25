using iTextSharp.text;
using iTextSharp.text.pdf;

namespace LHS_WEB_API.Helper.PdfTempltes.Common
{
    public abstract class PdfBaseTemplate
    {
        private readonly string _webRootPath;

        protected BaseColor PrimaryColor = new BaseColor(14, 116, 144);
        protected BaseColor LightGray = new BaseColor(240, 240, 240);

        protected Font TitleFont => FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 12);
        protected Font LabelFont => FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 9);
        protected Font TextFont => FontFactory.GetFont(FontFactory.HELVETICA, 9);

        public PdfBaseTemplate(string webRootPath)
        {
            _webRootPath = webRootPath;
        }

        protected void AddHeader(Document doc, string title)
        {
            PdfPTable header = new PdfPTable(2) { WidthPercentage = 100 };
            header.SetWidths(new float[] { 20, 80 });

            // Use _webRootPath instead of AppDomain
            string logoPath = Path.Combine(_webRootPath, "assets", "logo.png");

            if (File.Exists(logoPath))
            {
                Image logo = Image.GetInstance(logoPath);
                logo.ScaleAbsolute(100f, 30f);
                header.AddCell(new PdfPCell(logo) { Border = Rectangle.NO_BORDER });
            }
            else
            {
                header.AddCell(new PdfPCell(new Phrase("")) { Border = Rectangle.NO_BORDER });
            }

            header.AddCell(new PdfPCell(new Phrase(title, TitleFont))
            {
                BackgroundColor = PrimaryColor,
                HorizontalAlignment = Element.ALIGN_RIGHT,
                Padding = 6,
                Border = Rectangle.NO_BORDER
            });

            doc.Add(header);
        }

        public abstract void Build(Document doc);
    }
}
