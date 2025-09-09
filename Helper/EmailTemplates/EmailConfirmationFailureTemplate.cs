namespace LHS_WEB_API.Helper.EmailTemplates
{
    public class EmailConfirmationFailureTemplate
    {
        public static string Build(string siteUrl)
        {
            return $@"
<!DOCTYPE html>
<html lang='en'>
<head>
    <meta charset='UTF-8'>
    <title>Email Confirmation Failed</title>
    <style>
        body {{
            font-family: Arial, sans-serif;
            background-color: #f3f3f3;
            margin: 0;
            padding: 0;
        }}
        .card {{
            background-color: #fff;
            max-width: 600px;
            margin: 50px auto;
            padding: 30px;
            border-radius: 8px;
            box-shadow: 0 2px 8px rgba(0,0,0,0.1);
            text-align: center;
        }}
        .card h2 {{
            color: #dc3545;
        }}
        .card p {{
            font-size: 16px;
            color: #555;
        }}
        .btn {{
            display: inline-block;
            margin-top: 20px;
            background-color: #007bff;
            color: white;
            padding: 10px 20px;
            text-decoration: none;
            border-radius: 5px;
        }}
        .footer {{
            margin-top: 30px;
            font-size: 12px;
            color: #888;
        }}
    </style>
</head>
<body>
    <div class='card'>
        <h2>Sorry, Email Confirmation Failed ❌</h2>
        <p>We were unable to confirm your email address.</p>
        <p>This may be due to an invalid or expired confirmation link.</p>
        <p>Please try again or contact your system administrator for assistance.</p>
        <a class='btn' href='http://103.61.225.80/LHSWebPortal/login'>Return to Login</a>

        <div class='footer'>
            <p><strong>LIVELIHOOD SYSTEMS Pvt. Ltd.</strong><br />
            1st Floor, Purnima Sadan, No.- 4, Uliyan, Jamshedpur, Jharkhand<br />
            Phone: 0657 244 3154 | Email: <a href='mailto:support@lhsindia.com'>support@lhsindia.com</a></p>
        </div>
    </div>
</body>
</html>";
        }
    }
}
