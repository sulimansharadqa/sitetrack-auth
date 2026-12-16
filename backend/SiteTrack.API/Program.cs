using FluentValidation;
using Hangfire;
using Hangfire.PostgreSql;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using SiteTrack.API.Middleware;
using SiteTrack.Core.Common;
using SiteTrack.Core.Repository;
using SiteTrack.Core.Service;
using SiteTrack.Infra.BackgroundJobs;
using SiteTrack.Infra.Data;
using SiteTrack.Infra.Repository;
using SiteTrack.Infra.Service;
using SiteTrack.Infra.Storage;
using System.Security.Claims;

namespace SiteTrack.API
{
    public class Program
    {
        public static async Task Main(string[] args)
        {

            // Ensure wwwroot exists before building the web host to serve uploaded files on the first run.
            Directory.CreateDirectory(
        Path.Combine(Directory.GetCurrentDirectory(), "wwwroot"));


            var builder = WebApplication.CreateBuilder(args);

            builder.Services.AddHttpContextAccessor();

            // Register the authentication service for dependency injection
            builder.Services.AddScoped<IAuthService, AuthService>();

            // Register UserService in the Dependency Injection container
            // Scoped: Creates one instance per HTTP request.
            builder.Services.AddScoped<IUserService, UserService>();
            // Register UserRepository in the Dependency Injection container
            // Scoped: Creates one instance per HTTP request.
            builder.Services.AddScoped<IUserRepository, UserRepository>();

            // Register ProjectRepository in the Dependency Injection container
            builder.Services.AddScoped<IProjectRepository, ProjectRepository>();

            // Register ProjectService in the Dependency Injection container
            builder.Services.AddScoped<IProjectService, ProjectService>();

            // Register Task Repository & Service
            builder.Services.AddScoped<ITaskRepository, TaskRepository>();
            builder.Services.AddScoped<ITaskService, TaskService>();

            // Register Project Member Repository and services.
            builder.Services.AddScoped<IProjectMemberService, ProjectMemberService>();
            builder.Services.AddScoped<IProjectMemberRepository, ProjectMemberRepository>();

            // Register Document Repository & Service
            builder.Services.AddScoped<IDocumentRepository, DocumentRepository>();
            builder.Services.AddScoped<IDocumentService, DocumentService>();

            // Register Task Comment Repository & Service
            builder.Services.AddScoped<ITaskCommentRepository, TaskCommentRepository>();
            builder.Services.AddScoped<ITaskCommentService, TaskCommentService>();

            // Register Daily Report Repository & Service
            builder.Services.AddScoped<IDailyReportRepository, DailyReportRepository>();
            builder.Services.AddScoped<IDailyReportService, DailyReportService>();

            // Register Audit Repository & Service
            builder.Services.AddScoped<IAuditRepository, AuditRepository>();
            builder.Services.AddScoped<IAuditService, AuditService>();

            // Register Snag Repository & Service
            builder.Services.AddScoped<ISnagRepository, SnagRepository>();
            builder.Services.AddScoped<ISnagService, SnagService>();

            // Register Notification Repository & Service
            builder.Services.AddScoped<INotificationRepository, NotificationRepository>();
            builder.Services.AddScoped<INotificationService, NotificationService>();

            // Register Email Service (MailKit / SMTP — FR-23)
            builder.Services.AddScoped<IEmailService, MailKitEmailService>();

            // Register Dashboard Service (FR-25, FR-27)
            builder.Services.AddScoped<IDashboardService, DashboardService>();

            // Register Report Export Service (FR-28)
            builder.Services.AddScoped<IReportExportService, ReportExportService>();

            // Register FluentValidation validators from the Core assembly
            builder.Services.AddValidatorsFromAssemblyContaining<CreateUserRequestValidator>();

            // Register the global exception handler.
            builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
            // Register the LocalFileStorageService for dependency injection
            builder.Services.AddScoped<IFileStorageService, LocalFileStorageService>();

            // Register Problem Details services.
            builder.Services.AddProblemDetails();

            // Add services to the container.

            builder.Services.AddControllers()
                .AddJsonOptions(options =>
                {
                    options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
                });
            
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

                // Define JWT Bearer Authentication
                options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Name = "Authorization",
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    In = ParameterLocation.Header,
                    Description = "Enter your JWT token"
                });

                // Apply JWT authentication to Swagger
                options.AddSecurityRequirement(document =>
                    new OpenApiSecurityRequirement
                    {
                        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
                    });

