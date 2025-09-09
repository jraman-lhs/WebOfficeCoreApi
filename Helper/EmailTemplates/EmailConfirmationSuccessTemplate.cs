namespace LHS_WEB_API.Helper.EmailTemplates
{
    public class EmailConfirmationSuccessTemplate
    {
        public static string Build(string firstName, string siteUrl)
        {
            return $@"
<!DOCTYPE html>
<html lang='en'>
<head>
    <meta charset='UTF-8'>
    <title>Email Confirmed</title>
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
            color: #28a745;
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
        <h2>Email Confirmed Successfully 🎉</h2>
        <p>Hi {firstName},</p>
        <p>Your email has been successfully confirmed. Welcome aboard!</p>
        <a class='btn' href='http://103.61.225.80/LHSWebPortal/login'>Click here to Login</a>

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
