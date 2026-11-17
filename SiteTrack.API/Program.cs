
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using SiteTrack.Infra.Data;

namespace sitetrack_02.API
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.

            builder.Services.AddControllers();
            // Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
            builder.Services.AddOpenApi();

            builder.Services.AddEndpointsApiExplorer(); // Important for minimal APIs + Swagger
            builder.Services.AddSwaggerGen(options =>
            {
                options.SwaggerDoc("v1", new()
                {
                    Title = "SiteTrack API",
                    Version = "v1",
                    Description = "Construction Workflow & Monitoring System API built with ASP.NET Core 10"
                });
            });

            builder.Services.AddDbContext<AppDbContext>(opt => opt.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));




            var app = builder.Build(); //==================================================





            // Seed database on startup
            using (var scope = app.Services.CreateScope())
            {
                var services = scope.ServiceProvider;
                try
                {
                    var context = services.GetRequiredService<AppDbContext>();
                    var configuration = services.GetRequiredService<IConfiguration>();

                    // 1. Roles & Users
                    await DbInitializer.SeedRolesAsync(context);
                    await DbInitializer.SeedUsersAsync(context, configuration);

                    // 2.  Projects & Memberships
                    await DbInitializer.SeedProjectsAsync(context);

                    // 3. Tasks & Documents
                    await DbInitializer.SeedTasksAsync(context);
                    await DbInitializer.SeedDocumentsAsync(context);

                    // 4. Daily Reports
                    await DbInitializer.SeedDailyReportsAsync(context);

                    // 5. Snags & Notifications
                    await DbInitializer.SeedSnagsAsync(context);
                    await DbInitializer.SeedNotificationsAsync(context);
                }
                catch (Exception ex)
                {
                    var logger = services.GetRequiredService<ILogger<Program>>();
                    logger.LogError(ex, "An error occurred while seeding the database.");
                }
            }

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.MapOpenApi();
                app.UseSwagger();
                app.UseSwaggerUI(options =>
                {
                    options.SwaggerEndpoint("/swagger/v1/swagger.json", "SiteTrack API v1");
                    options.RoutePrefix = string.Empty; // Swagger at root
                });
            }

            app.UseHttpsRedirection();

            app.UseAuthorization();


            app.MapControllers();

            await app.RunAsync();
        }
    }
}