                var apiXmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
                var apiXmlPath = Path.Combine(AppContext.BaseDirectory, apiXmlFile);
                if (File.Exists(apiXmlPath))
                {
                    options.IncludeXmlComments(apiXmlPath, includeControllerXmlComments: true);
                }

                var coreXmlPath = Path.Combine(AppContext.BaseDirectory, "SiteTrack.Core.xml");
                if (File.Exists(coreXmlPath))
                {
                    options.IncludeXmlComments(coreXmlPath);
                }
            });

            builder.Services.AddDbContext<AppDbContext>(opt => opt.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

            // Configure Hangfire with PostgreSQL storage (FR-24)
            builder.Services.AddHangfire(config => config
                .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
                .UseSimpleAssemblyNameTypeSerializer()
                .UseRecommendedSerializerSettings()
                .UsePostgreSqlStorage(options =>
                    options.UseNpgsqlConnection(builder.Configuration.GetConnectionString("DefaultConnection"))));
            builder.Services.AddHangfireServer();

            builder.Services.AddScoped<OverdueTasksJob>();

            builder.Services.AddScoped<MissingDailyReportJob>();

            builder.Services.AddScoped<WeeklySummaryJob>();

            // Configure JWT Bearer Authentication

            builder.Services
                .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuerSigningKey = true,
                        IssuerSigningKey = new SymmetricSecurityKey(
                            Convert.FromBase64String(builder.Configuration["Jwt:Key"]!)
                        ),

                        ValidateIssuer = true,
                        ValidIssuer = builder.Configuration["Jwt:Issuer"],

                        ValidateAudience = true,
                        ValidAudience = builder.Configuration["Jwt:Audience"],

                        ValidateLifetime = true,
                        ClockSkew = TimeSpan.Zero
                    };

                    options.Events = new JwtBearerEvents
                    {
                        OnTokenValidated = async context =>
                        {
                            var id = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                            var role = context.Principal?.FindFirstValue(ClaimTypes.Role);

                            var db = context.HttpContext.RequestServices
                                .GetRequiredService<AppDbContext>();

                            if (!int.TryParse(id, out var userId) ||
                                !await db.Users.AnyAsync(u =>
                                    u.Id == userId &&
                                    u.IsActive &&
                                    u.Role.Name == role))
                            {
                                context.Fail("The account is deactivated or its role changed.");
                            }
                        }
                    };
                });



            var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
                    ?? ["http://localhost:4200", "http://localhost:8080", "http://127.0.0.1:8080"];
            builder.Services.AddCors(options =>
            {
                options.AddPolicy("AngularClient", policy =>
                {
                    policy.WithOrigins(allowedOrigins)
                          .AllowAnyHeader()
                          .AllowAnyMethod()
                          .WithExposedHeaders("Content-Disposition");
                });
            });




            var app = builder.Build(); //==================================================




            // Apply pending EF Core migrations and trigger UseAsyncSeeding on startup
            using (var scope = app.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                await db.Database.MigrateAsync();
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

            // Handle application exceptions globally.
            app.UseExceptionHandler();

            // Enable serving uploaded photos and documents from wwwroot/
            app.UseStaticFiles();

            app.UseHttpsRedirection();

            app.UseCors("AngularClient");

            // Authenticate the user using the JWT Bearer token
            app.UseAuthentication();

            // Apply authorization rules based on the authenticated user's claims and roles
            app.UseAuthorization();

            // Hangfire Dashboard protected for Admin only (FR-24)
            app.UseHangfireDashboard("/hangfire", new DashboardOptions
            {
                Authorization = [new HangfireAdminAuthorizationFilter()]
            });

            // Register Hangfire recurring jobs (FR-24)
            var recurringJobManager = app.Services.GetRequiredService<IRecurringJobManager>();
            // Run the jobs at site (Amman) local time, not UTC
            var siteTimeOptions = new RecurringJobOptions { TimeZone = SiteTime.Zone };
            recurringJobManager.AddOrUpdate<OverdueTasksJob>(
                "overdue-tasks-job",
                job => job.ExecuteAsync(),
                Cron.Daily(8),
                siteTimeOptions);
            recurringJobManager.AddOrUpdate<MissingDailyReportJob>(
                "missing-daily-report-job",
                job => job.ExecuteAsync(),
                Cron.Daily(18),
                siteTimeOptions);
            recurringJobManager.AddOrUpdate<WeeklySummaryJob>(
                "weekly-summary-job",
                job => job.ExecuteAsync(),
                Cron.Weekly(DayOfWeek.Sunday, 7),
                siteTimeOptions);

            app.MapControllers();

            await app.RunAsync();
        }
    }
}