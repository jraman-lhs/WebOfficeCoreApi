using static LHS_WEB_API.Models.TableModel.TableModel;

namespace LHS_WEB_API.Helper.EmailTemplates
{ 
    public class ApplicationTemplateBuilder
    {
        private static string Header(string logoUrl) => $@"
            <table width='100%' cellspacing='0' cellpadding='0' style='background-color: #007bff; padding: 10px 0;'>
                <tr>
                    <td align='center'>
                        <img src='{logoUrl}' alt='LHS Logo' width='150' style='display: block;' />
                    </td>
                </tr>
            </table>";

        private static string Footer => @"
            <table width='100%' cellspacing='0' cellpadding='0' style='margin-top: 30px; font-size: 12px; color: #666;'>
                <tr>
                    <td align='center' style='padding: 20px; max-width: 600px; margin: auto;'>
                        <strong>LIVELIHOOD SYSTEMS</strong><br />
                        NO-12, Ranapratap Path, Behind ICICI Bank, Kadma,<br />
                        Jamshedpur, Jharkhand , 831005 <br />
                        <a href='mailto:hr@lhsindia.com'>hr@lhsindia.com</a> 
                    </td>
                </tr>
                <tr>
                    <td align='center' style='padding: 10px 20px; color: gray; font-size: 11px; max-width: 600px; margin: auto;'>
                        This email is confidential and intended only for the person or entity to whom it is addressed.<br />
                        If you are not the intended recipient, please notify the sender immediately and delete this email.<br />
                        Unauthorized use, disclosure, or distribution is strictly prohibited.
                    </td>
                </tr>
            </table>";

        public static string BuildCandidateConfirmationEmail(string fullName, string position, string logoUrl)
        {
            return $@"
            <html>
            <body style='font-family: Arial, sans-serif; background-color: #f0f4f8; margin: 0; padding: 0;'>               
                <table width='100%' style='max-width: 600px; background-color: #ffffff; padding: 30px; border-radius: 12px; margin: 20px auto; box-shadow: 0 4px 8px rgba(0,0,0,0.1);'>
                    <tr>
                        <td style='text-align: center;'>
                            <h1 style='color: #28a745;'>Application Submitted Successfully!</h1>
                            <p style='font-size: 18px;'>Hi <strong>{fullName}</strong>,</p>
                            <p>Thank you for applying for the position of <strong>{position}</strong>.</p>
                            <p>We appreciate your interest and will review your application carefully.</p>
                            <p>If you have any questions, feel free to reach out to us.</p>
                            <p style='margin-top: 30px; font-weight: bold;'>Best regards,<br />The LHS Team</p>
                        </td>
                    </tr>
                </table>
                {Footer}
            </body>
            </html>";
        }

        public static string BuildAdminNotificationEmail(
            string fullName,
            string email,
            string phone,
            string address,
            string position,
            string coverLetter,
            string logoUrl)
        {
            var coverLetterHtml = string.IsNullOrEmpty(coverLetter) ? "<em>No cover letter provided.</em>" : coverLetter.Replace("\n", "<br/>");

            return $@"
            <html>
            <body style='font-family: Verdana, sans-serif; background-color: #ffffff; margin: 0; padding: 0;'>                
                <table width='100%' style='max-width: 600px; background-color: #fff3cd; padding: 20px; border-radius: 6px; margin: 20px auto; border: 1px solid #ffeeba;'>
                    <tr>
                        <td>
                            <h2 style='color: #856404;'>📢 New Job Application Received</h2>
                            <p><strong>Applicant Name:</strong> {fullName}</p>
                            <p><strong>Email:</strong> {email}</p>
                            <p><strong>Phone:</strong> {phone}</p>
                            <p><strong>Address:</strong> {address}</p>
                            <p><strong>Position Applied For:</strong> {position}</p>
                            <p><strong>Cover Letter:</strong><br />{coverLetterHtml}</p>
                            <p><strong>Resume:</strong> Attached with this email.</p>
                        </td>
                    </tr>
                </table>
                {Footer}
            </body>
            </html>";
        }


