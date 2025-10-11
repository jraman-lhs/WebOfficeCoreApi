using LHS_WEB_API.Models.ViewModel;
using LHS_WEB_API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using LHS_WEB_API.Interface;
using static LHS_WEB_API.Models.ViewModel.ViewModel;
using static LHS_WEB_API.Models.TableModel.TableModel;
using System.Web;
using LHS_WEB_API.Data;
using Microsoft.AspNetCore.WebUtilities;
using System.Text;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.AspNetCore.Identity.UI.Services;
using LHS_WEB_API.Helper.EmailTemplates;
using System.Net.Mail;
using System.Net;
using Newtonsoft.Json;
using System.Globalization;

namespace LHS_WEB_API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AccountController : ControllerBase
    {
        private readonly JWTService _jwtService;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IEmailService _emailService;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly ApplicationDbContext _context;
        private readonly IMemoryCache _memoryCache;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IConfiguration _configuration;
        public AccountController(
            JWTService jwtService,
            SignInManager<ApplicationUser> signInManager,
            UserManager<ApplicationUser> userManager,
            IEmailService emailService,
            RoleManager<IdentityRole> roleManager,
             ApplicationDbContext context,
                IMemoryCache memoryCache,
                IHttpContextAccessor httpContextAccessor,
                IConfiguration configuration
            )
        {
            _jwtService = jwtService;
            _signInManager = signInManager;
            _userManager = userManager;
            _emailService = emailService;
            _roleManager = roleManager;
            _context = context;
            _memoryCache = memoryCache;
            _httpContextAccessor = httpContextAccessor;
            _configuration = configuration;

        }

        [HttpPost("Register")]
        public async Task<ActionResult> Register(RegisterDto model)
        {
            if (await _userManager.FindByEmailAsync(model.Email) != null)
                return BadRequest($"An existing account is using {model.Email}, please try another.");

            var userToAdd = new ApplicationUser
            {
                FirstName = model.FirstName,
                LastName = model.LastName,
                UserName = model.Email,
                Email = model.Email,
                EmailConfirmed = false
            };

            var result = await _userManager.CreateAsync(userToAdd, model.Password);
            if (!result.Succeeded)
                return BadRequest(result.Errors);

            // Assign default role
            if (!await _roleManager.RoleExistsAsync("User"))
                await _roleManager.CreateAsync(new IdentityRole("User"));

            await _userManager.AddToRoleAsync(userToAdd, "User");

            // Generate email confirmation token
            var token = await _userManager.GenerateEmailConfirmationTokenAsync(userToAdd);
            var encodedToken = System.Web.HttpUtility.UrlEncode(token);
            string basePath = _configuration["AppSettings:BasePath"];
            var confirmationLink = $"{Request.Scheme}://{Request.Host}{basePath}/api/Account/ConfirmEmail?email={userToAdd.Email}&token={encodedToken}";

            var mailRequest = new Mailrequest
            {
                Email = userToAdd.Email,
                Subject = "Confirm your email",
                Emailbody = $@"
                    <h3>Welcome {userToAdd.FirstName},</h3>
                    <p>Please confirm your email by clicking the link below:</p>
                    <a href='{confirmationLink}'>Confirm Email</a>"


            };

            await _emailService.SendEmail(mailRequest);

            return Ok("Registration successful. Please check your email to confirm your account.");
        }

        //[HttpGet("ConfirmEmail")]
        //public async Task<IActionResult> ConfirmEmail(string email, string token)
        //{
        //    var user = await _userManager.FindByEmailAsync(email);
        //    if (user == null) return BadRequest("Invalid email.");

        //    var decodedToken = System.Web.HttpUtility.UrlDecode(token);
        //    var result = await _userManager.ConfirmEmailAsync(user, decodedToken);

        //    if (result.Succeeded)
        //        return Ok("Email confirmed successfully.");
        //    else
        //        return BadRequest("Email confirmation failed.");
        //}

        [HttpGet("ConfirmEmail")]
        public async Task<IActionResult> ConfirmEmail(string email, string token)
        {
            var user = await _userManager.FindByEmailAsync(email);
            if (user == null)
            {
                return GetFailurePage();
            }

            var decodedBytes = WebEncoders.Base64UrlDecode(token);
            var decodedToken = Encoding.UTF8.GetString(decodedBytes);

            var result = await _userManager.ConfirmEmailAsync(user, decodedToken);

            if (!result.Succeeded)
            {
                return GetFailurePage();
            }

            // On success
            var request = _httpContextAccessor.HttpContext?.Request;
            string siteUrl = $"{request?.Scheme}://{request?.Host.Value}";
            var successHtml = EmailConfirmationSuccessTemplate.Build(user.FirstName, siteUrl);

            return new ContentResult
            {
                ContentType = "text/html",
                StatusCode = 200,
                Content = successHtml
            };
        }

        private ContentResult GetFailurePage()
        {
            var request = _httpContextAccessor.HttpContext?.Request;
            string siteUrl = $"{request?.Scheme}://{request?.Host.Value}";
            var failureHtml = EmailConfirmationFailureTemplate.Build(siteUrl);

            return new ContentResult
            {
                ContentType = "text/html",
                StatusCode = 400,
                Content = failureHtml
            };
        }



        [HttpPost("Login")]
        public async Task<ActionResult<UserDto>> Login(LoginDto model)
        {
            var user = await _userManager.FindByNameAsync(model.UserName);
            if (user == null || !user.EmailConfirmed)
                return Unauthorized("Invalid username or Please confirm your email before login.");

            var result = await _signInManager.CheckPasswordSignInAsync(user, model.Password, false);
            if (!result.Succeeded)
                return Unauthorized("Invalid username or password.");

            return await CreateApplicationUserDto(user);
        }

        [Authorize]
        [HttpGet("refresh-user-token")]
        public async Task<ActionResult<UserDto>> RefreshUserToken()
        {
            var user = await _userManager.FindByNameAsync(User.FindFirst(ClaimTypes.Email)?.Value);
            return await CreateApplicationUserDto(user);
        }


        [Authorize, HttpPost("Logout")]
        public IActionResult Logout()
        {
            return Ok("Logged out successfully.");
        }

        [HttpPost("ForgotUsername")]
        public async Task<IActionResult> ForgotUsername(OtpRequestDto dto)
        {
            var user = await _userManager.FindByEmailAsync(dto.Email);
            if (user == null) return BadRequest("Email not found.");

            var otp = new EmailOtp
            {
                Email = dto.Email,
                OtpCode = new Random().Next(100000, 999999).ToString(),
                ExpiresAt = DateTime.UtcNow.AddMinutes(10)
            };
            _context.EmailOtps.Add(otp);
            await _context.SaveChangesAsync();

            await _emailService.SendEmail(new Mailrequest
            {
                Email = dto.Email,
                Subject = "Your OTP Code",
                Emailbody = $"<p>Your OTP code is {otp.OtpCode}</p>"
            });

            return Ok("OTP sent.");
        }

        [HttpPost("VerifyUsernameOtp")]
        public async Task<IActionResult> VerifyUsernameOtp(OtpVerifyDto dto)
        {
            var otp = await _context.EmailOtps
                .Where(x => x.Email == dto.Email && x.OtpCode == dto.OtpCode && !x.IsUsed
                            && x.ExpiresAt > DateTime.UtcNow)
                .OrderByDescending(x => x.CreatedAt).FirstOrDefaultAsync();

            if (otp == null) return BadRequest("Invalid or expired OTP.");
            otp.IsUsed = true;
            await _context.SaveChangesAsync();

            var user = await _userManager.FindByEmailAsync(dto.Email);
            return Ok(new { Username = user.UserName });
        }

        [HttpPost("ForgotPassword")]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordDto dto)
        {
            var user = await _userManager.FindByEmailAsync(dto.Email);

            if (user == null)
            {
                var EmpDetails = await _context.Employees
                                   .Where(e => e.Email == dto.Email)
                                   .FirstOrDefaultAsync();
                if (EmpDetails == null)
                    return Ok(new { result = "fail", message = $"An existing account with Email {dto.Email} not found, please contact to admin." });
                    //throw new Exception($"An existing account with Email {dto.Email} not found, please contact to admin.");

                if (EmpDetails.IsActive == false)
                 return Ok(new { result = "fail", message = $"Employee with Name:{EmpDetails.EmpName} and Emp Code:{EmpDetails.EmpCode} is inactive,Please activate the Employee and try again." });
                //throw new Exception($"Employee with Name:{EmpDetails.EmpName} and Emp Code:{EmpDetails.EmpCode} is inactive,Please activate the Employee and try again.");

                EmpDetails.IsProfileApproved = false;
                EmpDetails.IsProfileApproved = false;

                // Create ASP.NET Identity user
                var userToAdd = new ApplicationUser
                {
                    FirstName = EmpDetails.EmpName,
                    LastName = "",
                    UserName = EmpDetails.EmpCode?.Replace(" ", "").Trim(),
                    Email = EmpDetails.Email,
                    EmailConfirmed = true,
                    IsActive = true,
                    EmpCode = EmpDetails.EmpCode,
                    CreatedAt = DateTime.Now,
                    CreatedBy = "DB System"
                };

                var dummyPassword = GenerateDummyPassword(16);
                var identityResult = await _userManager.CreateAsync(userToAdd, dummyPassword);

                if (!identityResult.Succeeded)
                {
                    var errorMessages = string.Join(", ", identityResult.Errors.Select(e => e.Description));
                    throw new Exception($"Failed to create identity user: {errorMessages}");
                }

                if (!await _roleManager.RoleExistsAsync("Employee"))
                {
                    await _roleManager.CreateAsync(new IdentityRole("Employee"));
                }

                await _userManager.AddToRoleAsync(userToAdd, "Employee");

                var token = await _userManager.GenerateEmailConfirmationTokenAsync(userToAdd);
                var tokenBytes = Encoding.UTF8.GetBytes(token);
                var encodedToken = WebEncoders.Base64UrlEncode(tokenBytes);
                await _context.SaveChangesAsync();


                user = userToAdd; // Set user for further processing
            }

            if (user == null || !user.EmailConfirmed)
                return BadRequest("Invalid email or user name or registered email is not verfied.Please contact to admin.");


            var ExistingUser = await _userManager.FindByEmailAsync(user.Email);
            if (ExistingUser == null || !ExistingUser.EmailConfirmed) return BadRequest("Invalid email.");

            //var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            //var encoded = HttpUtility.UrlEncode(token);

            //string basePath = _configuration["AppSettings:BasePath"];
            //var link = $"{Request.Scheme}://{Request.Host}{basePath}/api/Account/ResetPassword?email={dto.Email}&token={encoded}";

            //await _emailService.SendEmail(new Mailrequest
            //{
            //    Email = dto.Email,
            //    Subject = "Reset Password",
            //    Emailbody = $"<p>Reset by clicking <a href='{link}'>here</a>.</p>"
            //});


            // Generate 6-digit OTP
            string otp = new Random().Next(100000, 999999).ToString();

            // Store OTP in memory with 10-minute expiration
            _memoryCache.Set($"OTP_{user.UserName}", otp, TimeSpan.FromMinutes(10));

            var emailBody =  ApplicationTemplateBuilder.BuildOtpEmailTemplate(user.FirstName,user.UserName, otp);
            var mailRequest = new Mailrequest
            {
                Email = user.Email,
                Subject = "Your OTP for Password Reset - LHS ",
                Emailbody = emailBody
            };      
            await _emailService.SendEmail(mailRequest);

            return Ok(new { result = "pass", message = "Password reset link sent." });
        }

        //[HttpPost("ResetPassword")]
        //public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDto dto)
        //{
        //    if (dto.NewPassword != dto.ConfirmPassword)
        //        return BadRequest("Passwords don't match.");

        //    var user = await _userManager.FindByEmailAsync(dto.Email);
        //    if (user == null) return BadRequest("User not found.");

        //    var decoded = HttpUtility.UrlDecode(dto.Token);
        //    var result = await _userManager.ResetPasswordAsync(user, decoded, dto.NewPassword);
        //    return result.Succeeded ? Ok("Password has been reset.") : BadRequest(result.Errors);
        //}

        [HttpPost("send-otp")]
        public async Task<IActionResult> SendOtp([FromBody] string username)
        {
            var user = await _userManager.FindByNameAsync(username);
            if (user == null)
                return BadRequest(new { message = "User not found" });

            // Generate 6-digit OTP
            string otp = new Random().Next(100000, 999999).ToString();

            // Store OTP in memory with 10-minute expiration
            _memoryCache.Set($"OTP_{user.UserName}", otp, TimeSpan.FromMinutes(10));

            var emailBody = ApplicationTemplateBuilder.BuildOtpEmailTemplate(user.FirstName,user.UserName, otp);
            var mailRequest = new Mailrequest
            {
                Email = user.Email,
                Subject = "Your OTP for Password Reset - LHS ",
                Emailbody = emailBody
            };

            // Send OTP using your Mailrequest email service
            //var mailRequest = new Mailrequest
            //{
            //    Email = user.Email,
            //    Subject = "Reset Password OTP",
            //    Emailbody = $"<p>Your OTP code is: <strong>{otp}</strong></p><p>This OTP is valid for 10 minutes.</p>"
            //};
            await _emailService.SendEmail(mailRequest);
            return Ok(new { message = "OTP sent to registered email." });
        }


        [HttpPost("ResetPassword")]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDto model)
        {
            var user = await _userManager.FindByNameAsync(model.Username);
            if (user == null)
                return BadRequest(new { result = "fail", message = "Invalid username" });

            //if (model.NewPassword != model.ConfirmPassword)
            //    return BadRequest("Passwords don't match.");

            // Validate OTP
            if (!_memoryCache.TryGetValue($"OTP_{user.UserName}", out string? storedOtp) || storedOtp != model.Otp)
            {
                return BadRequest(new { result = "fail", message = "Invalid or expired OTP" });
            }

            var passwordValid = await _userManager.CheckPasswordAsync(user, model.OldPassword);
            if (!passwordValid)
            {
                return BadRequest(new { result = "fail", message = "Old password is incorrect" });
            }

            var result = await _userManager.ChangePasswordAsync(user, model.OldPassword, model.NewPassword);
            if (!result.Succeeded)
            {
                return BadRequest(new { result = "fail", message = string.Join(", ", result.Errors.Select(e => e.Description)) });
            }

            // Remove OTP from cache
            _memoryCache.Remove($"OTP_{user.UserName}");

            return Ok(new { result = "pass", message = "Password successfully changed" });
        }


        [HttpPost("UpdateForgotPassword")]
        public async Task<IActionResult> UpdateForgotPassword([FromBody] UpdatePasswordDto model)
        {
            //var user = await _userManager.FindByNameAsync(model.Username);

            var user = await _userManager.FindByEmailAsync(model.Username);
            if (user == null)
                return BadRequest(new { result = "fail", message = "Invalid Email Id" });

            //if (model.NewPassword != model.ConfirmPassword)
            //    return BadRequest("Passwords don't match.");

            // Validate OTP
            if (!_memoryCache.TryGetValue($"OTP_{user.UserName}", out string? storedOtp) || storedOtp != model.Otp)
            {
                return BadRequest(new { result = "fail", message = "Invalid or expired OTP" });
            }
        
            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            //var encoded = HttpUtility.UrlEncode(token);

            var result = await _userManager.ResetPasswordAsync(user, token, model.NewPassword);
            if (!result.Succeeded)
            {
                return BadRequest(new { result = "fail", message = string.Join(", ", result.Errors.Select(e => e.Description)) });
            }

            // Remove OTP from cache
            _memoryCache.Remove($"OTP_{user.UserName}");

            return Ok(new { result = "pass", message = "Password successfully changed" });
        }

        #region Private Methods

        #region Email trigger
        [HttpPost("send")]
        public async Task<IActionResult> SendEmail([FromBody] EmailRequest request)
        {
            try
            {
                if (string.IsNullOrEmpty(request.Name) || string.IsNullOrEmpty(request.Email) ||
                    string.IsNullOrEmpty(request.Subject) || string.IsNullOrEmpty(request.Message))
                {
                    return BadRequest(new { message = "Invalid request data" });
                }


                await _emailService.SendEmail(new Mailrequest
                {
                    Email = "support@lhsindia.com",
                    Subject = "LHS-Web-Portal || "+ request.Subject, 
                    Emailbody = $@"
                        <html>
                        <head>
                            <style>
                                body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
                                .container {{ padding: 20px; background-color: #f9f9f9; border-radius: 6px; border: 1px solid #ddd; }}
                                h2 {{ color: #0056b3; }}
                                p {{ margin: 10px 0; }}
                                .footer {{ font-size: 0.9em; color: #888; margin-top: 20px; }}
                            </style>
                        </head>
                        <body>
                            <div class='container'>
                                <h2>📧 New Contact Form Submission from LHS website</h2>
                                <p><strong>Name:</strong> {request.Name}</p>
                                <p><strong>Email:</strong> {request.Email}</p>
                                <p><strong>Subject:</strong> {request.Subject}</p>
                                <p><strong>Message:</strong></p>
                                <p>{request.Message.Replace("\n", "<br/>")}</p>

                                <div class='footer'>
                                    <p>This message was sent from the LHS Contact Form System.</p>
                                </div>
                            </div>
                        </body>
                        </html>"
                });


                return Ok(new { message = "Mail send succesfully." });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = "Failed to send email", error = ex.Message, stackTrace = ex.StackTrace });
            }
        }
        #endregion

        #region Application form from website


        //[HttpPost("SendApplication")]
        //[Consumes("multipart/form-data")]
        //public async Task<IActionResult> SendApplication([FromForm] JobApplicationDto dto)
        //{
        //    if (dto.CvFile == null || dto.CvFile.Length == 0)
        //        return BadRequest("CV file is required.");

        //    // Prepare directory path inside wwwroot/CareerResumes
        //    var rootPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "CareerResumes");
        //    Directory.CreateDirectory(rootPath); // Create folder if not exists

        //    // Format file names using student name + timestamp
        //    var studentName = dto.FullName?.Trim().Replace(" ", "_") ?? "Unknown";
        //    var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");

        //    // Safe CV file name
        //    var originalCvFileName = Path.GetFileName(dto.CvFile.FileName);
        //    var cvFileName = $"{studentName}_{timestamp}_{originalCvFileName}";
        //    var cvFullPath = Path.Combine(rootPath, cvFileName);

        //    // Save CV file
        //    using (var stream = new FileStream(cvFullPath, FileMode.Create))
        //    {
        //        await dto.CvFile.CopyToAsync(stream);
        //    }

        //    // Prepare content for the details text file
        //    var detailsContent = $@"Full Name: {dto.FullName}
        //                            Email: {dto.Email}
        //                            Phone: {dto.Phone}
        //                            Address: {dto.Address}
        //                            Position Applied For: {dto.Position}
        //                            Cover Letter:
        //                            {dto.CoverLetter ?? "N/A"}
        //                            CV File Name: {cvFileName}
        //                            Submitted On: {DateTime.Now:yyyy-MM-dd HH:mm:ss}";

        //    // Save text file with details
        //    var detailsFileName = $"{studentName}_{timestamp}_ApplicationDetails.txt";
        //    var detailsFullPath = Path.Combine(rootPath, detailsFileName);
        //    await System.IO.File.WriteAllTextAsync(detailsFullPath, detailsContent);

        //    // ==== SEND EMAILS ====

        //    // 1. Candidate Confirmation Email (to candidate)
        //    var candidateEmailBody = ApplicationTemplateBuilder.BuildCandidateConfirmationEmail(dto.FullName, dto.Position, "");
        //    await _emailService.SendEmailWithAttchments(new Mailrequest
        //    {
        //        Email = dto.Email,
        //        Subject = "Your Resume Has Been Submitted Successfully - LHS",
        //        Emailbody = candidateEmailBody,              
        //    });

        //    // 2. Admin Notification Email (to admin), attach CV file
        //    var adminEmailBody = ApplicationTemplateBuilder.BuildAdminNotificationEmail(
        //        dto.FullName, dto.Email, dto.Phone, dto.Address, dto.Position, dto.CoverLetter, "");

        //    await _emailService.SendEmailWithAttchments(new Mailrequest
        //    {
        //        Email = "admin@lhsindia.com",  // <-- Replace with your admin email
        //        Subject = $"New Job Application: {dto.FullName} for {dto.Position}",
        //        Emailbody = adminEmailBody,
        //        IsHtml = true,
        //        Attachments = new List<Attachment>
        //        {
        //            new Attachment(cvFullPath)
        //        }
        //    });

        //    return Ok(new { message = "Application received." });
        //}


        [HttpPost("SendApplication")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> SendApplication([FromForm] JobApplicationDto dto)
        {
            if (dto.CvFile == null || dto.CvFile.Length == 0)
                return BadRequest("CV file is required.");

            // Prepare directory path
            var rootPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "CareerResumes");
            Directory.CreateDirectory(rootPath);

            var studentName = dto.FullName?.Trim().Replace(" ", "_") ?? "Unknown";
            var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");

            var originalCvFileName = Path.GetFileName(dto.CvFile.FileName);
            var cvFileName = $"{studentName}_{timestamp}_{originalCvFileName}";
            var cvFullPath = Path.Combine(rootPath, cvFileName);

            // Save the CV file to disk
            using (var stream = new FileStream(cvFullPath, FileMode.Create))
            {
                await dto.CvFile.CopyToAsync(stream);
            }

            // Read file as byte[] for email attachment
            byte[] cvBytes = await System.IO.File.ReadAllBytesAsync(cvFullPath);

            // Build application details content
            //var detailsContent = $@"Full Name: {dto.FullName}
            //                        Email: {dto.Email}
            //                        Phone: {dto.Phone}
            //                        Address: {dto.Address}
            //                        Position Applied For: {dto.Position}
            //                        Cover Letter:
            //                        {dto.CoverLetter ?? "N/A"}
            //                        CV File Name: {cvFileName}
            //                        Submitted On: {DateTime.Now:yyyy-MM-dd HH:mm:ss}";

            // Save details text file
            //var detailsFileName = $"{studentName}_{timestamp}_ApplicationDetails.txt";
            //var detailsFullPath = Path.Combine(rootPath, detailsFileName);
            //await System.IO.File.WriteAllTextAsync(detailsFullPath, detailsContent);

            //// Optionally read details file into byte[] too
            //byte[] detailsBytes = await System.IO.File.ReadAllBytesAsync(detailsFullPath);

            // ==== SEND EMAILS ====

            // 1. Email to candidate (no attachment)
            var candidateEmailBody = ApplicationTemplateBuilder.BuildCandidateConfirmationEmail(dto.FullName, dto.Position, "");
            await _emailService.SendEmailWithAttchments(new Mailrequest
            {
                Email = dto.Email,
                Subject = "LHS - Resume Has Been Submitted Successfully",
                Emailbody = candidateEmailBody,
                Attachments = new List<(string, byte[])>{
                    (cvFileName, cvBytes),
                    //(detailsFileName, detailsBytes)
                }
            });

            // 2. Email to admin with attachments (CV + details file)
            var adminEmailBody = ApplicationTemplateBuilder.BuildAdminNotificationEmail(
                dto.FullName, dto.Email, dto.Phone, dto.Address, dto.Position, dto.CoverLetter, "");

            await _emailService.SendEmailWithAttchments(new Mailrequest
            {
                Email = "hr@lhsindia.com",
                Subject = $"New Job Application: {dto.FullName} for {dto.Position}",
                Emailbody = adminEmailBody,                
                Attachments = new List<(string, byte[])>
                {
                    (cvFileName, cvBytes),
                    //(detailsFileName, detailsBytes)
                }
            });

            return Ok(new { message = "Application received." });
        }



        #endregion
        private async Task<UserDto> CreateApplicationUserDto(ApplicationUser applicationUser)
        {
            var roles = await _userManager.GetRolesAsync(applicationUser);
            return new UserDto
            {
                FirstName = applicationUser.FirstName,
                LastName = applicationUser.LastName,
                UserName = applicationUser.UserName,
                EmpCode = applicationUser.EmpCode,
                Token = await _jwtService.CreateJWT(applicationUser, _userManager),
                Roles = roles.ToList(),
            };
        }
        private string GenerateDummyPassword(int length = 16)
        {
            if (length < 4)
                throw new ArgumentException("Password length must be at least 4 to include all required character types.");

            const string upper = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
            const string lower = "abcdefghijklmnopqrstuvwxyz";
            const string digits = "0123456789";
            const string special = "!@#$%^&*()?_-";
            const string allChars = upper + lower + digits + special;

            var random = new Random();
            var chars = new List<char>
                {
                    upper[random.Next(upper.Length)],      // Ensure at least one uppercase
                    lower[random.Next(lower.Length)],      // Ensure at least one lowercase
                    digits[random.Next(digits.Length)],    // Ensure at least one digit
                    special[random.Next(special.Length)]   // Ensure at least one special character
                };

            // Fill the rest of the characters
            for (int i = chars.Count; i < length; i++)
            {
                chars.Add(allChars[random.Next(allChars.Length)]);
            }

            // Shuffle the characters to make the position random
            return new string(chars.OrderBy(_ => random.Next()).ToArray());
        }
        #endregion
    }
}
