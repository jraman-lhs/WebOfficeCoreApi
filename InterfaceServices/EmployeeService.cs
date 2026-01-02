using DocumentFormat.OpenXml.InkML;
using iTextSharp.xmp.impl;
using LHS_WEB_API.Data;
using LHS_WEB_API.Helper.EmailTemplates;
using LHS_WEB_API.Helper.PdfTempltes.Templates;
using LHS_WEB_API.Interface;
using LHS_WEB_API.Models.ViewModel;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Org.BouncyCastle.Ocsp;
using System;
using System.Globalization;
using System.Linq.Expressions;
using System.Reflection;
using System.Reflection.Emit;
using System.Text;
using static LHS_WEB_API.Models.TableModel.TableModel;
using static LHS_WEB_API.Models.ViewModel.ViewModel;
using static System.Net.Mime.MediaTypeNames;

namespace LHS_WEB_API.InterfaceServices
{
    public class EmployeeService : IEmployeeService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<EmployeeService> _logger;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IWebHostEnvironment _env;
        private readonly ICurrentUserService _appUserService;
        private readonly IEmailService _emailService;
        private readonly IConfiguration _configuration;
        private readonly PdfService _pdfService;
        public EmployeeService(ApplicationDbContext context,
                                   ILogger<EmployeeService> logger,
                                   UserManager<ApplicationUser> userManager,
                                   RoleManager<IdentityRole> roleManager,
                                   IHttpContextAccessor httpContextAccessor,
                                   IWebHostEnvironment env,
                                   ICurrentUserService appUserService,
                                   IEmailService emailService,
                                   IConfiguration configuration,
                                   PdfService pdfService)
        {
            _context = context;
            _logger = logger;
            _userManager = userManager;
            _roleManager = roleManager;
            _httpContextAccessor = httpContextAccessor;
            _env = env;
            _appUserService = appUserService;
            _emailService = emailService;
            _configuration = configuration;
            _pdfService = pdfService;
        }

        private const double OfficeLatitude = 22.8084883; // Kadma office latitude
        private const double OfficeLongitude = 86.1599529; // Kadma office longitude
        private const double MaxDistanceKm = 0.1; // Max allowed distance in km (e.g., 0.1km)

        public async Task<(IEnumerable<Employee> Items, int TotalCount)> GetFilteredAsync(EmployeeQueryParameters query)
        {
            var data = _context.Employees.Where(w => w.IsActive == true).AsQueryable();

            // Filtering logic
            if (query.Filters != null && query.Filters.Any())
            {
                var parameter = Expression.Parameter(typeof(Employee), "e");
                Expression? predicate = null;

                foreach (var filter in query.Filters)
                {
                    var propertyName = filter.Key;
                    var filterValue = filter.Value;

                    if (string.IsNullOrWhiteSpace(filterValue))
                        continue;

                    var propertyInfo = typeof(Employee).GetProperty(
                        propertyName,
                        BindingFlags.IgnoreCase | BindingFlags.Public | BindingFlags.Instance);

                    if (propertyInfo == null)
                        continue;

                    var propertyType = propertyInfo.PropertyType;
                    var propertyAccess = Expression.Property(parameter, propertyInfo);
                    Expression? filterExpression = null;

                    if (propertyType == typeof(string))
                    {
                        var efFunctions = Expression.Property(null, typeof(EF).GetProperty(nameof(EF.Functions))!);
                        var likeMethod = typeof(DbFunctionsExtensions).GetMethod(
                            nameof(DbFunctionsExtensions.Like),
                            new[] { typeof(DbFunctions), typeof(string), typeof(string) })!;

                        var pattern = Expression.Constant($"%{filterValue}%");

                        filterExpression = Expression.Call(
                            likeMethod,
                            efFunctions,
                            propertyAccess,
                            pattern);
                    }
                    else if (propertyType == typeof(int) || propertyType == typeof(int?))
                    {
                        if (int.TryParse(filterValue, out var intValue))
                        {
                            var constant = Expression.Constant(intValue, propertyType);
                            filterExpression = Expression.Equal(propertyAccess, constant);
                        }
                    }
                    else if (propertyType == typeof(DateTime) || propertyType == typeof(DateTime?))
                    {
                        if (DateTime.TryParse(filterValue, out var dateValue))
                        {
                            var constant = Expression.Constant(dateValue, propertyType);
                            filterExpression = Expression.Equal(propertyAccess, constant);
                        }
                    }
                    else if (propertyType == typeof(bool) || propertyType == typeof(bool?))
                    {
                        if (bool.TryParse(filterValue, out var boolValue))
                        {
                            var constant = Expression.Constant(boolValue, propertyType);
                            filterExpression = Expression.Equal(propertyAccess, constant);
                        }
                    }

                    if (filterExpression != null)
                    {
                        predicate = predicate == null
                            ? filterExpression
                            : Expression.AndAlso(predicate, filterExpression);
                    }
                }

                if (predicate != null)
                {
                    var lambda = Expression.Lambda<Func<Employee, bool>>(predicate, parameter);
                    data = data.Where(lambda);
                }
            }

            // Sorting logic
            if (!string.IsNullOrWhiteSpace(query.SortField))
            {
                var propertyInfo = typeof(Employee).GetProperty(
                    query.SortField,
                    BindingFlags.IgnoreCase | BindingFlags.Public | BindingFlags.Instance);

                if (propertyInfo != null)
                {
                    var propertyType = propertyInfo.PropertyType;

                    var parameter = Expression.Parameter(typeof(Employee), "e");
                    var propertyAccess = Expression.Property(parameter, propertyInfo);
                    var lambda = Expression.Lambda(propertyAccess, parameter);

                    string methodName = query.SortDirection?.ToLower() == "desc"
                        ? nameof(Queryable.OrderByDescending)
                        : nameof(Queryable.OrderBy);

                    var method = typeof(Queryable).GetMethods()
                        .Where(m => m.Name == methodName && m.GetParameters().Length == 2)
                        .Single()
                        .MakeGenericMethod(typeof(Employee), propertyType);

                    data = (IQueryable<Employee>)method.Invoke(null, new object[] { data, lambda })!;
                }
            }

            // Count and Pagination
            var totalCount = await data.CountAsync();

            var items = await data
                .Skip(query.Page * query.PageSize)
                .Take(query.PageSize)
                .ToListAsync();

            return (items, totalCount);
        }

        public class BadRequestException : Exception
        {
            public BadRequestException(string message) : base(message) { }
        }

        public async Task<Employee> GetByIdAsync(int id)
        {
            return await _context.Employees.FindAsync(id);
        }
        public static EmployeeDTO ToDto(Employee employee)
        {
            var employeeBanksDto = employee.EmployeeBanks?
                .Where(b => b.IsActive == true)
                .Select(b => new EmployeeBankDTO
                {
                    AccountNumber = b.ACNo,
                    BankName = b.Bank,
                    Branch = b.Branch,
                    IFSC = b.IFSC,
                    IsPrimary = false, // Add your logic here
                    IsActive = b.IsActive ?? true
                }).ToList();

            return new EmployeeDTO
            {
                Id = employee.Id,
                SalMasterId = employee.SalMasterId,
                EmpCode = employee.EmpCode,
                EmpName = employee.EmpName,
                Gender = employee.Gender,
                DOB = employee.DOB.ToString(),
                Mobile_No = employee.Mobile_No,
                Email = employee.Email,
                DOJ = employee.DOJ.ToString(),
                Qualification = employee.Qualification,
                Designation = employee.Designation,
                PANNo = employee.PAN,
                AadhaarNo = employee.AadhaarNo,
                PFInd = employee.PFInd ?? false,
                PFNo = employee.PFNo,
                UAN = employee.UAN,
                ESIInd = employee.ESIInd ?? false,
                ESINo = employee.ESINo,
                LeaveInd = employee.LeaveInd ?? false,
                BonusInd = employee.BonusInd ?? false,
                GrossSalary = employee.GrossSalary,
                ClientId = employee.ClientId,
                CompanyId = employee.CompanyId,
                DeptId = employee.DeptId,
                Dept = employee.Dept,
                FathersName = employee.FathersName,
                Com_perc_type = employee.Com_perc_type,
                Com_perc = employee.Com_perc ?? 0,
                Head = employee.Head,
                BloodGroup = employee.BloodGroup,
                CreatedBy = employee.CreatedBy,
                CreatedDate = employee.CreatedDate,
                UpdatedBy = employee.UpdatedBy,
                UpdatedDate = employee.UpdatedDate,
                IsActive = employee.IsActive,
                EmployeeType = employee.EmployeeType,
                PermanentAddress = employee.PermanentAddress,
                LocalAddress = employee.LocalAddress,

                EmployeeBanks = employeeBanksDto,
                IsProfileApproved = employee.IsProfileApproved ?? false,
                IsProfileCompleted = employee.IsProfileCompleted ?? false,

                IsLeaveApplicable = employee.IsLeaveApplicable ?? false,
                IsPLApplicable = employee.IsPLApplicable ?? false,
                IsCLApplicable = employee.IsCLApplicable ?? false,
                IsFLApplicable = employee.IsFLApplicable ?? false,
                IsInsuranceApplicable = employee.IsInsuranceApplicable ?? false,

                InsuranceNo = employee.InsuranceNo,
                CTCAmount = Math.Round((decimal)(employee.GrossSalary == null ? 0 : employee.GrossSalary)  * 12, 2),

                IsProTaxDeductionApplied = employee.IsProTaxDeductionApplied ?? false

                // Serialize only DTO to avoid cycles:
                //EmployeeBanksJson = employeeBanksDto != null
                //    ? System.Text.Json.JsonSerializer.Serialize(employeeBanksDto)
                //    : null
            };
        }

        public async Task<EmployeeDTO> GetEmployeeByUserName(string userName)
        {
            //var user = await _userManager.FindByNameAsync(userName);
            //if (user == null || string.IsNullOrWhiteSpace(user.EmpCode))
            //throw new BadRequestException("User or associated employee or Employee Code not found");

            //userName and EmpCode is same
            var id = await _context.Employees.Where(e => e.EmpCode == userName).Select(e => e.Id).FirstOrDefaultAsync();
            if (id == 0)
                throw new BadRequestException("Employee not found for the given user");

            var employee = await _context.Employees
                .Include(e => e.EmployeeBanks)
                .Include(e => e.EmployeeDocuments)
                .FirstOrDefaultAsync(e => e.EmpCode.Trim() == userName.Trim());

            var dto = ToDto(employee);
            dto.ImagePath = employee.ImagePath;
            dto.ResumePath = employee.ResumePath;
            dto.AadhaarPath = employee.AadhaarPath;
            dto.PanPath = employee.PanPath;
            dto.HigherQualificationDocPath = employee.HigherQualificationDocPath;
            dto.PoliceVerificationPath = employee.PoliceVerificationDocPath;
            dto.PassportPath = employee.PassportDocPath;

            dto.BankPassbookDocPath = employee.EmployeeBanks.Select(d => d.BankPassbookDocDocPath).FirstOrDefault();

            dto.OtherDocPaths = employee.EmployeeDocuments.Select(d => d.FilePath).ToList();

            dto.EmployeeAuthDocs = employee.EmployeeDocuments.Join(_context.DocumentMaster ,ED => ED.DocumentMasterId ,DM => DM.Id, (ED,DM) => new { ED, DM })
                .Where(w => w.ED.IsActive == true && w.ED.EmployeeId == employee.Id && w.ED.IsVisible == true && w.DM.HasExpiry == false)
                .Select(d => new EmployeeAuthDocDTO()
                                    {
                                     Name = d.DM.DocDesc,
                                     DocPath = d.ED.FilePath
                                    }).ToList();

            if (employee == null)
                throw new BadRequestException("Employee not found for the given user");

            return dto;
        }




        public async Task<List<EmployeeWODS>> GetEmployeeWODUserName(string userName)
        {
            var id = await _context.Employees.Where(e => e.EmpCode == userName).Select(e => e.Id).FirstOrDefaultAsync();
            if (id == 0)
                throw new BadRequestException("Employee not found for the given user");

            var employeeWods = await _context.EmployeeWODMasters.Join(_context.Employees, WOD => WOD.EmpId, E => E.Id, (WOD, E) => new { WOD, E })
                .Where(w => w.WOD.IsActive == true && w.E.Id == id && w.E.EmpCode == userName)
                .Select(s => new EmployeeWODS()
                {
                    EmpId = s.E.Id,
                    EmpCode = s.E.EmpCode,
                    WODName = s.WOD.WODName,
                    WODNo = s.WOD.WODNo
                }).ToListAsync();

            if (employeeWods == null)
                throw new BadRequestException("Employee not found for the given user");

            return employeeWods;
        }