        //public static string BuildOtpEmailTemplate(string fullName, string otpCode)
        //{
        //      //< img src = '{logoUrl}' alt = 'Company Logo' style = 'height: 60px; margin-bottom: 20px;' />
        //    return $@"
        //    <html>
        //    <body style='font-family: Arial, sans-serif; background-color: #f0f4f8; margin: 0; padding: 0;'>
        //        <table width='100%' style='max-width: 600px; background-color: #ffffff; padding: 30px; border-radius: 12px; margin: 20px auto; box-shadow: 0 4px 8px rgba(0,0,0,0.1);'>
        //            <tr>
        //                <td style='text-align: center;'>                  
        //                    <h2 style='color: #007bff;'>Password Reset OTP</h2>
        //                    <p style='font-size: 16px;'>Hi <strong>{fullName}</strong>,</p>
        //                    <p>You requested to reset your password. Please use the OTP below to complete the process:</p>
        //                    <p style='font-size: 24px; font-weight: bold; color: #28a745; margin: 20px 0;'>{otpCode}</p>
        //                    <p>This OTP is valid for <strong>10 minutes</strong>.</p>
        //                    <p>If you did not request this, please ignore this email or contact support.</p>
        //                    <p style='margin-top: 30px;'>Regards,<br />The LHS Team</p>
        //                </td>
        //            </tr>
        //        </table>
        //        {Footer}
        //    </body>
        //    </html>";
        //}



        //    public static string BuildOtpEmailTemplate(string fullName, string username, string otpCode)
        //    {
        //        return $@"
        //<html>
        //<body style='font-family: Arial, sans-serif; background-color: #f0f4f8; margin: 0; padding: 0;'>
        //    <table width='100%' style='max-width: 600px; background-color: #ffffff; padding: 30px; border-radius: 12px; margin: 20px auto; box-shadow: 0 4px 8px rgba(0,0,0,0.1);'>
        //        <tr>
        //            <td style='text-align: left;'>                  
        //                <p style='font-size: 16px;'>Hi <strong>{fullName}</strong>,</p>

        //                <p style='font-size: 14px; margin-top: 20px;'>
        //                    <strong>User Name:</strong> {username}<br />
        //                    <strong>OTP:</strong> <span style='color: #28a745; font-weight: bold;'>{otpCode}</span>
        //                </p>

        //                <p style='margin-top: 30px;'>You requested to reset your password. Please use the OTP above to complete the process.</p>
        //                <p>This OTP is valid for <strong>10 minutes</strong>.</p>
        //                <p>If you did not request this, please ignore this email or contact support.</p>

        //                <p style='margin-top: 30px;'>Regards,<br />The LHS Team</p>
        //            </td>
        //        </tr>
        //    </table>
        //    {Footer}
        //</body>
        //</html>";
        //    }


        public static string BuildOtpEmailTemplate(string fullName, string username, string otpCode)
        {
            return $@"
            <html>
            <body style='font-family: Arial, sans-serif; background-color: #f0f4f8; margin: 0; padding: 0;'>
                <table width='100%' style='max-width: 600px; background-color: #ffffff; padding: 30px; border-radius: 12px; margin: 20px auto; box-shadow: 0 4px 8px rgba(0,0,0,0.1);'>
                    <tr>
                        <td style='text-align: left;'>                  
                            <p style='font-size: 16px;'>Hi <strong>{fullName}</strong>,</p>

                            <p style='font-size: 15px; margin-top: 20px;'>
                                As per your request to reset your password, please find your account details below:
                            </p>

                            <p style='font-size: 14px; margin-top: 15px;'>
                                <strong>Username:</strong> {username}<br />
                                <strong>One-Time Password (OTP):</strong> <span style='color: #28a745; font-weight: bold;'>{otpCode}</span>
                            </p>

                            <p style='margin-top: 25px;'>Use the OTP above to complete your password reset. This OTP is valid for <strong>10 minutes</strong>.</p>

                            <p>After resetting your password, you can log in to your account using the username provided above.</p>

                            <p>If you did not initiate this request, please disregard this message or contact our support team immediately.</p>

                            <p style='margin-top: 30px;'>Regards,<br />The LHS Team</p>
                        </td>
                    </tr>
                </table>
                {Footer}
            </body>
            </html>";
        }


