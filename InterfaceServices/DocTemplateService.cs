using LHS_WEB_API.Data;
using LHS_WEB_API.Interface;
using LHS_WEB_API.Models.ViewModel;
using Microsoft.AspNetCore.Identity;
using static LHS_WEB_API.Models.TableModel.TableModel;
using Microsoft.EntityFrameworkCore;
using static LHS_WEB_API.Models.ViewModel.ViewModel;

namespace LHS_WEB_API.InterfaceServices
{
    public class DocTemplateService :IDocTemplateService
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
        public DocTemplateService(ApplicationDbContext context,
                                   ILogger<EmployeeService> logger,
                                   UserManager<ApplicationUser> userManager,
                                   RoleManager<IdentityRole> roleManager,
                                   IHttpContextAccessor httpContextAccessor,
                                   IWebHostEnvironment env,
                                   ICurrentUserService appUserService,
                                   IEmailService emailService,
                                   IConfiguration configuration)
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
        }

        // Save template
        public async Task<DocumentTemplateMaster> SaveTemplateAsync(DocumentTemplateMasterDTO templateDto)
        {
            // Map DTO to entity
            var template = new DocumentTemplateMaster
            {
                Name = templateDto.Name ?? "Template", // default if null
                DocumentContent = templateDto.DocumentContent,
                CreatedBy = _appUserService.UserId,
                CreatedDate = DateTime.Now,
                IsActive = true
            };

            _context.DocumentTemplateMasters.Add(template);
            await _context.SaveChangesAsync();
            return template;
        }

        // Get latest template
        public async Task<DocumentTemplateMaster?> GetLatestTemplateAsync()
        {
            return await _context.DocumentTemplateMasters.Where(t => t.IsActive == true)
                                                        .OrderByDescending(t => t.CreatedDate)
                                                        .FirstOrDefaultAsync();
        }

        // Generate document with placeholders replaced
        public async Task<DocumentTemplateMaster?> GenerateDocumentForEmployeeAsync(int employeeId)
        {
            var employee = await _context.Employees.FindAsync(employeeId);
            var template = await GetLatestTemplateAsync();

            if (employee == null || template == null)
                return null;

            var content = template.DocumentContent;

            var placeholders = new Dictionary<string, string>
            {
                { "EmpName", employee.EmpName },
                { "EmpCode", employee.EmpCode },
                { "CTC", employee.CTCAmount.ToString() },
                { "JoiningDate", employee.DOJ.HasValue ? employee.DOJ.Value.ToString("dd/MM/yyyy") : "" },
                { "ProfilePic", employee.ImagePath } // base64 or URL
            };

            foreach (var ph in placeholders)
            {
                content = content.Replace($"{{{{{ph.Key}}}}}", ph.Value);
            }

            return new DocumentTemplateMaster
            {
                Id = template.Id,
                Name = template.Name,
                DocumentContent = content,
                CreatedDate = template.CreatedDate
            };
        }    
}
}