        public async Task<Employee> AddWithAttachmentsAsync(
                                                Employee employee,
                                                IFormFile? image,
                                                IFormFile? resume,
                                                IFormFile? aadhaar,
                                                IFormFile? pan,
                                                IFormFile? higherQualificationDoc,
                                                IFormFile? policeVerification,
                                                IFormFile? passport,
                                                IFormFile? bankPassbookDoc,
                                                List<IFormFile>? otherDocs)
        {
            try
            {
                var user = await _appUserService.GetUserAsync();
                var existingUser = await _userManager.FindByEmailAsync(employee.Email);
                if (existingUser != null)
                    throw new Exception($"An existing account is using {employee.Email}, please try another.");

                var newEmployeeCode = await GenerateNextEmployeeCodeAsync();
                employee.EmpCode = newEmployeeCode;
                employee.IsActive = true;
                employee.CreatedBy = user.Id;
                employee.CreatedDate = DateTime.Now;
                employee.IsProfileApproved = false;
                employee.IsProfileApproved = false;

                employee.IsLeaveApplicable = false;
                employee.IsPLApplicable = false;
                employee.IsCLApplicable = false;
                employee.IsFLApplicable = false;
                employee.IsInsuranceApplicable = false;

                employee.IsProTaxDeductionApplied = true;

                employee.CTCAmount = Math.Round((decimal)employee.GrossSalary * 12, 2);

                _context.Employees.Add(employee);
                await _context.SaveChangesAsync(); // Save to get Employee Id

                // Create ASP.NET Identity user
                var userToAdd = new ApplicationUser
                {
                    FirstName = employee.EmpName,
                    LastName = "",
                    //UserName = employee.Email,
                    UserName = newEmployeeCode,
                    Email = employee.Email,
                    EmailConfirmed = false,
                    IsActive = true,
                    EmpCode = newEmployeeCode,
                    CreatedAt = DateTime.Now,
                    CreatedBy = user.Id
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

                //var confirmationLink = $"{_httpContextAccessor.HttpContext?.Request.Scheme}://" +
                //                       $"{_httpContextAccessor.HttpContext?.Request.Host}" +
                //                       $"/api/Account/ConfirmEmail?email={userToAdd.Email}&token={encodedToken}";


                var request = _httpContextAccessor.HttpContext?.Request;

                if (request == null)
                    throw new InvalidOperationException("Unable to determine request context.");

                string basePath = _configuration["AppSettings:BasePath"];
                // Build base URL from current request
                string baseUrl = $"{request.Scheme}://{request.Host}{basePath}";

                // Build URLs
                string confirmationLink = $"{baseUrl}/api/Account/ConfirmEmail?email={userToAdd.Email}&token={encodedToken}";
                string siteUrl = baseUrl;
                string logoUrl = $"{baseUrl}/assets/logo.png";
                string bannerUrl = $"{baseUrl}/assets/welcome-banner.jpeg";

                // Generate email body
                var emailBody = EmailTemplateBuilder.BuildEmployeeAccountCreationEmail(
                    userToAdd.FirstName + userToAdd.LastName,
                    userToAdd.UserName,
                    dummyPassword,
                    confirmationLink,
                    siteUrl,
                    logoUrl,
                    bannerUrl
                );

                var mailRequest = new Mailrequest
                {
                    Email = userToAdd.Email,
                    Subject = "Confirm your employee account",
                    Emailbody = emailBody
                };

                await _emailService.SendEmail(mailRequest);

                // Save attachments newmodel.EmpCode?.Trim()

                // ⬇️ File saving modified to use EmpCode as folder and naming convention
                var webRoot = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
                var empCodeFolder = Path.Combine(webRoot, "employee-attachments", employee.EmpCode?.Trim());

                if (!Directory.Exists(empCodeFolder))
                {
                    Directory.CreateDirectory(empCodeFolder);
                    _logger.LogInformation("Created folder path: {Path}", empCodeFolder);
                }

                async Task<string?> SaveFileAsync(IFormFile? file, string prefix)
                {
                    if (file == null || file.Length == 0) return null;

                    var sanitizedFileName = Path.GetFileName(file.FileName).Replace(" ", "_");
                    var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");
                    var fileName = $"{employee.EmpCode.Replace(" ", "")?.Trim()}_{prefix}_{timestamp}_{sanitizedFileName}";
                    var filePath = Path.Combine(empCodeFolder, fileName);

                    using var stream = new FileStream(filePath, FileMode.Create);
                    await file.CopyToAsync(stream);

                    // Return relative path for saving in DB
                    return $"employee-attachments/{employee.EmpCode?.Trim()}/{fileName}".Replace("\\", "/");
                }

                employee.ImagePath = await SaveFileAsync(image, "image");
                employee.ResumePath = await SaveFileAsync(resume, "resume");
                employee.AadhaarPath = await SaveFileAsync(aadhaar, "aadhaar");
                employee.PanPath = await SaveFileAsync(pan, "pan");
                employee.HigherQualificationDocPath = await SaveFileAsync(higherQualificationDoc, "higherQualificationDoc");

                employee.PoliceVerificationDocPath = await SaveFileAsync(policeVerification, "policeVerificationDoc");
                employee.PassportDocPath = await SaveFileAsync(passport, "passportDoc");

                //BankPassbookDocPath
                //employee.EmployeeBanks.BankPassbookDocPath = await SaveFileAsync(bankPassbookDoc, "bankPassbookDoc");


                if (otherDocs != null && otherDocs.Any())
                {
                    employee.EmployeeDocuments = new List<EmployeeDocument>();

                    foreach (var doc in otherDocs)
                    {
                        try
                        {
                            var path = await SaveFileAsync(doc, "doc");
                            if (path != null)
                            {
                                employee.EmployeeDocuments.Add(new EmployeeDocument
                                {
                                    FileName = Path.GetFileName(path),
                                    FilePath = path,
                                    EmployeeId = employee.Id,
                                    EmpCode = employee.EmpCode,
                                    IsActive = true,
                                    CreatedBy = user.Id,
                                    CreatedDate = DateTime.Now,
                                    IsVisible = true,
                                });
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "Skipping file {FileName} due to error", doc.FileName);
                        }
                    }
                }

                await _context.SaveChangesAsync();
                return employee;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to add employee with attachments");
                throw; // Let the controller handle the exception and convert it to HTTP error
            }
        }


        //for updateing/uploading attchement by employee after profile creation by admin.
        public async Task<ApiResult<string>> UploadAttachemnt(EmpUploadAttchmentDTO model)
        {
            ApiResult<string> result = new ApiResult<string> { Data = null, IsSuccessful = false };
            if (model == null)
            {
                result.Message = "No data found to save .Plese try again.";
                return (result);
            }
            if (model != null)
            {
                var employee = await _context.Employees.Where(w => w.EmpCode == model.EmpCode && w.IsActive == true).FirstOrDefaultAsync();
                if (employee == null)
                {
                    result.Message = $"Employee code '{model.EmpCode}' was not found or the employee is inactive. Please contact the administrator.";
                    return (result);
                }
                var user = await _appUserService.GetUserAsync();
                // ⬇️ File saving modified to use EmpCode as folder and naming convention
                var webRoot = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
                var empCodeFolder = Path.Combine(webRoot, "employee-attachments", model.EmpCode?.Trim());

                if (!Directory.Exists(empCodeFolder))
                {
                    Directory.CreateDirectory(empCodeFolder);
                    _logger.LogInformation("Created folder path: {Path}", empCodeFolder);
                }

                async Task<string?> SaveFileAsync(IFormFile? file, string prefix)
                {
                    try
                    {
                        if (file == null || file.Length == 0) return null;

                        var sanitizedFileName = Path.GetFileName(file.FileName).Replace(" ", "_");
                        var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");
                        var fileName = $"{model.EmpCode.Replace(" ", "")?.Trim()}_{prefix}_{timestamp}_{sanitizedFileName}";
                        var filePath = Path.Combine(empCodeFolder, fileName);

                        using var stream = new FileStream(filePath, FileMode.Create);
                        await file.CopyToAsync(stream);

                        return $"employee-attachments/{employee.EmpCode?.Trim()}/{fileName}".Replace("\\", "/");
                    }
                    catch (Exception e)
                    {
                        _logger.LogInformation("SaveFileAsync", e);
                    }
                    return null;
                }

                if (model.Image != null)
                {
                    employee.ImagePath = await SaveFileAsync(model.Image, "image");
                }
                if (model.Resume != null)
                {
                    employee.ResumePath = await SaveFileAsync(model.Resume, "resume");
                }
                if (model.Aadhaar != null)
                {
                    employee.AadhaarPath = await SaveFileAsync(model.Aadhaar, "aadhaar");
                }
                if (model.Pan != null)
                {
                    employee.PanPath = await SaveFileAsync(model.Pan, "pan");
                }
                if (model.HigherQualificationDoc != null)
                {
                    employee.HigherQualificationDocPath = await SaveFileAsync(model.HigherQualificationDoc, "higherQualificationDoc");
                }

                if (model.Passport != null)
                {
                    employee.PassportDocPath = await SaveFileAsync(model.Passport, "passportDoc");
                }

                if (model.PoliceVerification != null)
                {
                    employee.PoliceVerificationDocPath = await SaveFileAsync(model.PoliceVerification, "policeVerificationDoc");
                }

                //BankPassbookDocDocPath
                if (model.BankPassbookDoc != null)
                {
                    var employeeBank = await _context.EmployeeBanks
                        .Where(b => b.EmpId == employee.Id && b.EmpCode == employee.EmpCode && b.IsActive == true)
                        .FirstOrDefaultAsync();
                    employeeBank.BankPassbookDocDocPath = await SaveFileAsync(model.BankPassbookDoc, "bankPassbookDoc");
                }

                if (model.OtherDocs != null && model.OtherDocs.Any())
                {
                    employee.EmployeeDocuments = new List<EmployeeDocument>();

                    foreach (var doc in model.OtherDocs)
                    {
                        try
                        {
                            var path = await SaveFileAsync(doc, "doc");
                            if (path != null)
                            {
                                employee.EmployeeDocuments.Add(new EmployeeDocument
                                {
                                    FileName = Path.GetFileName(path),
                                    FilePath = path,
                                    EmployeeId = employee.Id,
                                    EmpCode = employee.EmpCode,
                                    IsActive = true,
                                    CreatedBy = user.Id,
                                    CreatedDate = DateTime.Now,
                                    IsVisible = true
                                });
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "Skipping file {FileName} due to error", doc.FileName);
                        }
                    }
                }

                //if (model.RenewalDocs != null && model.RenewalDocs.Any())
                //{
                //    employee.EmployeeDocuments = new List<EmployeeDocument>();

                //    foreach (var doc in model.RenewalDocs)
                //    {
                //        try
                //        {
                //            var docName = _context.DocumentMaster.Where(w => w.Id == doc.DocumentMasterId).Select(s => s.DocumentName).FirstOrDefault();
                //            var path = await SaveFileAsync(doc.Docs, docName);
                //            if (path != null)
                //            {
                //                employee.EmployeeDocuments.Add(new EmployeeDocument
                //                {
                //                    DocumentMasterId = doc.DocumentMasterId,
                //                    IssueDate = doc.IssueDate,
                //                    ExpiryDate = doc.ValidityTill,
                //                    FileName = Path.GetFileName(path),
                //                    FilePath = path,
                //                    EmployeeId = employee.Id,
                //                    EmpCode = employee.EmpCode,
                //                    IsActive = true,
                //                    CreatedBy = user.Id,
                //                    CreatedDate = DateTime.Now,
                //                    IsVisible = true,
                //                    DocumentNo = doc.DocumentNo
                //                });
                //            }
                //        }
                //        catch (Exception ex)
                //        {
                //            _logger.LogWarning(ex, "Skipping file {FileName} due to error", doc.Docs.FileName);
                //        }
                //    }
                //}

                if (model.RenewalDocs != null && model.RenewalDocs.Any())
                {
                    foreach (var doc in model.RenewalDocs)
                    {
                        try
                        {
                            var existingDoc = _context.EmployeeDocuments
                                .FirstOrDefault(x =>
                                    x.EmployeeId == employee.Id && x.EmpCode == employee.EmpCode &&
                                    x.DocumentMasterId == doc.DocumentMasterId);

                            if (existingDoc != null)
                            {
                                // 🔥 Delete physical file
                                if (!string.IsNullOrWhiteSpace(existingDoc.FilePath))
                                {
                                    var physicalPath = GetPhysicalFilePath(existingDoc.FilePath);

                                    if (System.IO.File.Exists(physicalPath))
                                    {
                                        System.IO.File.Delete(physicalPath);
                                       // _logger.LogInformation("Deleted file: {Path}", physicalPath);
                                    }
                                }

                                _context.EmployeeDocuments.Remove(existingDoc);
                                await _context.SaveChangesAsync();
                            }

                            // Save new file
                            var docName = _context.DocumentMaster
                                .Where(w => w.Id == doc.DocumentMasterId)
                                .Select(s => s.DocumentName)
                                .FirstOrDefault();

                            var path = await SaveFileAsync(doc.Docs, docName);

                            if (path != null)
                            {
                                _context.EmployeeDocuments.Add(new EmployeeDocument
                                {
                                    DocumentMasterId = doc.DocumentMasterId,
                                    IssueDate = doc.IssueDate,
                                    ExpiryDate = doc.ValidityTill,
                                    FileName = Path.GetFileName(path),
                                    FilePath = path, // relative path
                                    EmployeeId = employee.Id,
                                    EmpCode = employee.EmpCode,
                                    IsActive = true,
                                    CreatedBy = user.Id,
                                    CreatedDate = DateTime.Now,
                                    IsVisible = true,
                                    DocumentNo = doc.DocumentNo
                                });

                                await _context.SaveChangesAsync();
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex,
                                "Skipping document master {DocumentMasterId}",
                                doc.DocumentMasterId);
                        }
                    }
                }
            }

            var res = await _context.SaveChangesAsync();
            if (res > 0)
            {
                result.Message = $"Documents uploaded succesfully for emp:{model.EmpCode}.";
                result.IsSuccessful = true;
                result.Data = null;
            }
            else { result.Message = $"Unable to save documents uploaded for emp:{model.EmpCode}. Please try again."; }
            return result;

        }
        string GetPhysicalFilePath(string relativePath)
        {
            var webRoot = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");

            return Path.Combine(
                webRoot,
                relativePath.Replace("/", Path.DirectorySeparatorChar.ToString())
            );
        }



        public async Task<ApiResult<string>> RemoveRenewableEmployeeAttachemnt(EmpUploadAttchmentDTO model)
        {
            ApiResult<string> result = new ApiResult<string> { Data = null, IsSuccessful = false };
            if (model == null)
            {
                result.Message = "No data found to save .Plese try again.";
                return (result);
            }
            if (model != null)
            {
                var employee = await _context.Employees.Where(w => w.EmpCode == model.EmpCode && w.IsActive == true).FirstOrDefaultAsync();
                if (employee == null)
                {
                    result.Message = $"Employee code '{model.EmpCode}' was not found or the employee is inactive. Please contact the administrator.";
                    return (result);
                }
                var user = await _appUserService.GetUserAsync();
                // ⬇️ File saving modified to use EmpCode as folder and naming convention
                var webRoot = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
                var empCodeFolder = Path.Combine(webRoot, "employee-attachments", model.EmpCode?.Trim());

                if (!Directory.Exists(empCodeFolder))
                {
                    Directory.CreateDirectory(empCodeFolder);
                    _logger.LogInformation("Created folder path: {Path}", empCodeFolder);
                }
                
                if (model.RenewalDocs != null && model.RenewalDocs.Any())
                {
                    foreach (var doc in model.RenewalDocs)
                    {
                        try
                        {
                            var existingDoc = _context.EmployeeDocuments
                                .FirstOrDefault(x =>
                                    x.EmployeeId == employee.Id && x.EmpCode == employee.EmpCode &&
                                    x.DocumentMasterId == doc.DocumentMasterId);

                            if (existingDoc != null)
                            {
                                // 🔥 Delete physical file
                                if (!string.IsNullOrWhiteSpace(existingDoc.FilePath))
                                {
                                    var physicalPath = GetPhysicalFilePath(existingDoc.FilePath);

                                    if (System.IO.File.Exists(physicalPath))
                                    {
                                        System.IO.File.Delete(physicalPath);
                                        // _logger.LogInformation("Deleted file: {Path}", physicalPath);
                                    }
                                }

                                _context.EmployeeDocuments.Remove(existingDoc);
                               // await _context.SaveChangesAsync();
                            }                            
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex,
                                "Skipping document master {DocumentMasterId}",
                                doc.DocumentMasterId);
                        }
                    }
                }
            }

            var res = await _context.SaveChangesAsync();
            if (res > 0)
            {
                result.Message = $"Document removed succesfully for emp:{model.EmpCode}.";
                result.IsSuccessful = true;
                result.Data = null;
            }
            else { result.Message = $"Unable to remove documents uploaded for emp:{model.EmpCode}. Please try again."; }
            return result;

        }