        public static string BuildAttendanceNotificationEmail(
    string fullName,
    string logoUrl,
    string portalUrl,
    string month
    )
        {
            return $@"
    <html>
    <body style='font-family: Arial, sans-serif; background-color: #f0f4f8; margin: 0; padding: 0;'>
        
        <table width='100%' style='max-width: 650px; background-color: #ffffff; 
               padding: 30px; border-radius: 12px; margin: 20px auto; 
               box-shadow: 0 4px 8px rgba(0,0,0,0.1);'>
            <tr>
                <td style='text-align: center;'>                                    
                    <p style='font-size: 16px;'>Hi <strong>{fullName}</strong>,</p>

                    <p style='text-align: left; line-height: 1.6;'>
                        As part of our HR digital initiative program, all employees are required 
                        to mark their attendance daily in our portal.
                    </p>

                    <p style='text-align: left; line-height: 1.6;'>
                        Please find attached the attendance report for the month of 
                        <strong>{month}</strong> for your reference. Kindly review it and make the necessary 
                        updates in the portal. Your salary will be generated based on the attendance recorded.
                    </p>

                    <p style='text-align: left; line-height: 1.6;'>
                        Employees who have not updated their attendance are requested to complete it 
                        at the earliest.
                    </p>

                    <p style='text-align: left; line-height: 1.6;'>
                        Additionally, the <strong>salary slip for the month of September</strong> is now available 
                        on the portal. Please log in and check your slip. If you face any issues, kindly take a 
                        screenshot and email it to us. The system is currently in pilot mode, and your feedback 
                        will help us improve.
                    </p>

                    <p style='text-align: left; line-height: 1.6;' >
                       <a class='btn' href='https://www.lhsindia.com/'>Portal Link</a>
                    </p>

                    <p style='text-align: left; line-height: 1.6;'>
                        For any issues, please write to: <br/>
                        <a href='mailto:dinesh@lhsindia.com'>dinesh@lhsindia.com</a> and 
                        <a href='mailto:hr@lhsindia.com'>hr@lhsindia.com</a>
                    </p>

                    <p style='margin-top: 30px; font-weight: bold;'>
                        Best regards,<br />The HR Team
                    </p>
                </td>
            </tr>
        </table>

        {Footer}
    </body>
    </html>";
        }

        public static string BuildDocumentExpiryEmail(
    string employeeName,
    string documentName,
    DateTime expiryDate,
    string type // "Reminder" | "Expired"
)
        {
            var titleColor = type == "Expired" ? "#dc3545" : "#ffc107";
            var titleText = type == "Expired"
                ? "Document Expired"
                : "Document Expiry Reminder";

            var message = type == "Expired"
                ? $"Your document <strong>{documentName}</strong> has <strong>expired</strong>."
                : $"Your document <strong>{documentName}</strong> is going to <strong>expire soon</strong>.";

            return $@"
        <html>
        <body style='font-family: Arial, sans-serif; background-color: #f0f4f8; margin: 0; padding: 0;'>

         <!-- 🔴 TESTING MODE WARNING -->
            <div style='background-color: #ffdddd; color: #a70000; padding: 10px; border: 1px solid #a70000; font-weight: bold; text-align: center; margin-bottom: 20px;'>
                ⚠️ SYSTEM IS IN TESTING MODE — Some data may be incomplete or inaccurate.  
                For any query, please contact to admin at <a href='mailto:dinesh@lhsindia.com'>dinesh@lhsindia.com</a>.
            </div>

            <table width='100%' style='max-width: 600px; background-color: #ffffff; padding: 30px; border-radius: 12px; margin: 20px auto; box-shadow: 0 4px 8px rgba(0,0,0,0.1);'>
                <tr>
                    <td style='text-align: left;'>

                        <h2 style='color: {titleColor}; margin-bottom: 10px;'>
                            {titleText}
                        </h2>

                        <p style='font-size: 16px;'>Hi <strong>{employeeName}</strong>,</p>

                        <p style='font-size: 15px; margin-top: 15px;'>
                            {message}
                        </p>

                        <p style='font-size: 14px; margin-top: 15px;'>
                            <strong>Document Name:</strong> {documentName}<br />
                            <strong>Expiry Date:</strong> {expiryDate:dd-MMM-yyyy}
                        </p>

                        <p style='margin-top: 20px;'>
                            Please take the necessary action to renew or update this document.
                        </p>

                        <p style='margin-top: 25px;'>
                            If you have already renewed this document, please ignore this message.
                        </p>

                        <p style='margin-top: 30px;'>
                            Regards,<br />
                            <strong>The LHS Team</strong>
                        </p>

                    </td>
                </tr>
            </table>   
             <!-- SYSTEM GENERATED NOTICE -->
<div style=""background-color:#fff3cd;
            color:#856404;
            padding:8px;
            border:1px solid #ffeeba;
            font-size:12px;
            text-align:center;
            margin-bottom:15px;"">
    This is a <strong>system-generated email</strong>. For any queries, please contact the system administrator.
</div>
        </body>
        </html>";
        }



