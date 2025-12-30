using Hangfire;
using Hangfire.Dashboard.BasicAuthorization;
using LHS_WEB_API.Data;
using LHS_WEB_API.Helper;
using LHS_WEB_API.Interface;
using LHS_WEB_API.InterfaceServices;
using LHS_WEB_API.Middlewares;
using LHS_WEB_API.Models.ViewModel;
using LHS_WEB_API.SchedularJobs.DocumentExpiryJobs;
using LHS_WEB_API.SchedularJobs.HangFireService;
using LHS_WEB_API.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using System.Text;
using static LHS_WEB_API.Models.ViewModel.ViewModel;



var builder = WebApplication.CreateBuilder(args);
var hangfireUser = builder.Configuration["Hangfire:Dashboard:Username"];
var hangfirePass = builder.Configuration["Hangfire:Dashboard:Password"];
// Configure Serilog
Log.Logger = new LoggerConfiguration()
    .WriteTo.File("Logs/app-log-.txt", rollingInterval: RollingInterval.Day)
    .MinimumLevel.Information()
    .Enrich.FromLogContext()
    .CreateLogger();
builder.Host.UseSerilog();
// Add services to the container
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection("EmailSettings"));
builder.Services.AddTransient<IEmailService, EmailService>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
builder.Services.AddTransient<IEmployeeService, EmployeeService>();
builder.Services.AddTransient<IAppServices, AppService>();


builder.Services.AddTransient<IAttendanceService, AttendanceService>();
builder.Services.AddTransient<ISalaryProcessService, SalaryProcessService>();

builder.Services.AddTransient<ISpecialAllowanceService, SpecialAllowanceService>();
builder.Services.AddTransient<ISalaryAdjustmentService, SalaryAdjustmentService>();

builder.Services.AddTransient<ISalaryMasterService, SalaryMasterService>();

builder.Services.AddTransient<IDoWoMaster, DoWoMasterService>();

builder.Services.AddTransient<IOrderBillingService, OrderBillingService>();

builder.Services.AddTransient<IBillingAdviceService, BillingAdviceService>();

builder.Services.AddTransient<IDocTemplateService, DocTemplateService>();
builder.Services.AddScoped<PdfService>();


builder.Services.AddMemoryCache();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});


builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"));
});
builder.Services.AddDbContext<PrdDbContext>(options =>
{
    options.UseSqlServer(builder.Configuration.GetConnectionString("PrdConnection"));
});

builder.Services.AddIdentityCore<ApplicationUser>(options =>
{
    options.User.RequireUniqueEmail = false;
    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = true;
    options.SignIn.RequireConfirmedEmail = true;
})
.AddRoles<IdentityRole>()
.AddRoleManager<RoleManager<IdentityRole>>()
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddSignInManager<SignInManager<ApplicationUser>>()
.AddUserManager<UserManager<ApplicationUser>>()
.AddDefaultTokenProviders();
builder.Services.Configure<DataProtectionTokenProviderOptions>(options =>
{
    options.TokenLifespan = TimeSpan.FromDays(30);
});

//builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
//.AddJwtBearer(options =>
//{
//    options.TokenValidationParameters = new TokenValidationParameters
//    {
//        ValidateIssuerSigningKey = true,
//        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["JWT:Key"])),
//        ValidateIssuer = true,
//        ValidateAudience = false
//    };
//});

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["JWT:Key"])),

        ValidateIssuer = true,
        ValidIssuer = builder.Configuration["JWT:Issuer"], 

        ValidateAudience = true, 
        ValidAudience = builder.Configuration["JWT:Audience"],

        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero
    };
});


builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("RequireUserRole", policy => policy.RequireRole("User"));
    options.AddPolicy("RequireAdminRole", policy => policy.RequireRole("Admin"));
    options.AddPolicy("RequireSuperAdminRole", policy => policy.RequireRole("SuperAdmin"));
    options.AddPolicy("RequireEmployeeRole", policy => policy.RequireRole("Employee"));
    options.AddPolicy("ManageUsersPolicy", policy =>
       policy.RequireRole("Admin", "SuperAdmin"));
});


builder.Services.AddScoped<JWTService>();

builder.Services.AddHangfire(config =>
{
    config.UseSqlServerStorage(
        builder.Configuration.GetConnectionString("DefaultConnection"));
});

builder.Services.AddHangfireServer(options =>
{
    options.WorkerCount = 1; 
});

builder.Services.AddHostedService<HangfireJobStartup>();

var app = builder.Build();

app.UseMiddleware<ExceptionMiddleware>();
await SeedData.SeedRolesAndSuperAdminAsync(app);

// Middleware
//if (app.Environment.IsDevelopment())
//{
//    app.UseSwagger();
//    app.UseSwaggerUI();
//}
app.UseStaticFiles();
app.UseSwagger();
app.UseSwaggerUI();
app.UseHttpsRedirection();

app.UseCors("AllowAll");

app.UseAuthentication();
app.UseAuthorization();
app.UseHangfireDashboard("/hangfire", new DashboardOptions
{
    Authorization = new[]
    {
        new BasicAuthAuthorizationFilter(
            new BasicAuthAuthorizationFilterOptions
            {
                RequireSsl = false,        // true in production
                SslRedirect = false,
                LoginCaseSensitive = true,
                Users = new[]
                {
                    new BasicAuthAuthorizationUser
                    {
                        Login = hangfireUser,
                        PasswordClear = hangfirePass
                    }
                }
            })
    }
});
app.MapControllers();

app.Run();





