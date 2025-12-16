using CPhoneS.Models;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System;

namespace CPhoneS
{
    public class Startup
    {
        public Startup(IConfiguration configuration)
        {
            Configuration = configuration;
        }

        public IConfiguration Configuration { get; }

        public void ConfigureServices(IServiceCollection services)
        {
            services.AddControllersWithViews();

            // Kết nối tới SQL Server
            services.AddDbContext<CPhoneSContext>(options =>
                options.UseSqlServer(Configuration.GetConnectionString("CPhoneSConnect")));

            // Cấu hình session
            services.AddDistributedMemoryCache();
            services.AddSession(options =>
            {
                options.IdleTimeout = TimeSpan.FromMinutes(30); // Thời gian hết hạn session
                options.Cookie.HttpOnly = true; // Ngăn script phía client đọc cookie
                options.Cookie.IsEssential = true; // Cookie là bắt buộc
                options.Cookie.SecurePolicy = Microsoft.AspNetCore.Http.CookieSecurePolicy.Always; // 🔒 Chỉ cho phép cookie hoạt động qua HTTPS
            });
        }

        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
            if (env.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
            }
            else
            {
                app.UseExceptionHandler("/Home/Error");

                // Bật HSTS: buộc trình duyệt chỉ dùng HTTPS trong khoảng thời gian nhất định
                app.UseHsts();
            }

            // 🚀 Bắt buộc chuyển hướng toàn bộ HTTP → HTTPS
            app.UseHttpsRedirection();

            app.UseStaticFiles();

            // Bật session
            app.UseSession();

            app.UseRouting();

            app.UseAuthorization();

            app.UseEndpoints(endpoints =>
            {
                // Khu vực (Areas)
                endpoints.MapControllerRoute(
                    name: "areas",
                    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

                // Route mặc định
                endpoints.MapControllerRoute(
                    name: "default",
                    pattern: "{controller=Home}/{action=Index}/{id?}");
            });
        }
    }
}