        public static string BuildMonthlyAttendanceEmail(
        string firstName,
        string lastName,
        DateTime today,
        string shiftName,
        List<EmployeeAttendanceDaily> monthlyAttendance)
        {
            // Monthly summary
            int presentCount = monthlyAttendance.Count(a => a.AttendanceStatus == "Present");
            int absentCount = monthlyAttendance.Count(a => a.AttendanceStatus == "Absent");
            int offCount = monthlyAttendance.Count(a => a.AttendanceStatus == "Off");
            int leaveCount = monthlyAttendance.Count(a => !string.IsNullOrEmpty(a.LeaveType));

            // Day-wise table
            var tableRows = "";
            foreach (var att in monthlyAttendance.OrderBy(a => a.AttendanceDate))
            {
                tableRows += $@"
                <tr>
                    <td style='padding:5px; border:1px solid #ddd;'>{att.AttendanceDate:dd-MMM}</td>
                    <td style='padding:5px; border:1px solid #ddd;'>{att.AttendanceStatus ?? "Not Submitted"}</td>
                    <td style='padding:5px; border:1px solid #ddd;'>{att.InTime ?? "-"}</td>
                    <td style='padding:5px; border:1px solid #ddd;'>{att.OutTime ?? "-"}</td>
                    <td style='padding:5px; border:1px solid #ddd;'>{att.LeaveType ?? "-"}</td>
                   <td style='padding:5px; border:1px solid #ddd;'>{att.Remarks ?? "-"}</td>
                </tr>";
            }

            return $@"
            <html>
            <body style='font-family: Arial, sans-serif;'>
              <!-- 🔴 TESTING MODE WARNING -->
                <div style='background-color: #ffdddd; color: #a70000; padding: 10px; border: 1px solid #a70000; font-weight: bold; text-align: center; margin-bottom: 20px;'>
                    ⚠️ SYSTEM IS IN TESTING MODE — Some data may be incomplete or inaccurate.  
                    For any query, please contact to admin at <a href='mailto:dinesh@lhsindia.com'>dinesh@lhsindia.com</a>.
                </div>

                <h3>Attendance Alert</h3>
                <p>Hi {firstName} {lastName},</p>
                <p>Your attendance for this month is incomplete or missing.</p>
                <p>Shift: {shiftName}</p>
             <p>Please update your attendance.</p>

                <h4>Current Month Summary:</h4>
                <p>
                    Present: {presentCount} | Absent: {absentCount} | Off: {offCount} | Leave: {leaveCount}
                </p>

                <h4>Day-wise Attendance:</h4>
                <table style='border-collapse: collapse; width:100%;'>
                    <thead>
                        <tr>
                            <th style='padding:5px; border:1px solid #ddd;'>Date</th>
                            <th style='padding:5px; border:1px solid #ddd;'>Status</th>
                            <th style='padding:5px; border:1px solid #ddd;'>In Time</th>
                            <th style='padding:5px; border:1px solid #ddd;'>Out Time</th>
                            <th style='padding:5px; border:1px solid #ddd;'>Leave Type</th>
                            <th style='padding:5px; border:1px solid #ddd;'>Remarks</th>
                        </tr>
                    </thead>
                    <tbody>
                        {tableRows}
                    </tbody>
                </table>

   
                <p>Regards,<br/>The LHS Team</p>
             <!-- SYSTEM GENERATED NOTICE -->
<div style=""background-color:#fff3cd;
            color:#856404;
            padding:8px;
            border:1px solid #ffeeba;
            font-size:12px;
            text-align:center;
            margin-bottom:15px;"">
    This is a <strong>system-generated email</strong>. For any queries, please contact the system administrator.
</div>

            </body>
            </html>";
        }

    }
}