        // Upload multiple profile images used for face recognition
        public async Task<ApiResult<string>> UploadProfileImages(EmpProfileImagesDTO model)
        {
            ApiResult<string> result = new ApiResult<string> { Data = null, IsSuccessful = false };

            if (model == null)
            {
                result.Message = "No data found to save. Please try again.";
                return result;
            }

            var employee = await _context.Employees
                .Where(w => w.EmpCode == model.EmpCode && w.IsActive == true)
                .FirstOrDefaultAsync();

            if (employee == null)
            {
                result.Message = $"Employee '{model.EmpCode}' not found or inactive.";
                return result;
            }

            var user = await _appUserService.GetUserAsync();

            // Root path of wwwroot
            var webRoot = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");

            // Create main emp folder -> wwwroot/employee-attachments/EMP001
            var empCodeFolder = Path.Combine(webRoot, "employee-attachments", employee.EmpCode);

            if (!Directory.Exists(empCodeFolder))
                Directory.CreateDirectory(empCodeFolder);

            // Create inner folder -> wwwroot/employee-attachments/EMP001/ProfileAttendanceImages
            var profileFolder = Path.Combine(empCodeFolder, "ProfileAttendanceImages");

            if (!Directory.Exists(profileFolder))
                Directory.CreateDirectory(profileFolder);

            // Helper method to save a file
            async Task<string?> SaveFileAsync(IFormFile file)
            {
                if (file == null || file.Length == 0) return null;

                var sanitizedFileName = Path.GetFileName(file.FileName).Replace(" ", "_");
                var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");
                var fileName = $"{employee.EmpCode}_profile_{timestamp}_{sanitizedFileName}";
                var filePath = Path.Combine(profileFolder, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }

                // Return relative web path for database
                return $"employee-attachments/{employee.EmpCode}/ProfileAttendanceImages/{fileName}".Replace("\\", "/");
            }

            // Save images
            if (model.ProfileImages != null && model.ProfileImages.Any())
            {
                employee.EmployeeDocuments ??= new List<EmployeeDocument>();

                foreach (var img in model.ProfileImages)
                {
                    try
                    {
                        var path = await SaveFileAsync(img);
                        if (path != null)
                        {
                            employee.EmployeeDocuments.Add(new EmployeeDocument
                            {
                                FileName = Path.GetFileName(path),
                                FilePath = path,
                                EmployeeId = employee.Id,
                                EmpCode = employee.EmpCode,
                                IsActive = true,
                                CreatedBy = user.Id,
                                CreatedDate = DateTime.Now,
                                IsVisible = true
                            });
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Error saving file {File}", img.FileName);
                    }
                }
            }

            // Save to database
            var save = await _context.SaveChangesAsync();
            if (save > 0)
            {
                result.IsSuccessful = true;
                result.Message = $"Images uploaded successfully for employee: {model.EmpCode}.";
            }
            else
            {
                result.Message = $"Unable to save images for employee: {model.EmpCode}. Please try again.";
            }

            return result;
        }





        public async Task<Employee> AddExistingEmployee(Employee employee)
        {
            try
            {
                var user = await _appUserService.GetUserAsync();
                var existingUser = await _userManager.FindByEmailAsync(employee.Email);
                if (existingUser != null)
                    throw new Exception($"An existing account is already registerd with Email Id {employee.Email}, please update Email Id and try again.");

                var EmpDetails = await _context.Employees
                                    .Where(e => e.EmpCode == employee.EmpCode && e.Email == employee.Email)
                                    .FirstOrDefaultAsync();
                if (EmpDetails == null)
                    throw new Exception($"An existing account with Emp Code {EmpDetails.EmpCode} not found, please try another.");

                if (EmpDetails.IsActive == false)
                    throw new Exception($"Employee with Name:{EmpDetails.EmpName} and Emp Code:{EmpDetails.EmpCode} is inactive,Please activate the Employee and try again.");

                EmpDetails.IsProfileApproved = false;
                EmpDetails.IsProfileApproved = false;


                EmpDetails.IsLeaveApplicable = false;
                EmpDetails.IsPLApplicable = false;
                EmpDetails.IsCLApplicable = false;
                EmpDetails.IsFLApplicable = false;
                EmpDetails.IsInsuranceApplicable = false;

                EmpDetails.IsProTaxDeductionApplied = true;
                // Create ASP.NET Identity user
                var userToAdd = new ApplicationUser
                {
                    FirstName = employee.EmpName,
                    LastName = "",
                    //UserName = employee.Email,
                    UserName = EmpDetails.EmpCode?.Replace(" ", "").Trim(),
                    Email = employee.Email,
                    EmailConfirmed = false,
                    IsActive = true,
                    EmpCode = EmpDetails.EmpCode,
                    CreatedAt = DateTime.Now,
                    CreatedBy = user.Id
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

                //var confirmationLink = $"{_httpContextAccessor.HttpContext?.Request.Scheme}://" +
                //                       $"{_httpContextAccessor.HttpContext?.Request.Host}" +
                //                       $"/api/Account/ConfirmEmail?email={userToAdd.Email}&token={encodedToken}";


                var request = _httpContextAccessor.HttpContext?.Request;

                if (request == null)
                    throw new InvalidOperationException("Unable to determine request context.");
                string basePath = _configuration["AppSettings:BasePath"];
                // Build base URL from current request
                string baseUrl = $"{request.Scheme}://{request.Host}{basePath}";

                // Build URLs
                string confirmationLink = $"{baseUrl}/api/Account/ConfirmEmail?email={userToAdd.Email}&token={encodedToken}";
                string siteUrl = baseUrl;
                string logoUrl = $"{baseUrl}/assets/logo.png";
                string bannerUrl = $"{baseUrl}/assets/welcome-banner.jpeg";

                // Generate email body
                var emailBody = EmailTemplateBuilder.BuildEmployeeAccountCreationEmail(
                    userToAdd.FirstName + userToAdd.LastName,
                    userToAdd.UserName,
                    dummyPassword,
                    confirmationLink,
                    siteUrl,
                    logoUrl,
                    bannerUrl
                );

                var mailRequest = new Mailrequest
                {
                    Email = userToAdd.Email,
                    Subject = "Confirm your employee account",
                    Emailbody = emailBody
                };

                await _emailService.SendEmail(mailRequest);
                await _context.SaveChangesAsync();
                return employee;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to add employee.Please try again !!");
                throw;
            }
        }


        private static readonly SemaphoreSlim _codeLock = new SemaphoreSlim(1, 1); // To prevent race condition

        public string GenerateDummyPassword(int length = 16)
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
        
        public async Task<string> GenerateNextEmployeeCodeAsync()
        {
            const string prefix = "LHS-";

            await _codeLock.WaitAsync(); // Prevent concurrent access
            try
            {
                // Get the most recent employee code that starts with the prefix
                var lastEmpCode = await _context.Employees
                    .Where(e => e.EmpCode != null && e.EmpCode.StartsWith(prefix))
                    .OrderByDescending(e => e.CreatedDate)
                    .Select(e => e.EmpCode)
                    .FirstOrDefaultAsync();

                int nextNumber = 1;

                if (!string.IsNullOrWhiteSpace(lastEmpCode))
                {
                    var numberPart = lastEmpCode.Substring(prefix.Length);

                    if (int.TryParse(numberPart, out int lastNumber) && lastNumber > 0)
                    {
                        nextNumber = lastNumber + 1;
                    }
                }

                // No padding — just prefix + number
                string newCode = $"{prefix}{nextNumber}";

                return newCode;
            }
            finally
            {
                _codeLock.Release();
            }
        }



        private void MapEmployeeUpdateFields(Employee existing, Employee updated)
        {
            if (updated.SalMasterId.HasValue)
                existing.SalMasterId = updated.SalMasterId;

            if (!string.IsNullOrWhiteSpace(updated.EmpCode))
                existing.EmpCode = updated.EmpCode;

            if (!string.IsNullOrWhiteSpace(updated.EmpName))
                existing.EmpName = updated.EmpName;

            if (!string.IsNullOrWhiteSpace(updated.Gender))
                existing.Gender = updated.Gender;

            if (updated.DOB.HasValue)
                existing.DOB = updated.DOB;

            if (!string.IsNullOrWhiteSpace(updated.Mobile_No))
                existing.Mobile_No = updated.Mobile_No;

            if (!string.IsNullOrWhiteSpace(updated.Email))
                existing.Email = updated.Email;

            if (updated.DOJ.HasValue)
                existing.DOJ = updated.DOJ;

            if (!string.IsNullOrWhiteSpace(updated.Qualification))
                existing.Qualification = updated.Qualification;

            if (!string.IsNullOrWhiteSpace(updated.Designation))
                existing.Designation = updated.Designation;

            if (!string.IsNullOrWhiteSpace(updated.PAN))
                existing.PAN = updated.PAN;

            if (!string.IsNullOrWhiteSpace(updated.AadhaarNo))
                existing.AadhaarNo = updated.AadhaarNo;

            if (updated.PFInd.HasValue)
                existing.PFInd = updated.PFInd;

            if (!string.IsNullOrWhiteSpace(updated.PFNo))
                existing.PFNo = updated.PFNo;

            if (!string.IsNullOrWhiteSpace(updated.UAN))
                existing.UAN = updated.UAN;

            if (updated.ESIInd.HasValue)
                existing.ESIInd = updated.ESIInd;

            if (!string.IsNullOrWhiteSpace(updated.ESINo))
                existing.ESINo = updated.ESINo;

            if (updated.LeaveInd.HasValue)
                existing.LeaveInd = updated.LeaveInd;

            if (updated.BonusInd.HasValue)
                existing.BonusInd = updated.BonusInd;

            if (updated.GrossSalary.HasValue)
                existing.GrossSalary = updated.GrossSalary;

            if (!string.IsNullOrWhiteSpace(updated.ClientId))
                existing.ClientId = updated.ClientId;

            if (!string.IsNullOrWhiteSpace(updated.CompanyId))
                existing.CompanyId = updated.CompanyId;

            if (updated.DeptId.HasValue)
                existing.DeptId = updated.DeptId;

            if (!string.IsNullOrWhiteSpace(updated.Dept))
                existing.Dept = updated.Dept;

            if (!string.IsNullOrWhiteSpace(updated.FathersName))
                existing.FathersName = updated.FathersName;

            if (!string.IsNullOrWhiteSpace(updated.Com_perc_type))
                existing.Com_perc_type = updated.Com_perc_type;

            if (updated.Com_perc.HasValue)
                existing.Com_perc = updated.Com_perc;

            if (!string.IsNullOrWhiteSpace(updated.Head))
                existing.Head = updated.Head;

            if (!string.IsNullOrWhiteSpace(updated.BloodGroup))
                existing.BloodGroup = updated.BloodGroup;


            if (!string.IsNullOrWhiteSpace(updated.PermanentAddress))
                existing.PermanentAddress = updated.PermanentAddress;

            if (!string.IsNullOrWhiteSpace(updated.LocalAddress))
                existing.LocalAddress = updated.LocalAddress;





            if (updated.IsInsuranceApplicable.HasValue)
                existing.IsInsuranceApplicable = updated.IsInsuranceApplicable;

            if (updated.IsLeaveApplicable.HasValue)
                existing.IsLeaveApplicable = updated.IsLeaveApplicable;

            if (updated.IsPLApplicable.HasValue)
                existing.IsPLApplicable = updated.IsPLApplicable;

            if (updated.IsCLApplicable.HasValue)
                existing.IsCLApplicable = updated.IsCLApplicable;

            if (updated.IsFLApplicable.HasValue)
                existing.IsFLApplicable = updated.IsFLApplicable;


            if (updated.IsProfileApproved.HasValue)
                existing.IsProfileApproved = updated.IsProfileApproved;

            if (updated.IsProfileCompleted.HasValue)
                existing.IsProfileCompleted = updated.IsProfileCompleted;


            if (updated.IsProTaxDeductionApplied.HasValue)
                existing.IsProTaxDeductionApplied = updated.IsProTaxDeductionApplied;

            if (updated.CTCAmount.HasValue)
                existing.CTCAmount = Math.Round((decimal)updated.GrossSalary * 12, 2); ;
        }

        public async Task<Employee> UpdateAsync(Employee updatedEmployee)
        {
            var existing = await _context.Employees
                .Include(e => e.EmployeeBanks)
                .FirstOrDefaultAsync(e => e.Id == updatedEmployee.Id);

            if (existing == null)
                throw new Exception("Employee not found");

            existing.UpdatedBy = _appUserService.UserId;
            existing.UpdatedDate = DateTime.Now;

            // 🔁 Only updates allowed fields
            MapEmployeeUpdateFields(existing, updatedEmployee);

            // Update scalar properties
            // _context.Entry(existing).CurrentValues.SetValues(updatedEmployee);

            // Optional: Update EmployeeBanks (carefully!)
            if (updatedEmployee.EmployeeBanks != null)
            {
                // Remove banks not in the updated list
                foreach (var existingBank in existing.EmployeeBanks.ToList())
                {
                    if (!updatedEmployee.EmployeeBanks.Any(b => b.Id == existingBank.Id))
                        _context.EmployeeBanks.Remove(existingBank);
                }

                // Add or update banks
                foreach (var updatedBank in updatedEmployee.EmployeeBanks)
                {
                    var existingBank = existing.EmployeeBanks
                        .FirstOrDefault(b => b.Id == updatedBank.Id);

                    if (existingBank != null)
                    {
                        existingBank.UpdatedBy = _appUserService.UserId;
                        existingBank.UpdatedDate = DateTime.Now;

                        // Update existing bank
                        _context.Entry(existingBank).CurrentValues.SetValues(updatedBank);
                    }
                    else
                    {
                        var bank = new EmployeeBank()
                        {
                            EmpId = existing.Id,
                            EmpCode = existing.EmpCode,
                            Bank = updatedBank.Bank,
                            Branch = updatedBank.Branch,
                            ACNo = updatedBank.ACNo,
                            IFSC = updatedBank.IFSC,
                            IsActive = true,
                            CreatedBy = _appUserService.UserId,
                            CreatedDate = DateTime.Now
                        };
                        // Add new bank
                        existing.EmployeeBanks.Add(bank);
                    }
                }
            }

            await _context.SaveChangesAsync();
            return existing;
        }


        private async Task<string?> SaveAuthPdfAsync(
           byte[] pdfBytes,
           string empCode,
           string filePrefix)
        {
            try
            {
                var webRoot = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");

                var empFolder = Path.Combine(webRoot, "employee-attachments", empCode.Trim());
                var authFolder = Path.Combine(empFolder, "AuthDocument");

                if (!Directory.Exists(empFolder))
                    Directory.CreateDirectory(empFolder);

                if (!Directory.Exists(authFolder))
                    Directory.CreateDirectory(authFolder);

                var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");
                var fileName = $"{empCode}_{filePrefix}_{timestamp}.pdf";
                var filePath = Path.Combine(authFolder, fileName);

                await System.IO.File.WriteAllBytesAsync(filePath, pdfBytes);

                return $"employee-attachments/{empCode}/AuthDocument/{fileName}"
                        .Replace("\\", "/");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving auth PDF");
                return null;
            }
        }


        //Approv employee profile
        public async Task<ApiResult<EmployeeApproveProfileDTO>> ApproveEmeployeeprofileAsync(EmployeeApproveProfileDTO model)
        {
            var apiResult = new ApiResult<EmployeeApproveProfileDTO>();
            var existing = await _context.Employees
                .Include(e => e.EmployeeBanks)
                .FirstOrDefaultAsync(e => e.Id == model.EmpId);

            if (existing == null)
            {
                apiResult.IsSuccessful = false;
                apiResult.Message = "Employee not found";
                return apiResult;
            }

            existing.IsActive = model.IsActive;
            existing.IsProfileCompleted = model.IsProfileCompleted;
            existing.IsProfileApproved = model.IsProfileApproved;
            existing.IsLeaveApplicable = model.IsLeaveApplicable;
            existing.IsPLApplicable = model.IsPLApplicable;
            existing.IsCLApplicable = model.IsCLApplicable;
            existing.IsFLApplicable = model.IsFLApplicable;
            existing.IsOfferLetterVisible = model.IsOfferLetterVisible;


            if (existing.IsOfferLetterVisible == true)
            {
                //call here the save method of offer letter if visible 

                var department = await _context.Departments
                    .Where(d => d.Id == existing.DeptId)
                    .FirstOrDefaultAsync();

                var emp = new EmployeePdfModel
                {
                    EmpName = existing.EmpName,
                    EmpCode = existing.EmpCode,
                    Designation = existing.Designation,
                    Department = department?.DeptName,
                    JoiningDate = existing.DOJ ?? DateTime.Now
                };

                var paragraphs = new List<string>
                {
                "Dear {EmpName},",
                "We are pleased to offer you the position of {Designation} in {Department}. Your employee code will be {EmpCode}.",
                "Your joining date will be {JoiningDate}. We look forward to working with you."
                };

                var offerLetter = new OfferLetterPdf(_env.WebRootPath, emp, paragraphs);

                // Generate PDF
                byte[] pdfBytes = _pdfService.GeneratePdfAsync(offerLetter);

                //before saving chekc if DocId =13 already exist then name should be like OrderLetter_V2.pdf
                var existingOfferLetterDoc = await _context.EmployeeDocuments
                    .Where(ed => ed.EmployeeId == existing.Id
                                 && ed.DocumentMasterId == 13 // Offer Letter
                                 && ed.IsActive == true)
                    .OrderByDescending(ed => ed.Id)
                    .FirstOrDefaultAsync();
                var newFileName = "";
                var existingVersionFromName = "";
                if (existingOfferLetterDoc != null)
                {
                    existingVersionFromName = Path.GetFileNameWithoutExtension(existingOfferLetterDoc.FileName);
                    if (existingVersionFromName.Contains("_V"))
                    {
                        var versionPart = existingVersionFromName.Split("_V").Last();
                        if (int.TryParse(versionPart, out int versionNumber))
                        {
                            versionNumber++;
                            newFileName = $"OfferLetter_V{versionNumber}";
                        }
                        else
                        {
                            newFileName = "OfferLetter_V2";
                        }
                    }
                    else
                    {
                        newFileName = "OfferLetter_V2";
                    }                   
                }
                else
                {
                    newFileName = "OfferLetter";
                }

                    // 🔽 SAVE PDF INTO AuthDocument
                    var savedPath = await SaveAuthPdfAsync(
                    pdfBytes,
                    existing.EmpCode,
                   newFileName
                );

                // 🔽 OPTIONAL: Save DB entry
                if (!string.IsNullOrEmpty(savedPath))
                {
                    var user = await _appUserService.GetUserAsync();

                    _context.EmployeeDocuments.Add(new EmployeeDocument
                    {
                        DocumentMasterId = 13, // Offer Letter
                        EmployeeId = existing.Id,
                        EmpCode = existing.EmpCode,
                        FileName = Path.GetFileName(savedPath),
                        FilePath = savedPath,
                        IsActive = true,
                        CreatedBy = user.Id,
                        CreatedDate = DateTime.Now,
                        IsVisible = true,
                    });

                    await _context.SaveChangesAsync();
                }
            }
            else {
                //make isvisble false in emplyee documents also for offer letter.

                var offerLetterDocs = await _context.EmployeeDocuments
                    .Where(ed => ed.EmployeeId == existing.Id
                                 && ed.DocumentMasterId == 13 // Offer Letter
                                 && ed.IsActive == true)
                    .ToListAsync();


                if (offerLetterDocs.Count > 0)
                {
                    foreach (var doc in offerLetterDocs)
                    {
                        doc.IsVisible = false;
                        doc.UpdatedBy = _appUserService.UserId;
                        doc.UpdatedDate = DateTime.Now;
                    }
                    _context.EmployeeDocuments.UpdateRange(offerLetterDocs);                   
                }

            }
            // existing.RemainingPaidLeave = model.RemainingPaidLeave;
            //existing.RemainingCasualLeave = model.RemainingCasualLeave;
            // existing.RemainingFestivalLeave = model.RemainingFestivalLeave;
            // existing.TotalRemainingLeave = model.TotalRemainingLeave;

            var lastLeaveTransaction = await _context.EmployeeLeaveTransactions
                    .Where(lt => lt.EmpId == model.EmpId && lt.IsActive)
                    .OrderByDescending(lt => lt.CreatedDate)
                    .FirstOrDefaultAsync();
            //pl
            if (model.IsPLApplicable == true)
            {
                if (lastLeaveTransaction != null)
                {
                    existing.RemainingPaidLeave = lastLeaveTransaction.RemainingPaidLeave;
                }
                else
                {
                    existing.RemainingPaidLeave = 15;
                }
            }
            else { existing.RemainingPaidLeave = 0; }


            //cl
            if (model.IsCLApplicable == true)
            {
                if (lastLeaveTransaction != null)
                {
                    existing.RemainingCasualLeave = lastLeaveTransaction.RemainingCasualLeave;
                }
                else
                {
                    existing.RemainingCasualLeave = 7;
                }
            }
            else { existing.RemainingCasualLeave = 0; }


            //fl
            if (model.IsFLApplicable == true)
            {
                if (lastLeaveTransaction != null)
                {
                    existing.RemainingFestivalLeave = lastLeaveTransaction.RemainingFestivalLeave;
                }
                else
                {
                    existing.RemainingFestivalLeave = 4;
                }
            }
            else { existing.RemainingFestivalLeave = 0; }

            //total leave
            existing.TotalRemainingLeave = existing.RemainingPaidLeave + existing.RemainingCasualLeave + existing.RemainingFestivalLeave;


            //now udpdat the WOD of emplyess.
            var wodData = _context.EmployeeWODMasters.Where(w => w.EmpId == model.EmpId && w.EmpCode == model.EmpCode && w.IsActive).ToList();
            //first delet old entries then enter new datas 
            if (wodData.Count > 0)
            {
                _context.EmployeeWODMasters.RemoveRange(wodData);
            }

            foreach (var data in model.WODS)
            {
                //make multiple entries for that

                var wod = new EmployeeWODMaster()
                {
                    EmpId = model.Id,
                    EmpCode = model.EmpCode,
                    WODNo = data.WODNo,
                    WODName = data.WODName,
                    CreatedBy = _appUserService.UserId,
                    CreatedDate = DateTime.Now,
                    IsActive = true
                };
                _context.EmployeeWODMasters.AddRange(wod);
            }

            existing.UpdatedBy = _appUserService.UserId;
            existing.UpdatedDate = DateTime.Now;


            var res = await _context.SaveChangesAsync();
            if (res > 0)
            {
                apiResult.IsSuccessful = true;
                apiResult.Message = "Employee profile modified succesfully.";
                return apiResult;
            }
            else
            {
                apiResult.IsSuccessful = false;
                apiResult.Message = "Employee profile not updated.Please try again.";
                return apiResult;
            }

        }

        public async Task<bool> DeleteAsync(int id)
        {
            var emp = await _context.Employees.FindAsync(id);
            if (emp == null) return false;

            emp.IsActive = false;
            emp.UpdatedDate = DateTime.Now;
            emp.UpdatedBy = _appUserService.UserId;
            _context.Employees.Update(emp);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeactivateAsync(int id)
        {
            var emp = await _context.Employees.FindAsync(id);
            if (emp == null) return false;

            emp.IsActive = false;
            emp.UpdatedDate = DateTime.Now;
            emp.UpdatedBy = _appUserService.UserId;
            _context.Employees.Update(emp);
            await _context.SaveChangesAsync();
            return true;
        }
        
        public async Task<object?> GetAttendanceDataByDateAsync(DateTime date)
        {
            var code = await _userManager.FindByNameAsync(_httpContextAccessor.HttpContext?.User?.Identity?.Name);
            var empCode = code?.EmpCode;

            if (string.IsNullOrWhiteSpace(empCode))
                return Enumerable.Empty<object>();

            if (string.IsNullOrWhiteSpace(empCode)) return null;

            return await _context.EmployeeAttendanceDaily
                .Where(a => a.IsActive
                            && a.EmpCode == empCode
                            && a.AttendanceDate == date.Date)
                .Select(a => new
                {
                    a.AttendanceDate,
                    InTime = a.InTime ?? string.Empty,
                    OutTime = a.OutTime ?? string.Empty,
                    //AttendanceRemarks = a.AttendanceRemarks ?? string.Empty,
                    InRemarks = a.InRemarks ?? string.Empty,
                    OutRemarks = a.OutRemarks ?? string.Empty,
                    Status = a.AttendanceStatus ?? string.Empty,
                    Shift = a.Shift ?? string.Empty,
                    LeaveType = a.LeaveType ?? string.Empty,
                    LeaveTypeName = _context.LeaveTypeMasters.Where(w => w.Code == a.LeaveType).Select(s => s.Name).FirstOrDefault()
                })
                .FirstOrDefaultAsync();
        }

        public async Task<IEnumerable<object>> GetAttendanceDataAsync()
        {
            var code = await _userManager.FindByNameAsync(_httpContextAccessor.HttpContext?.User?.Identity?.Name);
            var empCode = code?.EmpCode;

            if (string.IsNullOrWhiteSpace(empCode))
                return Enumerable.Empty<object>();

            var startOfYear = new DateTime(DateTime.Now.Year, 1, 1);
            var endOfYear = new DateTime(DateTime.Now.Year, 12, 31);
            var currentDate = DateTime.Now;

            // In case you want to stop at today's date if the year is still ongoing
            var validEndDate = currentDate < endOfYear ? currentDate : endOfYear;

            var data = await _context.EmployeeAttendanceDaily
                .Where(a => a.IsActive
                            && a.EmpCode == empCode
                            && a.AttendanceDate >= startOfYear
                            && a.AttendanceDate <= validEndDate)
                .Select(a => new
                {
                    a.AttendanceDate,
                    InTime = a.InTime ?? string.Empty,
                    OutTime = a.OutTime ?? string.Empty,
                    //AttendanceRemarks = a.AttendanceRemarks ?? string.Empty,
                    InRemarks = a.InRemarks ?? string.Empty,
                    OutRemarks = a.OutRemarks ?? string.Empty,
                    Status = a.AttendanceStatus ?? string.Empty,
                    Shift = a.Shift ?? string.Empty,
                    LeaveType = a.LeaveType ?? string.Empty,
                    LeaveTypeName = _context.LeaveTypeMasters.Where(w => w.Code == a.LeaveType).Select(s => s.Name).FirstOrDefault()
                })
                .ToListAsync();

            return data;
        }


        //public async Task<IEnumerable<object>> GetEmployeeAttendanceDataAsync(string? empCode ,int? year)
        //{
        //    //var code = await _userManager.FindByNameAsync(_httpContextAccessor.HttpContext?.User?.Identity?.Name);
        //    //var empCode = code?.EmpCode;

        //    if (string.IsNullOrWhiteSpace(empCode))
        //        return Enumerable.Empty<object>();

        //    var startOfYear = new DateTime(DateTime.Now.Year, 1, 1);
        //    var endOfYear = new DateTime(DateTime.Now.Year, 12, 31);
        //    var currentDate = DateTime.Now;

        //    // In case you want to stop at today's date if the year is still ongoing
        //    var validEndDate = currentDate < endOfYear ? currentDate : endOfYear;

        //    var data = await _context.EmployeeAttendanceDaily
        //        .Where(a => a.IsActive
        //                    && a.EmpCode == empCode
        //                    && a.AttendanceDate >= startOfYear
        //                    && a.AttendanceDate <= validEndDate)
        //        .Select(a => new
        //        {
        //            a.AttendanceDate,
        //            InTime = a.InTime ?? string.Empty,
        //            OutTime = a.OutTime ?? string.Empty,
        //            //AttendanceRemarks = a.AttendanceRemarks ?? string.Empty,
        //            InRemarks = a.InRemarks ?? string.Empty,
        //            OutRemarks = a.OutRemarks ?? string.Empty,
        //            Status = a.AttendanceStatus ?? string.Empty,
        //            Shift = a.Shift ?? string.Empty,
        //            LeaveType = a.LeaveType ?? string.Empty,
        //            LeaveTypeName = _context.LeaveTypeMasters.Where(w => w.Code == a.LeaveType).Select(s => s.Name).FirstOrDefault()
        //        })
        //        .ToListAsync();

        //    return data;
        //}

        public async Task<IEnumerable<object>> GetEmployeeAttendanceDataAsync(
    string? empCode,
    int? year)
        {
            if (string.IsNullOrWhiteSpace(empCode))
                return Enumerable.Empty<object>();

            int selectedYear = year ?? DateTime.Now.Year;

            var startOfYear = new DateTime(selectedYear, 1, 1);
            var endOfYear = new DateTime(selectedYear, 12, 31);

            // If selected year is current year, stop at today
            var validEndDate = selectedYear == DateTime.Now.Year
                ? DateTime.Now
                : endOfYear;

            var data = await _context.EmployeeAttendanceDaily
                .Where(a => a.IsActive
                            && a.EmpCode == empCode
                            && a.AttendanceDate >= startOfYear
                            && a.AttendanceDate <= validEndDate)
                .Select(a => new
                {
                    a.AttendanceDate,
                    InTime = a.InTime ?? string.Empty,
                    OutTime = a.OutTime ?? string.Empty,
                    InRemarks = a.InRemarks ?? string.Empty,
                    OutRemarks = a.OutRemarks ?? string.Empty,
                    Status = a.AttendanceStatus ?? string.Empty,
                    Shift = a.Shift ?? string.Empty,
                    LeaveType = a.LeaveType ?? string.Empty,
                    LeaveTypeName = _context.LeaveTypeMasters
                        .Where(w => w.Code == a.LeaveType)
                        .Select(s => s.Name)
                        .FirstOrDefault()
                })
                .ToListAsync();

            return data;
        }


        public async Task<IEnumerable<object>> GetAttendanceListAsync(string empCode)
        {
            //var code = await _userManager.FindByNameAsync(_httpContextAccessor.HttpContext?.User?.Identity?.Name);
            // var empCode = code?.EmpCode;

            if (string.IsNullOrWhiteSpace(empCode))
                return Enumerable.Empty<object>();

            var startOfYear = new DateTime(DateTime.Now.Year, 1, 1);
            var endOfYear = new DateTime(DateTime.Now.Year, 12, 31);
            var currentDate = DateTime.Now;

            // In case you want to stop at today's date if the year is still ongoing
            var validEndDate = currentDate < endOfYear ? currentDate : endOfYear;

            var data = await _context.EmployeeAttendanceDaily
                .Where(a => a.IsActive
                            && a.EmpCode == empCode
                            && a.AttendanceDate >= startOfYear
                            && a.AttendanceDate <= validEndDate)
                .Select(a => new
                {
                    a.AttendanceDate,
                    InTime = a.InTime ?? string.Empty,
                    OutTime = a.OutTime ?? string.Empty,
                    //AttendanceRemarks = a.AttendanceRemarks ?? string.Empty,
                    InRemarks = a.InRemarks ?? string.Empty,
                    OutRemarks = a.OutRemarks ?? string.Empty,
                    Status = a.AttendanceStatus ?? string.Empty,
                    Shift = a.Shift ?? string.Empty,
                    LeaveType = a.LeaveType ?? string.Empty,
                    LeaveTypeName = _context.LeaveTypeMasters.Where(w => w.Code == a.LeaveType).Select(s => s.Name).FirstOrDefault()
                })
                .ToListAsync();

            return data;
        }



        public async Task<ApiResult> SubmitDailyAttendanceAsync(List<AttendanceDailyModel> attendanceModels, double userLat, double userLon)
        {
            var res = 0;
            var result = new ApiResult();
            var currentTime = DateTime.Now;
            var thresholdTime = DateTime.Today.AddHours(1);

            var code = await _userManager.FindByNameAsync(_httpContextAccessor.HttpContext?.User?.Identity?.Name);
            var empCode = code.EmpCode;
            if (string.IsNullOrWhiteSpace(empCode))
            {
                result.IsSuccessful = false;
                result.Message = "Failed to save attendance.Emp Code not found.";
                return result;
            }
            var empId = await _context.Employees.Where(e => e.EmpCode == empCode).Select(e => e.Id).FirstOrDefaultAsync();
            if (empId != 0)
            {
                //var IsProfileApproved = await _context.Employees.Where(e => e.EmpCode == empCode).Select(e => e.IsProfileApproved).FirstOrDefaultAsync();
                //if (IsProfileApproved == false)
                //{
                //    result.IsSuccessful = false;
                //    result.Message = "Your profile is not approved.Please contact to administrator.";
                //    return result;
                //}
            }

            foreach (var model in attendanceModels)
            {
                if (!DateTime.TryParse(model.AttendanceDate, out var parsedDate))
                {
                    return new ApiResult { IsSuccessful = false, Message = "Invalid attendance date format." };
                }

                // Now you can compare parsedDate with your DB DateTime
                var attendance = await _context.EmployeeAttendanceDaily
                    .FirstOrDefaultAsync(a => a.EmpCode == empCode && a.AttendanceDate.Date == parsedDate.Date);

                if (attendance == null)
                {
                    if (currentTime < thresholdTime)
                    {
                        if ((model.InTime) == "00:00")
                            return new ApiResult { IsSuccessful = false, Message = "Invalid InTime !!" };

                        attendance = new EmployeeAttendanceDaily
                        {
                            EmpId = empId,
                            EmpCode = empCode,
                            AttendanceDate = parsedDate.Date,
                            InTime = model.InTime == "" ? null : model.InTime,
                            OutTime = model.OutTime == "" ? null : model.OutTime,
                            Shift = model.Shift == "" ? "" : model.Shift,
                            //AttendanceRemarks = model.AttendanceRemarks,
                            InRemarks = model.InRemarks,
                            OutRemarks = model.OutRemarks,
                            AttendanceStatus = (model.Status == "" || model.Status == null) ? "Absent" : model.Status,
                            //CreatedBy = userId,
                            CreatedBy = _appUserService.UserId,
                            CreatedDate = DateTime.Now,
                            IsActive = true,
                            LeaveType = model.Status == "Leave" ? model.LeaveType : null,
                        };
                        _context.EmployeeAttendanceDaily.Add(attendance);


                        if (!string.IsNullOrEmpty(model.LeaveType))
                        {
                            //if leave type is selected then substarct that leave from employee remaining count.
                            var leaveTypeList = _context.LeaveTypeMasters.Where(w => w.IsActive).Select(s => s.Code).ToList();
                            // Step 2: Check if the provided leave type is valid
                            if (!leaveTypeList.Contains(model.LeaveType) && !string.IsNullOrEmpty(model.LeaveType))
                            {
                                return new ApiResult { IsSuccessful = false, Message = "Invalid leave type seleted.Please select a valid leave type." };
                            }
                            var employeeData = _context.Employees.Where(w => w.EmpCode == empCode && w.Id == empId).FirstOrDefault();

                            switch (model.LeaveType)
                            {
                                case "PL":
                                    employeeData.RemainingPaidLeave = employeeData.RemainingPaidLeave - 1;
                                    break;
                                case "CL":
                                    employeeData.RemainingCasualLeave = employeeData.RemainingCasualLeave - 1;
                                    break;
                                case "FL":
                                    employeeData.RemainingFestivalLeave = employeeData.RemainingFestivalLeave - 1;
                                    break;
                                // Add more cases if needed
                                default:
                                    return new ApiResult { IsSuccessful = false, Message = "Invalid leave type seleted.Please select a valid leave type." };
                            }


                            //entry in leave transaction.
                            // ✅ Step 4: Calculate total remaining leave
                            decimal totalRemainingLeave =
                                (employeeData.RemainingPaidLeave ?? 0) +
                                (employeeData.RemainingCasualLeave ?? 0) +
                                (employeeData.RemainingFestivalLeave ?? 0);

                            // ✅ Step 5: Create leave transaction entry
                            var leaveTransaction = new EmployeeLeaveTransaction
                            {
                                EmpId = empId,
                                EmpCode = empCode,
                                LeaveType = model.LeaveType,
                                LeaveTakenOn = parsedDate.Date,
                                Remarks = model.InRemarks ?? "Leave taken",
                                TotalRemainingLeave = totalRemainingLeave,
                                RemainingPaidLeave = employeeData.RemainingPaidLeave == null ? 0 : employeeData.RemainingPaidLeave,
                                RemainingCasualLeave = employeeData.RemainingCasualLeave == null ? 0 : employeeData.RemainingCasualLeave,
                                RemainingFestivalLeave = employeeData.RemainingFestivalLeave == null ? 0 : employeeData.RemainingFestivalLeave,
                                CreatedBy = _appUserService.UserId,
                                CreatedDate = DateTime.Now,
                                IsDeleted = false,
                                IsActive = true
                            };

                            _context.EmployeeLeaveTransactions.Add(leaveTransaction);
                        }
                    }
                    else
                    {
                        attendance = new EmployeeAttendanceDaily
                        {
                            EmpId = empId,
                            EmpCode = empCode,
                            AttendanceDate = parsedDate.Date,
                            OutTime = model.OutTime == "" ? null : model.OutTime,
                            InTime = model.InTime == "" ? null : model.InTime,
                            Shift = model.Shift == "" ? "NA" : model.Shift,
                            //AttendanceRemarks = model.AttendanceRemarks,
                            InRemarks = model.InRemarks,
                            OutRemarks = model.OutRemarks,
                            AttendanceStatus = (model.Status == "" || model.Status == null) ? "Absent" : model.Status,
                            //CreatedBy = userId,
                            CreatedBy = _appUserService.UserId,
                            CreatedDate = DateTime.Now,
                            IsActive = true,
                            LeaveType = model.LeaveType
                        };
                        _context.EmployeeAttendanceDaily.Add(attendance);

                        if (!string.IsNullOrEmpty(model.LeaveType))
                        {
                            //if leave type is selected then substarct that leave from employee remaining count.
                            var leaveTypeList = _context.LeaveTypeMasters.Where(w => w.IsActive).Select(s => s.Code).ToList();
                            // Step 2: Check if the provided leave type is valid
                            if (!leaveTypeList.Contains(model.LeaveType) && !string.IsNullOrEmpty(model.LeaveType))
                            {
                                return new ApiResult { IsSuccessful = false, Message = "Invalid leave type seleted.Please select a valid leave type." };
                            }
                            var employeeData = _context.Employees.Where(w => w.EmpCode == empCode && w.Id == empId).FirstOrDefault();

                            switch (model.LeaveType)
                            {
                                case "PL":
                                    employeeData.RemainingPaidLeave = employeeData.RemainingPaidLeave - 1;
                                    break;
                                case "CL":
                                    employeeData.RemainingCasualLeave = employeeData.RemainingCasualLeave - 1;
                                    break;
                                case "FL":
                                    employeeData.RemainingFestivalLeave = employeeData.RemainingFestivalLeave - 1;
                                    break;
                                // Add more cases if needed
                                default:
                                    return new ApiResult { IsSuccessful = false, Message = "Invalid leave type seleted.Please select a valid leave type." };
                            }

                            //entry in leave transaction.
                            // ✅ Step 4: Calculate total remaining leave
                            decimal totalRemainingLeave =
                                (employeeData.RemainingPaidLeave ?? 0) +
                                (employeeData.RemainingCasualLeave ?? 0) +
                                (employeeData.RemainingFestivalLeave ?? 0);

                            // ✅ Step 5: Create leave transaction entry
                            var leaveTransaction = new EmployeeLeaveTransaction
                            {
                                EmpId = empId,
                                EmpCode = empCode,
                                LeaveType = model.LeaveType,
                                LeaveTakenOn = parsedDate.Date,
                                Remarks = model.InRemarks ?? "Leave taken",
                                TotalRemainingLeave = totalRemainingLeave,
                                RemainingPaidLeave = employeeData.RemainingPaidLeave == null ? 0 : employeeData.RemainingPaidLeave,
                                RemainingCasualLeave = employeeData.RemainingCasualLeave == null ? 0 : employeeData.RemainingCasualLeave,
                                RemainingFestivalLeave = employeeData.RemainingFestivalLeave == null ? 0 : employeeData.RemainingFestivalLeave,
                                CreatedBy = _appUserService.UserId,
                                CreatedDate = DateTime.Now,
                                IsDeleted = false,
                                IsActive = true
                            };

                            _context.EmployeeLeaveTransactions.Add(leaveTransaction);

                        }
                    }
                }
                else
                {
                    if (model.InTime != null && currentTime < thresholdTime)
                    {
                        attendance.InTime = model.InTime == "" ? null : model.InTime;
                        attendance.Shift = model.Shift == "" ? "" : model.Shift;


                        attendance.InRemarks = model.InRemarks;
                        attendance.UpdatedBy = _appUserService.UserId;
                        attendance.UpdatedDate = DateTime.Now;
                    }
                    else if (model.OutTime != null && currentTime >= thresholdTime)
                    {
                        attendance.OutTime = model.OutTime == "" ? null : model.OutTime;


                        attendance.OutRemarks = model.OutRemarks;
                        attendance.UpdatedBy = _appUserService.UserId;
                        attendance.UpdatedDate = DateTime.Now;
                    }
                    else
                    {
                        //return new ApiResult { IsSuccessful = false, Message = "Time out is required or Can't save Out Time before 6:00 PM !!" };
                        return new ApiResult { IsSuccessful = false, Message = "Time out is required or please try after some time !!" };
                    }
                }
                res = await _context.SaveChangesAsync();
            }

            //now call update month attenance.
            //if (!DateTime.TryParse(attendanceModels[0].AttendanceDate, out var parsedDatenew))
            //{
            //    return new ApiResult { IsSuccessful = false, Message = "Invalid attendance date format." };
            //}
            //var getFirstattendance = await _context.EmployeeAttendanceDaily
            //    .FirstOrDefaultAsync(a => a.EmpCode == empCode && a.AttendanceDate.Date == parsedDatenew.Date);


            // try multiple date formats (both "-" and "/")
            // parse string
            if (!DateTime.TryParse(attendanceModels[0].AttendanceDate, out var parsedDatenew))
            {
                return new ApiResult { IsSuccessful = false, Message = "Invalid attendance date format." };
            }

            // Extract date components
            int year = parsedDatenew.Year;
            int month = parsedDatenew.Month;
            int day = parsedDatenew.Day;

            // Query EF Core by matching year, month, and day separately
            var getFirstAttendance = await _context.EmployeeAttendanceDaily
                .FirstOrDefaultAsync(a =>
                    a.EmpCode == empCode &&
                    a.AttendanceDate.Year == year &&
                    a.AttendanceDate.Month == month &&
                    a.AttendanceDate.Day == day
                );

            if (getFirstAttendance == null)
            {
                return new ApiResult { IsSuccessful = false, Message = "Attendance not found for this date." };
            }


            var parsedmonth = getFirstAttendance.AttendanceDate.ToString("MMMM");
            int monthNumber = getFirstAttendance.AttendanceDate.Month;
            int parsedyear = getFirstAttendance.AttendanceDate.Year;
            res = UpdateMonthlyAttendanceByAdmin(empId, empCode, parsedmonth, monthNumber, parsedyear);

            if (res > 0)
            {
                result.IsSuccessful = true;
                result.Message = result.IsSuccessful ? "Attendance Saved Successfully!" : "Failed to save attendance. Please try again.";
                return result;
            }
            else
            {
                result.IsSuccessful = false;
                result.Message = "Failed to save attendance. Please try again.";
                return result;
            }
        }


        public async Task<ApiResult> UpdateSubmittedAttendanceAsync(List<AttendanceDailyModel> attendanceModels, string empCode)
        {
            var result = new ApiResult();
            try
            {
                var res = 0;
                var currentTime = DateTime.Now;
                //var thresholdTime = DateTime.Today.AddHours(18);

                //var code = await _userManager.FindByNameAsync(_httpContextAccessor.HttpContext?.User?.Identity?.Name);
                // var empCode = code.EmpCode;
                if (string.IsNullOrWhiteSpace(empCode))
                {
                    result.IsSuccessful = false;
                    result.Message = "Failed to save attendance. Please try again.";
                    return result;
                }
                var empId = await _context.Employees
                    .Where(e => e.EmpCode == empCode)
                    .Select(e => e.Id)
                    .FirstOrDefaultAsync();
                if (empId != 0)
                {
                    var IsProfileApproved = await _context.Employees.Where(e => e.EmpCode == empCode).Select(e => e.IsProfileApproved).FirstOrDefaultAsync();
                    if (IsProfileApproved == false)
                    {
                        result.IsSuccessful = false;
                        result.Message = $"Employee: {empCode} 's profile is not approved.Please contact to admin.";
                        return result;
                    }
                }

                foreach (var model in attendanceModels)
                {
                    if (!DateTime.TryParse(model.AttendanceDate, out var parsedDate))
                    {
                        return new ApiResult { IsSuccessful = false, Message = "Invalid attendance date format." };
                    }

                    // Now you can compare parsedDate with your DB DateTime
                    var attendance = await _context.EmployeeAttendanceDaily
                        .FirstOrDefaultAsync(a => a.EmpCode == empCode && a.AttendanceDate.Date == parsedDate.Date);

                    if (attendance == null)
                    {
                        attendance = new EmployeeAttendanceDaily
                        {
                            EmpId = empId,
                            EmpCode = empCode,
                            AttendanceDate = parsedDate.Date,
                            InTime = model.InTime == "" ? null : model.InTime,
                            OutTime = model.OutTime == "" ? null : model.OutTime,
                            Shift = model.Shift == "" ? null : model.Shift,
                            AttendanceRemarks = model.AttendanceRemarks,//change to admin remarks
                            InRemarks = model.InRemarks,
                            OutRemarks = model.OutRemarks,
                            AttendanceStatus = (model.Status == "" || model.Status == null) ? "Absent" : model.Status,
                            LeaveType = model.Status == "Leave" ? model.LeaveType : null,
                            CreatedBy = _appUserService.UserId,
                            CreatedDate = DateTime.Now,
                            IsActive = true
                        };

                        await _context.EmployeeAttendanceDaily.AddAsync(attendance);


                        //if leave type is selected then substarct that leave from employee remaining count.
                        var leaveTypeList = _context.LeaveTypeMasters.Where(w => w.IsActive).Select(s => s.Code).ToList();
                        // Step 2: Check if the provided leave type is valid
                        if (!leaveTypeList.Contains(model.LeaveType) && !string.IsNullOrEmpty(model.LeaveType))
                        {
                            return new ApiResult { IsSuccessful = false, Message = "Invalid leave type seleted.Please select a valid leave type." };
                        }
                        var employeeData = _context.Employees.Where(w => w.EmpCode == empCode && w.Id == empId).FirstOrDefault();
                        var insertLeaveTransaction = false;
                        var oldLeaveType = attendance.LeaveType;
                        var newLeaveType = model.LeaveType;
                        // ✅ Convert LeaveTypeSign (+1 or -1) to numeric value
                        int leaveSign = model.LeaveTypeSign == "+1" ? 1 : (model.LeaveTypeSign == "-1" ? -1 : 0);

                        if (leaveSign == 0)
                        {
                            return new ApiResult
                            {
                                IsSuccessful = false,
                                Message = "Invalid LeaveTypeSign. It must be either +1 or -1."
                            };
                        }

                        //if leave type is addition then remove leave type from the attendace row.

                        if (leaveSign == 1 || model.Status != "Leave")
                        {
                            attendance.LeaveType = null;
                        }

                        ProcessLeaveChange(employeeData, empId, empCode, oldLeaveType, newLeaveType, parsedDate);

                        // ✅ Prevent negative leave values
                        if (employeeData.RemainingPaidLeave < 0 ||
                            employeeData.RemainingCasualLeave < 0 ||
                            employeeData.RemainingFestivalLeave < 0)
                        {
                            return new ApiResult
                            {
                                IsSuccessful = false,
                                Message = "Insufficient leave balance."
                            };
                        }                      
                    }
                    else
                    {

                        var insertLeaveTransaction = false;
                        var oldLeaveType = attendance.LeaveType;
                        var newLeaveType = model.LeaveType == ""?null: model.LeaveType;


                        attendance.AttendanceStatus = (model.Status == "" || model.Status == null) ? "Absent" : model.Status;
                        attendance.InTime = model.InTime == "" ? null : model.InTime;
                        attendance.Shift = model.Shift == "" ? "" : model.Shift;
                        attendance.AttendanceRemarks = model.AttendanceRemarks;
                        attendance.InRemarks = model.InRemarks;
                        attendance.OutTime = model.OutTime == "" ? null : model.OutTime;
                        attendance.OutRemarks = model.OutRemarks;
                        attendance.LeaveType = model.Status == "Leave" ? model.LeaveType : null;
                        attendance.UpdatedBy = _appUserService.UserId;
                        attendance.UpdatedDate = DateTime.Now;


                        //if leave type is selected then substarct that leave from employee remaining count.
                        var leaveTypeList = _context.LeaveTypeMasters.Where(w => w.IsActive).Select(s => s.Code).ToList();
                        // Step 2: Check if the provided leave type is valid
                        if (!leaveTypeList.Contains(model.LeaveType) && !string.IsNullOrEmpty(model.LeaveType))
                        {
                            return new ApiResult { IsSuccessful = false, Message = "Invalid leave type seleted.Please select a valid leave type." };
                        }
                        var employeeData = _context.Employees.Where(w => w.EmpCode == empCode && w.Id == empId).FirstOrDefault();


                        // ✅ Convert LeaveTypeSign (+1 or -1) to numeric value
                        int leaveSign = model.LeaveTypeSign == "+1" ? 1 : (model.LeaveTypeSign == "-1" ? -1 : 0);

                        if (leaveSign == 0)
                        {
                            return new ApiResult
                            {
                                IsSuccessful = false,
                                Message = "Invalid LeaveTypeSign. It must be either +1 or -1."
                            };
                        }

                        //if leave type is addition then remove leave type from the attendace row.

                        if (leaveSign == 1 || model.Status != "Leave")
                        {
                            attendance.LeaveType = null;
                        }


                        ProcessLeaveChange(employeeData, empId, empCode, oldLeaveType, newLeaveType, parsedDate);

                        // ✅ Prevent negative leave values
                        if (employeeData.RemainingPaidLeave < 0 ||
                            employeeData.RemainingCasualLeave < 0 ||
                            employeeData.RemainingFestivalLeave < 0)
                        {
                            return new ApiResult
                            {
                                IsSuccessful = false,
                                Message = "Insufficient leave balance."
                            };
                        }

                    }
                   // res = await _context.SaveChangesAsync();

                }
                //now call update month attenance.
                if (!DateTime.TryParse(attendanceModels[0].AttendanceDate, out var parsedDatenew))
                {
                    return new ApiResult { IsSuccessful = false, Message = "Invalid attendance date format." };
                }
                res = await _context.SaveChangesAsync();
                var getFirstattendance = await _context.EmployeeAttendanceDaily
                    .FirstOrDefaultAsync(a => a.EmpCode == empCode && a.AttendanceDate.Date == parsedDatenew.Date);

                var month = getFirstattendance.AttendanceDate.ToString("MMMM");
                int monthNumber = getFirstattendance.AttendanceDate.Month;
                int year = getFirstattendance.AttendanceDate.Year;
                
                if (res > 0)
                {
                    res = UpdateMonthlyAttendanceByAdmin(empId, empCode, month, monthNumber, year);
                }               
                if (res > 0)
                {
                    result.IsSuccessful = true;
                    result.Message = result.IsSuccessful ? "Attendance Saved Successfully!" : "Failed to save attendance. Please try again.";
                    return result;
                }
                else
                {
                    result.IsSuccessful = false;
                    result.Message = "Failed to save attendance. Please try again.";
                    return result;
                }
            }
            catch (Exception ex)
            {
                result.IsSuccessful = false;
                result.Message = "Error: " + ex.Message;
                return result;
            }
        }


        private void DeductLeave(Employee employee, string leaveType)
        {
            switch (leaveType)
            {
                case "PL":
                    if (employee.IsPLApplicable == true)
                        employee.RemainingPaidLeave--;
                    break;

                case "CL":
                    if (employee.IsCLApplicable == true)
                        employee.RemainingCasualLeave--;
                    break;

                case "FL":
                    if (employee.IsFLApplicable == true)
                        employee.RemainingFestivalLeave--;
                    break;
            }

            // ✅ Total remaining leave based only on applicable types
            employee.TotalRemainingLeave =
                (employee.IsPLApplicable == true ? (employee.RemainingPaidLeave ?? 0) : 0) +
                (employee.IsCLApplicable == true ? (employee.RemainingCasualLeave ?? 0) : 0) +
                (employee.IsFLApplicable == true ? (employee.RemainingFestivalLeave ?? 0) : 0);
        }


        private void AddBackLeave(Employee employee, string leaveType)
        {
            switch (leaveType)
            {
                case "PL":
                    if (employee.IsPLApplicable == true)
                        employee.RemainingPaidLeave++;
                    break;

                case "CL":
                    if (employee.IsCLApplicable == true)
                        employee.RemainingCasualLeave++;
                    break;

                case "FL":
                    if (employee.IsFLApplicable == true)
                        employee.RemainingFestivalLeave++;
                    break;
            }

            // ✅ Total remaining leave based only on applicable types
            employee.TotalRemainingLeave =
                (employee.IsPLApplicable == true ? (employee.RemainingPaidLeave ?? 0) : 0) +
                (employee.IsCLApplicable == true ? (employee.RemainingCasualLeave ?? 0) : 0) +
                (employee.IsFLApplicable == true ? (employee.RemainingFestivalLeave ?? 0) : 0);
        }
       
        private void ProcessLeaveChange(
                Employee employee,
                int empId,
                string empCode,
                string? oldLeaveType,
                string? newLeaveType,
                DateTime leaveDate)
        {
            // CASE 1: Leave Added
            if (oldLeaveType == null && newLeaveType != null)
            {
                DeductLeave(employee, newLeaveType);

                InsertLeaveTransaction(employee, empId, empCode, newLeaveType, leaveDate, -1);
                return;
            }

            // CASE 2: Leave Removed
            if (oldLeaveType != null && newLeaveType == null)
            {
                AddBackLeave(employee, oldLeaveType);
                InsertLeaveTransaction(employee, empId, empCode, oldLeaveType, leaveDate, +1);
                return;
            }

            // CASE 3: Leave Changed
            if (oldLeaveType != null && newLeaveType != null && oldLeaveType != newLeaveType)
            {
                // Reverse old leave
                AddBackLeave(employee, oldLeaveType);
                InsertLeaveTransaction(employee, empId, empCode, oldLeaveType, leaveDate, +1);

                // Apply new leave
                DeductLeave(employee, newLeaveType);
                InsertLeaveTransaction(employee, empId, empCode, newLeaveType, leaveDate, -1);

                return;
            }
        }



        private decimal GetTotalRemainingLeave(Employee employee)
        {
            return (employee.IsPLApplicable == true? (decimal)employee.RemainingPaidLeave : 0)
                 + (employee.IsCLApplicable == true ? (decimal)employee.RemainingCasualLeave : 0)
                 + (employee.IsFLApplicable == true ? (decimal)employee.RemainingFestivalLeave : 0);
        }

        private void InsertLeaveTransaction(
            Employee employeeData,
            int empId,
            string empCode,
            string leaveType,
            DateTime leaveDate,
            int leaveSign)
        {
            decimal totalRemaining = GetTotalRemainingLeave(employeeData);

            bool hasInvalidLeave =
                (employeeData.IsPLApplicable == true && (employeeData.RemainingPaidLeave ?? 0) < 0) ||
                (employeeData.IsCLApplicable == true && (employeeData.RemainingCasualLeave ?? 0) < 0) ||
                (employeeData.IsFLApplicable == true && (employeeData.RemainingFestivalLeave ?? 0) < 0) ||
                totalRemaining < 0;

            // ❌ Do not insert if any applicable leave is negative
            if (hasInvalidLeave || leaveType == "" || leaveType == null)
                return;

            // ✅ Insert transaction
            var tx = new EmployeeLeaveTransaction
            {
                EmpId = empId,
                EmpCode = empCode,
                LeaveType = leaveSign == -1 ? "-" + leaveType : "+" + leaveType,
                LeaveTakenOn = leaveDate.Date,
                Remarks = leaveSign == -1 ? "Leave deducted" : "Leave added",
                TotalRemainingLeave = totalRemaining,
                RemainingPaidLeave = employeeData.RemainingPaidLeave ?? 0,
                RemainingCasualLeave = employeeData.RemainingCasualLeave ?? 0,
                RemainingFestivalLeave = employeeData.RemainingFestivalLeave ?? 0,
                CreatedBy = _appUserService.UserId,
                CreatedDate = DateTime.Now,
                IsDeleted = false,
                IsActive = true
            };

            _context.EmployeeLeaveTransactions.Add(tx);
        }

        private int UpdateMonthlyAttendanceByAdmin(int empId, string empCode, string month, int monthNumber, int year)
        {
            //if (string.IsNullOrEmpty(attendance.OutTime))
            //    return 0;

            //var month = attendance.AttendanceDate.ToString("MMMM");
            //int monthNumber = attendance.AttendanceDate.Month;
            //int year = attendance.AttendanceDate.Year;

            decimal totalDays = DateTime.DaysInMonth(year, monthNumber);
            //decimal offDays = 0;
            //decimal holidayCount = 0;
            decimal workDays = 0;

            // Get holiday list
            var holidays = GetNationalHolidays(year);

            // 🧮 Step 1: Calculate Off + Holidays
            //for (int day = 1; day <= totalDays; day++)
            //{
            //    var date = new DateTime(year, monthNumber, day);
            //    if (date.DayOfWeek == DayOfWeek.Sunday)
            //        offDays++;

            //    if (holidays.Any(h => h.Date == date.Date))
            //        holidayCount++;
            //}

            //decimal totalOffDays = offDays + holidayCount;
            //decimal totalOffDays = offDays; //holdiay not considered as off day
            // workDays = totalDays - totalOffDays;
            workDays = totalDays;
            // 🧮 Step 2: Get Monthly Record or Create New
            var monthlyAttendance = _context.EmployeeAttendances
                .FirstOrDefault(m => m.EmpCode == empCode && m.Month == month && m.Year == year && m.IsActive);

            if (monthlyAttendance == null)
            {
                monthlyAttendance = new EmployeeAttendance
                {
                    EmpId = empId,
                    EmpCode = empCode,
                    Month = month,
                    Year = year,
                    TotalDays = totalDays,
                    CreatedBy = _appUserService.UserId,
                    CreatedDate = DateTime.Now,
                    IsActive = true
                };
                _context.EmployeeAttendances.Add(monthlyAttendance);
            }

            // 🧮 Step 3: Collect counts from EmployeeAttendanceDaily (no incrementing in loop)
            var dailyAttendances = _context.EmployeeAttendanceDaily
                .Where(d => d.EmpCode == empCode && d.AttendanceDate.Month == monthNumber && d.AttendanceDate.Year == year && d.IsActive)
                .ToList();

            //int prsCount = dailyAttendances.Count(d => d.AttendanceStatus == "Present");

            decimal prsCount = dailyAttendances.Count(d => d.AttendanceStatus == "Present")
                 + (dailyAttendances.Count(d => d.AttendanceStatus == "HalfDay") * 0.5m);
            //+ dailyAttendances.Count(d => d.AttendanceStatus == "NH/P");

            decimal absCount = dailyAttendances.Count(d => d.AttendanceStatus == "Absent") +
                (dailyAttendances.Count(d => d.AttendanceStatus == "HalfDay") * 0.5m);

            int offCount = dailyAttendances.Count(d => d.AttendanceStatus == "Off");
            int leaveCount = dailyAttendances.Count(d => d.AttendanceStatus == "Leave");

            int nhPrsCount = dailyAttendances.Count(d => d.AttendanceStatus == "NH/P");

            int nhAbsCount = dailyAttendances.Count(d => d.AttendanceStatus == "NH/A");

            //int nhCount = 0;           
            //    for (int day = 1; day <= totalDays; day++)
            //    {
            //        var date = new DateTime(year, monthNumber, day);                 
            //        if (holidays.Any(h => h.Date == date.Date))
            //        {
            //            nhCount++;
            //        }                        
            //    }            

            // ✅ Step 5: Update Monthly Record Once
            monthlyAttendance.TotalDays = totalDays;
            monthlyAttendance.OffDays = offCount;
            monthlyAttendance.WorkDays = prsCount + leaveCount + (nhPrsCount * 2) + nhAbsCount;//no of days for that payment to be made.
            monthlyAttendance.PrsDays = prsCount;
            //monthlyAttendance.AbsDays = workDays - prsCount;

            monthlyAttendance.AbsDays = absCount;
            monthlyAttendance.ExtraDays = 0; // if applicable

            monthlyAttendance.UpdatedBy = _appUserService.UserId;
            monthlyAttendance.UpdatedDate = DateTime.Now;

            return _context.SaveChanges();
        }



        //private int UpdateMonthlyAttendanceByAdmin(int empId, string empCode, EmployeeAttendanceDaily attendance)
        //{
        //    if (string.IsNullOrEmpty(attendance.OutTime))
        //        return 0;

        //    var month = attendance.AttendanceDate.ToString("MMMM");
        //    int monthNumber = attendance.AttendanceDate.Month;
        //    int year = attendance.AttendanceDate.Year;

        //    decimal workDays = 0;
        //    decimal totalOffDays = 0;
        //    decimal offDays = 0;
        //    decimal holidayCount = 0;

        //   decimal totalDays =0;
        //   var holidays =new List<DateTime>();

        //    // Step 1: Get or Create Monthly Record for the employee and the month
        //    var monthlyAttendance = _context.EmployeeAttendances
        //        .FirstOrDefault(m => m.EmpCode == empCode && m.Month == month && m.Year == year && m.IsActive);

        //    if (monthlyAttendance == null)
        //    {
        //        // Create new record if not found
        //        monthlyAttendance = new EmployeeAttendance
        //        {
        //            EmpId = empId,
        //            EmpCode = empCode,
        //            Month = month,
        //            Year = year,
        //            TotalDays = DateTime.DaysInMonth(year, monthNumber),
        //            PrsDays = 0,  // Initialize present days
        //            AbsDays = 0,  // Initialize absent days
        //            ExtraDays = 0,
        //            OffDays = 0,
        //            WorkDays = 0,  // Will calculate workdays
        //            CreatedBy = _appUserService.UserId,
        //            CreatedDate = DateTime.Now,
        //            IsActive = true
        //        };

        //        _context.EmployeeAttendances.Add(monthlyAttendance);

        //        // Step 2: Calculate holidays, weekends, and workdays
        //         totalDays = DateTime.DaysInMonth(year, monthNumber);
        //         holidays = GetNationalHolidays(year);


        //        // Loop to calculate off days and holidays for the month
        //        for (int day = 1; day <= totalDays; day++)
        //        {
        //            var date = new DateTime(year, monthNumber, day);

        //            if (date.DayOfWeek == DayOfWeek.Sunday)
        //                offDays++;

        //            if (holidays.Any(h => h.Date == date.Date))
        //                holidayCount++;
        //        }

        //        totalOffDays = offDays + holidayCount;
        //        workDays = totalDays - totalOffDays;

        //        monthlyAttendance.OffDays = totalOffDays;
        //        monthlyAttendance.WorkDays = workDays;
        //    }



        //    // Step 3: Process daily attendance records and update monthly attendance
        //    var dailyAttendances = _context.EmployeeAttendanceDaily
        //        .Where(d => d.EmpCode == empCode && d.AttendanceDate.Month == monthNumber && d.AttendanceDate.Year == year && d.IsActive)
        //        .ToList();

        //    foreach (var dailyRecord in dailyAttendances)
        //    {
        //        // Mark Present or Absent based on attendance status
        //        switch (dailyRecord.AttendanceStatus)
        //        {
        //            case "Present":
        //                monthlyAttendance.PrsDays += 1;
        //                break;
        //            case "Absent":
        //                monthlyAttendance.AbsDays += 1;
        //                break;
        //            case "Off":
        //                monthlyAttendance.OffDays += 1;
        //                break;
        //            case "Leave":
        //                // Adjust based on leave types if needed, or treat it as "Absent" for now
        //                monthlyAttendance.AbsDays += 1;
        //                break;
        //                // You can add more cases if needed (like "Half-day", "Sick", etc.)
        //        }
        //    }

        //    // Step 4: Dynamically handle missing days for Absent (real-time salary processing)
        //    // If the day doesn't exist in the daily attendance, treat it as absent
        //    var daysProcessed = dailyAttendances.Select(d => d.AttendanceDate.Day).ToList();

        //    // Loop over all days in the month to see if any day is missing
        //    for (int day = 1; day <= totalDays; day++)
        //    {
        //        var date = new DateTime(year, monthNumber, day);

        //        // If attendance record doesn't exist for this day, mark it as absent (unless it's off or holiday)
        //        if (!daysProcessed.Contains(day) && !holidays.Any(h => h.Date == date.Date) && date.DayOfWeek != DayOfWeek.Sunday)
        //        {
        //            monthlyAttendance.AbsDays += 1;
        //        }
        //    }

        //    // Step 5: Save changes to the database
        //    monthlyAttendance.UpdatedBy = _appUserService.UserId;
        //    monthlyAttendance.UpdatedDate = DateTime.Now;

        //    var res = _context.SaveChanges();
        //    return res;
        //}


        #region Leave management
        public async Task<EmployeeLeaveDTO> GetEmployeeLeaveData(string userCode)
        {
            var id = await _context.Employees.Where(e => e.EmpCode == userCode).Select(e => e.Id).FirstOrDefaultAsync();
            if (id == 0)
                throw new BadRequestException($"Employee not found for the given Employee Code: {userCode}");

            var employee = await _context.Employees
                .Where(w => w.IsActive == true)
                .Select(s => new EmployeeLeaveDTO()
                {
                    Id = s.Id,
                    EmpCode = s.EmpCode,
                    EmpName = s.EmpName,
                    IsProfileCompleted = s.IsProfileCompleted,
                    IsProfileApproved = s.IsProfileApproved,
                    IsLeaveApplicable = s.LeaveInd,
                    IsPLApplicable = s.IsLeaveApplicable,
                    IsCLApplicable = s.IsCLApplicable,
                    IsFLApplicable = s.IsFLApplicable,
                    TotalRemainingLeave = s.TotalRemainingLeave,
                    RemainingPaidLeave = s.RemainingPaidLeave,
                    RemainingCasualLeave = s.RemainingCasualLeave,
                    RemainingFestivalLeave = s.RemainingFestivalLeave,
                })
                .FirstOrDefaultAsync(e => e.EmpCode == userCode);

            if (employee == null)
                throw new BadRequestException($"Employee not found for the given Employee Code: {userCode}");

            return employee;
        }

        #endregion



        #region Employee Other Document upload
        //upload employee offer letter,experience letter etc.,
        public async Task<ApiResult<string>> UploadEmployeeDocumentAttachemnt(EmpDocumentUploadAttchmentDTO model)
        {
            ApiResult<string> result = new ApiResult<string> { Data = null, IsSuccessful = false };
            if (model == null)
            {
                result.Message = "No data found to save .Plese try again.";
                return (result);
            }
            if (model != null)
            {
                var employee = await _context.Employees.Where(w => w.EmpCode == model.EmpCode && w.IsActive == true).FirstOrDefaultAsync();
                if (employee == null)
                {
                    result.Message = $"Employee code '{model.EmpCode}' was not found or the employee is inactive. Please contact the administrator.";
                    return (result);
                }
                var user = await _appUserService.GetUserAsync();
                // ⬇️ File saving modified to use EmpCode as folder and naming convention
                var webRoot = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
                var empCodeFolder = Path.Combine(webRoot, "employee-attachments", model.EmpCode?.Trim());

                if (!Directory.Exists(empCodeFolder))
                {
                    Directory.CreateDirectory(empCodeFolder);
                    _logger.LogInformation("Created folder path: {Path}", empCodeFolder);
                }

                async Task<string?> SaveFileAsync(IFormFile? file, string prefix)
                {
                    try
                    {
                        if (file == null || file.Length == 0) return null;

                        var sanitizedFileName = Path.GetFileName(file.FileName).Replace(" ", "_");
                        var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");
                        var fileName = $"{model.EmpCode.Replace(" ", "")?.Trim()}_{prefix}_{timestamp}_{sanitizedFileName}";
                        var filePath = Path.Combine(empCodeFolder, fileName);

                        using var stream = new FileStream(filePath, FileMode.Create);
                        await file.CopyToAsync(stream);

                        return $"employee-attachments/{employee.EmpCode?.Trim()}/{fileName}".Replace("\\", "/");
                    }
                    catch (Exception e)
                    {
                        _logger.LogInformation("SaveFileAsync", e);
                    }
                    return null;

                }
                          
                if (model.OtherDocs != null && model.OtherDocs.Any())
                {
                    employee.EmployeeDocuments = new List<EmployeeDocument>();

                    foreach (var doc in model.OtherDocs)
                    {
                        try
                        {                                                
                            var path = await SaveFileAsync(doc.Docs, "doc");
                            if (path != null)
                            {
                                employee.EmployeeDocuments.Add(new EmployeeDocument
                                {
                                    DocumentMasterId = doc.DocumentMasterId,
                                    FileName = Path.GetFileName(path),
                                    FilePath = path,
                                    EmployeeId = employee.Id,
                                    EmpCode = employee.EmpCode,
                                    IsActive = true,
                                    CreatedBy = user.Id,
                                    CreatedDate = DateTime.Now,
                                    IsVisible = true
                                });
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "Skipping file {FileName} due to error", doc.Docs.FileName);
                        }
                    }
                }
            }

            var res = await _context.SaveChangesAsync();
            if (res > 0)
            {
                result.Message = $"Documents uploaded succesfully for emp:{model.EmpCode}.";
                result.IsSuccessful = true;
                result.Data = null;
            }
            else { result.Message = $"Unable to save documents uploaded for emp:{model.EmpCode}. Please try again."; }
            return result;

        }
        #endregion


        public static List<DateTime> GetNationalHolidays(int year)
        {
            // Calculate movable holidays if needed (for now, some static + lunar placeholders)
            return new List<DateTime>
            {
                //new DateTime(year, 1, 1),   // New Year's Day
                //new DateTime(year, 1, 14),  // Makar Sankranti / Pongal
                new DateTime(year, 1, 26),  // Republic Day

                //new DateTime(year, 3, 1),   // Maha Shivratri (approx)
                //new DateTime(year, 3, 17),  // Holi (approx)
                //new DateTime(year, 3, 30),  // Good Friday (approx)

                ////new DateTime(year, 4, 14),  // Ambedkar Jayanti / Baisakhi / Tamil New Year
                //new DateTime(year, 4, 18),  // Ram Navami (approx)

                new DateTime(year, 5, 1),   // Labour Day

                // Eid dates are approximate, should ideally come from API or DB
                //new DateTime(year, 6, 6),   // Eid al-Fitr (tentative)
                //new DateTime(year, 7, 6),   // Bakrid / Eid al-Adha (tentative)

                new DateTime(year, 8, 15),  // Independence Day
               // new DateTime(year, 8, 19),  // Raksha Bandhan (approx)
               // new DateTime(year, 8, 27),  // Janmashtami (approx)

                //new DateTime(year, 9, 6),   // Ganesh Chaturthi (approx)

                new DateTime(year, 10, 2),  // Gandhi Jayanti
                //new DateTime(year, 10, 11), // Dussehra (approx)
                //new DateTime(year, 10, 20), // Eid-e-Milad (approx)
                //new DateTime(year, 10, 29), // Diwali (approx)
                //new DateTime(year, 10, 31), // Bhai Dooj (approx)

                //new DateTime(year, 11, 20), // Guru Nanak Jayanti (approx)
                //new DateTime(year, 12, 25), // Christmas
            };
        }


        #region upload employee authorized document

        //upload employee offer letter,experience letter etc.,

        public async Task<ApiResult<string>> UploadEmpAuthDocument(EmpDocumentUploadAttchmentDTO model)
        {
            ApiResult<string> result = new ApiResult<string> { Data = null, IsSuccessful = false };

            if (model == null)
            {
                result.Message = "No data found to save. Please try again.";
                return result;
            }

            var employee = await _context.Employees
                .Where(w => w.EmpCode == model.EmpCode && w.IsActive == true)
                .FirstOrDefaultAsync();

            if (employee == null)
            {
                result.Message = $"Employee code '{model.EmpCode}' was not found or the employee is inactive. Please contact the administrator.";
                return result;
            }

            var user = await _appUserService.GetUserAsync();

            // ================== FOLDER LOGIC ==================
            var webRoot = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");

            // Employee folder
            var empCodeFolder = Path.Combine(webRoot, "employee-attachments", model.EmpCode?.Trim());

            // AuthDocument subfolder
            var authDocumentFolder = Path.Combine(empCodeFolder, "AuthDocument");

            // Ensure employee folder exists
            if (!Directory.Exists(empCodeFolder))
            {
                Directory.CreateDirectory(empCodeFolder);
                //_logger.LogInformation("Created employee folder: {Path}", empCodeFolder);
            }

            // Ensure AuthDocument folder exists
            if (!Directory.Exists(authDocumentFolder))
            {
                Directory.CreateDirectory(authDocumentFolder);
                //_logger.LogInformation("Created AuthDocument folder: {Path}", authDocumentFolder);
            }
            // ==================================================

            // ================== FILE SAVE METHOD ==================
            async Task<string?> SaveFileAsync(IFormFile? file, string prefix)
            {
                try
                {
                    if (file == null || file.Length == 0)
                        return null;

                    var sanitizedFileName = Path.GetFileName(file.FileName).Replace(" ", "_");
                    var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");

                    var fileName = $"{model.EmpCode?.Trim()}_{prefix}_{timestamp}_{sanitizedFileName}";
                    var filePath = Path.Combine(authDocumentFolder, fileName);

                    using var stream = new FileStream(filePath, FileMode.Create);
                    await file.CopyToAsync(stream);

                    // Relative path saved in DB
                    return $"employee-attachments/{employee.EmpCode?.Trim()}/AuthDocument/{fileName}"
                            .Replace("\\", "/");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "SaveFileAsync failed");
                    return null;
                }
            }
            // ======================================================

            if (model.OtherDocs != null && model.OtherDocs.Any())
            {
                employee.EmployeeDocuments = new List<EmployeeDocument>();

                foreach (var doc in model.OtherDocs)
                {
                    try
                    {
                        var path = await SaveFileAsync(doc.Docs, "authdoc");

                        if (!string.IsNullOrEmpty(path))
                        {
                            employee.EmployeeDocuments.Add(new EmployeeDocument
                            {
                                DocumentMasterId = doc.DocumentMasterId,
                                FileName = Path.GetFileName(path),
                                FilePath = path,
                                EmployeeId = employee.Id,
                                EmpCode = employee.EmpCode,
                                IsActive = true,
                                CreatedBy = user.Id,
                                CreatedDate = DateTime.Now,
                                IsVisible = true
                            });
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Skipping file {FileName} due to error", doc?.Docs?.FileName);
                    }
                }
            }

            var res = await _context.SaveChangesAsync();

            if (res > 0)
            {
                result.Message = $"Documents uploaded successfully for emp: {model.EmpCode}.";
                result.IsSuccessful = true;
                result.Data = null;
            }
            else
            {
                result.Message = $"Unable to save documents uploaded for emp: {model.EmpCode}. Please try again.";
            }

            return result;
        }



        //public async Task<ApiResult<string>> UploadEmpAuthDocument(EmpDocumentUploadAttchmentDTO model)
        //{
        //    ApiResult<string> result = new ApiResult<string> { Data = null, IsSuccessful = false };
        //    if (model == null)
        //    {
        //        result.Message = "No data found to save .Plese try again.";
        //        return (result);
        //    }
        //    if (model != null)
        //    {
        //        var employee = await _context.Employees.Where(w => w.EmpCode == model.EmpCode && w.IsActive == true).FirstOrDefaultAsync();
        //        if (employee == null)
        //        {
        //            result.Message = $"Employee code '{model.EmpCode}' was not found or the employee is inactive. Please contact the administrator.";
        //            return (result);
        //        }
        //        var user = await _appUserService.GetUserAsync();
        //        // ⬇️ File saving modified to use EmpCode as folder and naming convention
        //        var webRoot = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
        //        var empCodeFolder = Path.Combine(webRoot, "employee-attachments", model.EmpCode?.Trim());

        //        if (!Directory.Exists(empCodeFolder))
        //        {
        //            Directory.CreateDirectory(empCodeFolder);
        //            _logger.LogInformation("Created folder path: {Path}", empCodeFolder);
        //        }

        //        async Task<string?> SaveFileAsync(IFormFile? file, string prefix)
        //        {
        //            try
        //            {
        //                if (file == null || file.Length == 0) return null;

        //                var sanitizedFileName = Path.GetFileName(file.FileName).Replace(" ", "_");
        //                var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");
        //                var fileName = $"{model.EmpCode.Replace(" ", "")?.Trim()}_{prefix}_{timestamp}_{sanitizedFileName}";
        //                var filePath = Path.Combine(empCodeFolder, fileName);

        //                using var stream = new FileStream(filePath, FileMode.Create);
        //                await file.CopyToAsync(stream);

        //                return $"employee-attachments/{employee.EmpCode?.Trim()}/{fileName}".Replace("\\", "/");
        //            }
        //            catch (Exception e)
        //            {
        //                _logger.LogInformation("SaveFileAsync", e);
        //            }
        //            return null;

        //        }

        //        if (model.OtherDocs != null && model.OtherDocs.Any())
        //        {
        //            employee.EmployeeDocuments = new List<EmployeeDocument>();

        //            foreach (var doc in model.OtherDocs)
        //            {
        //                try
        //                {
        //                    var path = await SaveFileAsync(doc.Docs, "doc");
        //                    if (path != null)
        //                    {
        //                        employee.EmployeeDocuments.Add(new EmployeeDocument
        //                        {
        //                            DocumentMasterId = doc.DocumentMasterId,
        //                            FileName = Path.GetFileName(path),
        //                            FilePath = path,
        //                            EmployeeId = employee.Id,
        //                            EmpCode = employee.EmpCode,
        //                            IsActive = true,
        //                            CreatedBy = user.Id,
        //                            CreatedDate = DateTime.Now
        //                        });
        //                    }
        //                }
        //                catch (Exception ex)
        //                {
        //                    _logger.LogWarning(ex, "Skipping file {FileName} due to error", doc.Docs.FileName);
        //                }
        //            }
        //        }
        //    }

        //    var res = await _context.SaveChangesAsync();
        //    if (res > 0)
        //    {
        //        result.Message = $"Documents uploaded succesfully for emp:{model.EmpCode}.";
        //        result.IsSuccessful = true;
        //        result.Data = null;
        //    }
        //    else { result.Message = $"Unable to save documents uploaded for emp:{model.EmpCode}. Please try again."; }
        //    return result;

        //}

        #endregion


        // Method to check if the user's location is within the allowed range (5km)
        private bool IsUserWithinRange(double userLat, double userLon)
        {
            double distance = GetDistanceFromLatLonInKm(userLat, userLon, OfficeLatitude, OfficeLongitude);
            return distance <= MaxDistanceKm;
        }

        // Haversine formula to calculate the distance in kilometers between two lat/lon points
        private double GetDistanceFromLatLonInKm(double lat1, double lon1, double lat2, double lon2)
        {
            double R = 6371; // Radius of Earth in km
            double dLat = Deg2Rad(lat2 - lat1);
            double dLon = Deg2Rad(lon2 - lon1);
            double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                       Math.Cos(Deg2Rad(lat1)) * Math.Cos(Deg2Rad(lat2)) *
                       Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
            double c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
            double d = R * c; // Distance in km
            return d;
        }

        // Converts degrees to radians
        private double Deg2Rad(double deg)
        {
            return deg * (Math.PI / 180);
        }



    }
}
