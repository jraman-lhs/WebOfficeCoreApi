namespace LHS_WEB_API.Helper.EmailTemplates
{
    public class EmailTemplateBuilder
    {

    public static string BuildEmployeeAccountCreationEmail(
    string firstName,
    string username,
    string password,
    string confirmationLink,
    string siteUrl,   
    string logoUrl,
    string bannerUrl
            )
        {               
            return $@"
    <html>
    <body style='font-family: Arial, sans-serif; background-color: #f8f9fa; margin: 0; padding: 0;'>

        <table width='100%' cellspacing='0' cellpadding='0'>
            <tr>
                <td align='center'>
                    <table width='100%' style='max-width: 600px; background-color: #ffffff; padding: 20px; border-radius: 10px;'>
                        <tr>
                            <td>
                                <h2 style='color: #333;'>Welcome to LHS, {firstName}!</h2>
                                <p>We're excited to have you on board. Your employee account has been successfully created.</p>

                                <p><strong>Username:</strong> {username}</p>
                                <p><strong>Temporary Password:</strong> {password}</p>

                                <p>To get started, please confirm your email address:</p>
                                <p style='text-align: center;'>
                                    <a href='{confirmationLink}'
                                       style='background-color: #007bff; color: white; padding: 10px 25px;
                                              text-decoration: none; border-radius: 5px; font-size: 16px;'>
                                        Confirm Your Email
                                    </a>
                                </p>

                                <p>After confirming, please <strong>log in</strong> and change your password for security reasons.</p>

                                <p>You can access the platform here: <a href='http://103.61.225.80/LHSWebPortal/login'>'http://103.61.225.80/LHSWebPortal/login'</a></p>
                            </td>
                        </tr>
                    </table>
                </td>
            </tr>
            <tr>
                <td align='center'>
                    <p style='font-size: 12px; color: #666; padding: 20px; max-width: 600px; margin: auto;'>
                        <strong>LIVELIHOOD SYSTEMS Pvt. Ltd.</strong><br />
                        1st Floor, Purnima Sadan, No.- 4, Uliyan<br />
                        Jamshedpur, Jharkhand Phone - 0657 244 3154<br />
                        <a href='mailto:support@lhsindia.com'>support@lhsindia.com</a> | 0657 244 3154
                    </p>
                </td>
            </tr>

            <tr>
                <td>
                    <hr style='border: none; border-top: 1px solid #ddd; margin: 0 20px;' />
                    <p style='font-size: 11px; color: gray; padding: 20px; max-width: 600px; margin: auto;'>
                        This email is confidential and intended only for the person or entity to whom it is addressed.
                        If you are not the intended recipient, please notify the sender immediately and delete this email.
                        Unauthorized use, disclosure, or distribution is strictly prohibited.
                    </p>
                </td>
            </tr>
        </table>

    </body>
    </html>";
        }
        
    }
}
