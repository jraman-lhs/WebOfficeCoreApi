using LHS_WEB_API.Data;
using LHS_WEB_API.Interface;
using LHS_WEB_API.Models.ViewModel;
using Microsoft.AspNetCore.Identity;

namespace LHS_WEB_API.InterfaceServices
{
    public class ProTaxMasterService :IProTaxMasterService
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
        public ProTaxMasterService(ApplicationDbContext context,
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

        public Task<ViewModel.ApiResult> AddProfessionalTaxMasterAsync(List<ViewModel.SalaryMasterDTO> models)
        {
            throw new NotImplementedException();
        }

        public Task<ViewModel.ApiResult> DeleteProfessionalTaxMasterAsync(List<ViewModel.SalaryMasterDTO> models)
        {
            throw new NotImplementedException();
        }

        public Task<ViewModel.ApiResult<ViewModel.PagedResult<ViewModel.SalaryMasterDTO>>> GetProfessionalTaxMasterListAsync(int? deptId, string month, int year, int pageNumber, int pageSize, string searchName, string searchSalType, string searchRate)
        {
            throw new NotImplementedException();
        }

        public Task<ViewModel.ApiResult> UpdateProfessionalTaxMasterAsync(List<ViewModel.SalaryMasterDTO> models)
        {
            throw new NotImplementedException();
        }
    }
}
