using LHS_WEB_API.Data;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace LHS_WEB_API.Models
{
    public class App
    {       
        public static IEnumerable<SelectListItem> SelectListGenders(string Selected = "")
        {
            List<SelectListItem> lstGender = new List<SelectListItem>();
            lstGender.Add(new SelectListItem { Text = "- Select -", Value = "" });
            lstGender.Add(new SelectListItem { Text = "Male", Value = "M" });
            lstGender.Add(new SelectListItem { Text = "Female", Value = "F" });
            return new SelectList(lstGender, "Value", "Text", Selected);
        }
              
        public static IEnumerable<SelectListItem> SelectListIsActive()
        {
            List<SelectListItem> lstValidVal = new List<SelectListItem>();
            lstValidVal.Add(new SelectListItem { Text = "Yes", Value = "1" });
            lstValidVal.Add(new SelectListItem { Text = "No", Value = "0" });
            return lstValidVal.AsEnumerable();
        }
        public static IEnumerable<SelectListItem> SelectListBanks()
        {
            List<SelectListItem> lstValidVal = new List<SelectListItem>();
            lstValidVal.Add(new SelectListItem() { Text = "- Select Bank -", Value = "" });
            lstValidVal.Add(new SelectListItem() { Text = "ALLAHABAD BANK", Value = "ALLAHABAD BANK" });
            lstValidVal.Add(new SelectListItem() { Text = "AXIS BANK", Value = "AXIS BANK" });
            lstValidVal.Add(new SelectListItem() { Text = "BANDHAN BANK", Value = "BANDHAN BANK" });
            lstValidVal.Add(new SelectListItem() { Text = "BANK OF BARODA", Value = "BANK OF BARODA" });
            lstValidVal.Add(new SelectListItem() { Text = "BANK OF INDIA", Value = "BANK OF INDIA" });
            lstValidVal.Add(new SelectListItem() { Text = "CANARA BANK", Value = "CANARA BANK" });
            lstValidVal.Add(new SelectListItem() { Text = "CENTRAL BANK OF INDIA", Value = "CENTRAL BANK OF INDIA" });
            lstValidVal.Add(new SelectListItem() { Text = "CORPORATION BANK", Value = "CORPORATION BANK" });
            lstValidVal.Add(new SelectListItem() { Text = "HDFC BANK", Value = "HDFC BANK" });
            lstValidVal.Add(new SelectListItem() { Text = "ICICI BANK", Value = "ICICI BANK" });
            lstValidVal.Add(new SelectListItem() { Text = "IDBI BANK", Value = "IDBI BANK" });
            lstValidVal.Add(new SelectListItem() { Text = "INDIAN BANK", Value = "INDIAN BANK" });
            lstValidVal.Add(new SelectListItem() { Text = "INDIAN OVERSEAS BANK", Value = "INDIAN OVERSEAS BANK" });
            lstValidVal.Add(new SelectListItem() { Text = "INDUSIND BANK", Value = "INDUSIND BANK" });
            lstValidVal.Add(new SelectListItem() { Text = "KOTAK MAHINDRA BANK", Value = "KOTAK MAHINDRA BANK" });
            lstValidVal.Add(new SelectListItem() { Text = "PUNJAB NATIONAL BANK", Value = "PUNJAB NATIONAL BANK" });
            lstValidVal.Add(new SelectListItem() { Text = "STATE BANK OF INDIA", Value = "STATE BANK OF INDIA" });
            lstValidVal.Add(new SelectListItem() { Text = "SYNDICATE BANK", Value = "SYNDICATE BANK" });
            lstValidVal.Add(new SelectListItem() { Text = "UNION BANK OF INDIA", Value = "UNION BANK OF INDIA" });
            lstValidVal.Add(new SelectListItem() { Text = "UNITED COMMERCIAL BANK", Value = "UNITED COMMERCIAL BANK" });
            return lstValidVal.AsEnumerable();
        }
        public static IEnumerable<SelectListItem> SelectListPayModes()
        {
            List<SelectListItem> lstValidVal = new List<SelectListItem>();
            lstValidVal.Add(new SelectListItem() { Text = "Online", Value = "Online" });
            lstValidVal.Add(new SelectListItem() { Text = "NEFT", Value = "NEFT" });
            lstValidVal.Add(new SelectListItem() { Text = "RTGS", Value = "RTGS" });
            lstValidVal.Add(new SelectListItem() { Text = "IMPS", Value = "IMPS" });
            lstValidVal.Add(new SelectListItem() { Text = "Cheque", Value = "Cheque" });
            lstValidVal.Add(new SelectListItem() { Text = "Cash", Value = "Cash" });
            lstValidVal.Add(new SelectListItem() { Text = "Others", Value = "Others" });
            return lstValidVal.OrderBy(o => o.Text).AsEnumerable();
        }
        public static IEnumerable<SelectListItem> SelectListBloodGroups(string Selected = "")
        {
            List<SelectListItem> selectListItems = new List<SelectListItem>();
            selectListItems.Add(new SelectListItem { Text = "- Select -", Value = "" });
            selectListItems.Add(new SelectListItem() { Text = "A+", Value = "A+" });
            selectListItems.Add(new SelectListItem() { Text = "A-", Value = "A-" });
            selectListItems.Add(new SelectListItem() { Text = "B+", Value = "B+" });
            selectListItems.Add(new SelectListItem() { Text = "B-", Value = "B-" });
            selectListItems.Add(new SelectListItem() { Text = "AB+", Value = "AB+" });
            selectListItems.Add(new SelectListItem() { Text = "AB-", Value = "AB-" });
            selectListItems.Add(new SelectListItem() { Text = "O+", Value = "O+" });
            selectListItems.Add(new SelectListItem() { Text = "O-", Value = "O-" });
            return new SelectList(selectListItems, "Value", "Text", Selected);
        }
        public static IEnumerable<SelectListItem> SelectListIndicators()
        {
            List<SelectListItem> lstIndic = new List<SelectListItem>();
            SelectListItem item = new SelectListItem();
            item.Text = "Yes";
            item.Value = "1";
            SelectListItem item1 = new SelectListItem();
            item1.Text = "No";
            item1.Value = "0";
            lstIndic.Add(item);
            lstIndic.Add(item1);
            return lstIndic.AsEnumerable();
        }
        public static IEnumerable<SelectListItem> SelectListCompPercType()
        {
            List<SelectListItem> lstIndic = new List<SelectListItem>();
            lstIndic.Add(new SelectListItem { Text = "Percentage", Value = "Percentage" });
            lstIndic.Add(new SelectListItem { Text = "Fixed Amount", Value = "Value" });
            lstIndic.Add(new SelectListItem { Text = "Not Applicable", Value = "NA" });
            return lstIndic.AsEnumerable();
        }
      
        public static SelectList SelectListFinYrs(string Selected = "")
        {
            var currentYear = DateTime.Now.Year;
            List<SelectListItem> items = new List<SelectListItem>();
            for (int i = 0; i <= 3; i++)
            {
                items.Add(new SelectListItem { Text = (currentYear - i).ToString(), Value = (currentYear - i).ToString() });
            }
            items.ElementAt(1).Selected = true;
            return new SelectList(items, "Value", "Text", Selected);
        }
        public static SelectList SelectListMonths(string Selected = "")
        {

            List<SelectListItem> items = new List<SelectListItem>();
            // items.Add(new SelectListItem { Text = "- Select Month -", Value = "" });
            items.Add(new SelectListItem { Text = "January", Value = "January" });
            items.Add(new SelectListItem { Text = "February", Value = "February" });
            items.Add(new SelectListItem { Text = "March", Value = "March" });
            items.Add(new SelectListItem { Text = "April", Value = "April" });
            items.Add(new SelectListItem { Text = "May", Value = "May" });
            items.Add(new SelectListItem { Text = "June", Value = "June" });
            items.Add(new SelectListItem { Text = "July", Value = "July" });
            items.Add(new SelectListItem { Text = "August", Value = "August" });
            items.Add(new SelectListItem { Text = "September", Value = "September" });
            items.Add(new SelectListItem { Text = "October", Value = "October" });
            items.Add(new SelectListItem { Text = "November", Value = "November" });
            items.Add(new SelectListItem { Text = "December", Value = "December" });
            return new SelectList(items, "Value", "Text", Selected);
        }
        public static SelectList SelectListSalType(string Selected = "")
        {
            List<SelectListItem> items = new List<SelectListItem>();
            items.Add(new SelectListItem { Text = "- Select Sal Type -", Value = "" });
            items.Add(new SelectListItem { Text = "Minimum Wages", Value = "WAGES" });
            items.Add(new SelectListItem { Text = "Delivery Order", Value = "DO" });
            items.Add(new SelectListItem { Text = "Work Order", Value = "WO" });
            items.Add(new SelectListItem { Text = "Fixed Salary", Value = "FIXED" });
            return new SelectList(items, "Value", "Text", Selected);
        }
        public static SelectList SelectAdjustment(string Selected = "")
        {
            List<SelectListItem> items = new List<SelectListItem>();
            items.Add(new SelectListItem { Text = "- Select Adjustment Type -", Value = "" });
            items.Add(new SelectListItem { Text = "Addition", Value = "1" });
            items.Add(new SelectListItem { Text = "Deduction", Value = "-1" });
            return new SelectList(items, "Value", "Text", Selected);
        }
        public static SelectList SelectListBoolean(bool Selected = false)
        {
            List<SelectListItem> items = new List<SelectListItem>();
            items.Add(new SelectListItem { Text = "- Select -", Value = "" });
            items.Add(new SelectListItem { Text = "Yes", Value = "true" });
            items.Add(new SelectListItem { Text = "No", Value = "false" });
            return new SelectList(items, "Value", "Text", Selected);
        }
        public static string ConvertNumbertoWords(long number)
        {
            if (number == 0) return "ZERO";
            if (number < 0) return "minus " + ConvertNumbertoWords(Math.Abs(number));
            string words = "";
            if ((number / 1000000) > 0)
            {
                words += ConvertNumbertoWords(number / 100000) + " LAKES ";
                number %= 1000000;
            }
            if ((number / 1000) > 0)
            {
                words += ConvertNumbertoWords(number / 1000) + " THOUSAND ";
                number %= 1000;
            }
            if ((number / 100) > 0)
            {
                words += ConvertNumbertoWords(number / 100) + " HUNDRED ";
                number %= 100;
            }
            //if ((number / 10) > 0)  
            //{  
            // words += ConvertNumbertoWords(number / 10) + " RUPEES ";  
            // number %= 10;  
            //}  
            if (number > 0)
            {
                if (words != "") words += "AND ";
                var unitsMap = new[] { "ZERO", "ONE", "TWO", "THREE", "FOUR", "FIVE", "SIX", "SEVEN", "EIGHT", "NINE", "TEN", "ELEVEN", "TWELVE", "THIRTEEN", "FOURTEEN", "FIFTEEN", "SIXTEEN", "SEVENTEEN", "EIGHTEEN", "NINETEEN" };
                var tensMap = new[] { "ZERO", "TEN", "TWENTY", "THIRTY", "FORTY", "FIFTY", "SIXTY", "SEVENTY", "EIGHTY", "NINETY" };
                if (number < 20) words += unitsMap[number];
                else
                {
                    words += tensMap[number / 10];
                    if ((number % 10) > 0) words += " " + unitsMap[number % 10];
                }
            }
            return words;
        }
    }
}
