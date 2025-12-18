using LHS_WEB_API.Models.ViewModel;
using Microsoft.AspNetCore.Identity;

namespace LHS_WEB_API.Helper
{
    public static class SeedData
    {
        public static async Task SeedRolesAndSuperAdminAsync(IApplicationBuilder app)
        {
            using var scope = app.ApplicationServices.CreateScope();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

            string[] roles = { "User", "Admin", "SuperAdmin", "Employee" };

            // Create roles if they don't exist
            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }

            // 1. SuperAdmin
            //await CreateUserWithRole(userManager, "sudhanshukr@lhsindia.com", "Super@1234", "Super", "Admin", new[] { "SuperAdmin", "Admin" });

            // 2. Admin
            await CreateUserWithRole(userManager, "sudhanshukr@lhsindia.com", "Admin@1234", "Admin", "Admin", new[] { "Admin" });

            // 3. User
            //await CreateUserWithRole(userManager, "sudhanshukr@lhsindia2.com", "User@1234", "Test", "User", new[] { "User" });

            // 4. Employees
            // await CreateUserWithRole(userManager, "sudhanshukumarsaw@gmail.com", "Emp@1234", "Sudhanshu Kr", "Employee", new[] { "Employee" });

            await CreateUserWithRole(userManager, "abcd@lhsindia.com", "Neha@1234", "Neha", "Prasad", new[] { "Admin" });


        }

        private static async Task CreateUserWithRole(UserManager<ApplicationUser> userManager, string email, string password, string firstName, string lastName, string[] roles)
        {
            var user = await userManager.FindByEmailAsync(email);
            if (user == null)
            {
                var newUser = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true,
                    FirstName = firstName,
                    LastName = lastName,
                    IsActive = true,
                    IsDeleted = false,
                    CreatedAt = DateTime.Now,
                    CreatedBy = "Identity DB"
                };

                var result = await userManager.CreateAsync(newUser, password);
                if (result.Succeeded)
                {
                    await userManager.AddToRolesAsync(newUser, roles);
                }
            }
        }
    }
}
