using backend.Data;
using backend.Services;
using backend.Endpoints;
using Scalar.AspNetCore;
using cei.ServiceDefaults;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.AddServiceDefaults();
builder.Services.AddOpenApi();
builder.Services.AddCors(options => options.AddPolicy("Frontend", policy => policy.WithOrigins(builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>()).AllowAnyHeader().AllowAnyMethod().AllowCredentials()));
builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(builder.Configuration["ConnectionStrings:DefaultConnection"]));
// Untagged, so /health fails while the database is unreachable but /alive does not (see MapDefaultEndpoints).
builder.Services.AddHealthChecks().AddDbContextCheck<ApplicationDbContext>();
builder.Services.AddIdentity<ApplicationUser, IdentityRole>().AddEntityFrameworkStores<ApplicationDbContext>().AddDefaultTokenProviders();
builder.Services.AddTransient<IEmailSender, EmailSender>();
builder.Services.AddProblemDetails();
builder.Services.AddValidation();
builder.Services.AddFrontendSettings(builder.Configuration);
builder.Services.AddElectionSettings(builder.Configuration);

builder.Services.Configure<DataProtectionTokenProviderOptions>(options =>
{
    options.TokenLifespan = TimeSpan.FromMinutes(15);
});

builder.Services.Configure<IdentityOptions>(options =>
{
   options.User.RequireUniqueEmail = true; 
   options.SignIn.RequireConfirmedEmail = true;
   options.Password.RequiredLength = 8;
   options.Lockout.MaxFailedAccessAttempts = 5;
   options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
});

builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
});

builder.Services.AddAuthentication();
builder.Services.AddAuthorization();
builder.Services.AddTrustedForwardedHeaders(builder.Configuration);
builder.Services.AddApiRateLimiting(builder.Configuration);

var app = builder.Build();

// First, so the rate limiter and logs see the browser's address instead of the frontend server's.
app.UseForwardedHeaders();

app.UseExceptionHandler(new ExceptionHandlerOptions
{
    // In development, a request that can't be read (such as malformed JSON) arrives here as an exception too, and is still the caller's mistake.
    StatusCodeSelector = exception => exception is BadHttpRequestException badRequest ? badRequest.StatusCode : StatusCodes.Status500InternalServerError
});

if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

    // Integration tests swap in the in-memory provider, which has no migrations (they call EnsureCreated instead).
    if (db.Database.IsRelational()) db.Database.Migrate();
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(); 
}

app.MapDefaultEndpoints();

app.UseHttpsRedirection();
app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapIdentityApiEndpoints();
app.MapVotingEndpoints();

app.Run();