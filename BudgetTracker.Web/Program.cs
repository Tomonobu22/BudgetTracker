using BudgetTracker.Core.Data;
using BudgetTracker.Core.Repositories.Implementations;
using BudgetTracker.Core.Repositories.Interfaces;
using BudgetTracker.Core.Services.Implementations;
using BudgetTracker.Core.Services.Interfaces;
using BudgetTracker.Web.Authorization;
using BudgetTracker.Web.Services.Implementations;
using Microsoft.EntityFrameworkCore;
using BudgetTracker.Core.Mapping;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using System.Threading.RateLimiting;
using Azure.Storage.Blobs;
using Azure.Storage.Queues;
using Hangfire;
using Hangfire.SqlServer;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Dependency Injection for Repositories and Services
// Whenever a class ask for IGenericRepository<T>, it will get an instance of GenericRepository<T>
builder.Services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
builder.Services.AddScoped<IIncomeRepository, IncomeRepository>();
builder.Services.AddScoped<IExpenseRepository, ExpenseRepository>();
builder.Services.AddScoped<IInvestmentRepository, InvestmentRepository>();
builder.Services.AddScoped<ITagRepository, TagRepository>();
builder.Services.AddScoped<IImportRepository, ImportRepository>();
builder.Services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
builder.Services.AddScoped<IAuthenticationAppService, AuthenticationAppService>();
builder.Services.AddScoped<IIncomeAppService, IncomeAppService>();
builder.Services.AddScoped<IExpenseAppService, ExpenseAppService>();
builder.Services.AddScoped<IInvestmentAppService, InvestmentAppService>();
builder.Services.AddScoped<IReportAppService, ReportAppService>();
builder.Services.AddScoped<ITagAppService, TagAppService>();
builder.Services.AddScoped<IImportAppService, ImportAppService>();
builder.Services.AddScoped<IImportProcessingService, ImportProcessingService>();
builder.Services.AddScoped<ICsvImportService, CsvImportService>();
builder.Services.AddScoped<ICacheService, CacheService>();
builder.Services.AddScoped<IStockPriceRepository, StockPriceRepository>();
builder.Services.AddScoped<IStockPriceAppService, StockPriceAppService>();
builder.Services.AddScoped<IBackgroundImportScheduler, HangfireImportQueueService>();

// Token Validation Parameters
var tokenValidationParameters = new TokenValidationParameters
{
    ValidateIssuer = true,
    ValidateAudience = true,
    ValidateLifetime = true,
    ValidateIssuerSigningKey = true,
    ValidIssuer = builder.Configuration["Jwt:Issuer"],
    ValidAudience = builder.Configuration["Jwt:Audience"],
    IssuerSigningKey = new SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"])),
    ClockSkew = TimeSpan.Zero // Optional: eliminate clock skew
};

// Register the token validation parameters as a singleton so it can be injected wherever needed
builder.Services.AddSingleton(tokenValidationParameters);


// Import storage configuration
var importStoragePath = builder.Configuration["FileStorage:ImportPath"];
if (string.IsNullOrEmpty(importStoragePath))
{
    throw new InvalidOperationException("Import storage path is not configured.");
}
var fullImportPath = Path.GetFullPath(importStoragePath, builder.Environment.ContentRootPath);
Directory.CreateDirectory(fullImportPath);
builder.Services.AddScoped<IFileStorageService>(_ => new LocalFileStorageService(fullImportPath));

// Add Identity services 
builder.Services.AddDefaultIdentity<IdentityUser>(options => options.SignIn.RequireConfirmedAccount = false)
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<AppDbContext>();

// Register AutoMapper
builder.Services.AddAutoMapper(cfg => { }, typeof(MappingProfile).Assembly);

// Define rate limiting
builder.Services.AddRateLimiter(options =>
{
    options.AddPolicy("ApiReportPolicy", context =>
    {
        var userId = context.User.FindFirst("sub")?.Value
                     ?? context.User.Identity?.Name
                     ?? "anonymous";
        return RateLimitPartition.GetFixedWindowLimiter(partitionKey: userId, factory: _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 10, // Max 10 requests
            Window = TimeSpan.FromMinutes(1), // Per minute
            QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
            QueueLimit = 0 // No queuing, reject immediately when limit is reached
        });
    });
});

// Build authentication
builder.Services.AddAuthentication()
.AddJwtBearer(options =>
{
    options.SaveToken = true;
    options.RequireHttpsMetadata = false;
    options.TokenValidationParameters = tokenValidationParameters;
});

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Identity/Account/Login";
    options.AccessDeniedPath = "/Identity/Account/AccessDenied";
});

// Discover API endpoints
builder.Services.AddEndpointsApiExplorer();
// Register Swagger generator. Creates the API description
builder.Services.AddSwaggerGen();


builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", builder =>
    {
        builder.AllowAnyOrigin()
               .AllowAnyMethod()
               .AllowAnyHeader();
    });

    options.AddPolicy("AllowSpecificOrigin", builder =>
    {
        builder.WithOrigins("https://tomonobu22.github.io") // specify the allowed origins
               .AllowAnyMethod()
               .AllowAnyHeader();
    });
});

// Cache
builder.Services.AddMemoryCache();

// Hangfire configuration
// Configure Hangfire to use SQL Server storage. Configures persistent job storage, dashboard, and background job processing.
builder.Services.AddHangfire(config =>
{
    config.SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
            .UseSimpleAssemblyNameTypeSerializer()
            .UseRecommendedSerializerSettings()
            .UseSqlServerStorage(builder.Configuration.GetConnectionString("DefaultConnection"));
});
// Add Hangfire server to process jobs. Starts the background worker that processes queued jobs.
builder.Services.AddHangfireServer();


var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var serviceProvider = scope.ServiceProvider;

    // Apply pending EF Core migrations and create the database if it doesn't exist
    var dbContext = serviceProvider.GetRequiredService<AppDbContext>();
    dbContext.Database.Migrate();

    // Create default roles if they don't exist
    var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    string[] roles = { "Admin", "User", "Demo" };

    foreach (var role in roles)
    {
        var roleExists = await roleManager.RoleExistsAsync(role);
        if (!roleExists)
        {
            await roleManager.CreateAsync(new IdentityRole(role));
        }
    }

    // Temporarily change username for demo user
    var userManager = serviceProvider.GetRequiredService<UserManager<IdentityUser>>();
    var user = await userManager.FindByNameAsync("admin@budget.com");

    if(user != null)
    {
        // remove role
        var existingRoles = await userManager.GetRolesAsync(user);
        if (existingRoles.Any())
        {
            await userManager.RemoveFromRolesAsync(user, existingRoles);
        }
        // add demo role
        await userManager.AddToRoleAsync(user, "Demo");
        await userManager.SetUserNameAsync(user, "user1@budget.com");
        await userManager.SetEmailAsync(user, "tofu.dzn@gmail.com");
    }
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

if (app.Environment.IsDevelopment())
{
    // Exposes the API description as JSON
    app.UseSwagger();
    // Renders a web UI for exploring the API endpoints
    app.UseSwaggerUI();
    //app.UseCors("AllowAll");
}

app.UseCors("AllowSpecificOrigin");

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

// Hangfire dashboard configuration with custom authorization filter.
app.UseHangfireDashboard("/hangfire", new DashboardOptions
{
    Authorization = [new HangfireAuthorizationFilter()] // Custom authorization filter for dashboard access
});


// Block demo user for accessing identity account
app.Use(async (context, next) =>
{
    if (context.User.Identity != null && context.User.Identity.IsAuthenticated)
    {
        if (context.Request.Path.StartsWithSegments("/Identity/Account/Manage") && context.User.IsInRole("Demo"))
        {
            // If the user is a demo user, redirect to an access denied page or return a forbidden status code
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsync("Access denied for demo users.");
            return; // Stop further processing
        }
    }
    await next(); // Call the next middleware in the pipeline
});


app.UseRateLimiter();
app.MapStaticAssets();

app.MapRazorPages(); // important for Identity pages
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
