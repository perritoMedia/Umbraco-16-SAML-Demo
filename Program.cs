// Creates the ASP.NET Core builder (standard .NET 8 style).

using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.CookiePolicy;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Umbraco16Demo.Services;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);


//builder.Services.AddControllers();
builder.Services.AddScoped<AzureAdMemberService>();

var azureAdConfig = builder.Configuration.GetSection("Authentication:AzureAd");

builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = OpenIdConnectDefaults.AuthenticationScheme;
    })
    .AddOpenIdConnect(OpenIdConnectDefaults.AuthenticationScheme, options =>
    {
        options.Authority = azureAdConfig["Authority"];
        options.ClientId = azureAdConfig["ClientId"];
        options.ClientSecret = azureAdConfig["ClientSecret"];

        options.ResponseType = "code";
        options.CallbackPath = "/signin-oidc";

        options.SignInScheme = null;

        options.SaveTokens = true;
        options.GetClaimsFromUserInfoEndpoint = true;

        // localhost
        options.NonceCookie.SameSite = SameSiteMode.None;
        options.CorrelationCookie.SameSite = SameSiteMode.None;

        options.NonceCookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.CorrelationCookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;

        options.RequireHttpsMetadata = true;

        options.Events = new OpenIdConnectEvents
        {
            OnTokenValidated = async ctx =>
            {
                var memberService =
                    ctx.HttpContext.RequestServices
                        .GetRequiredService<AzureAdMemberService>();

                var member = memberService.GetOrCreateMember(ctx.Principal);

                // Strip Azure AD group claims to keep cookie small
                if (ctx.Principal.Identity is ClaimsIdentity identity)
                {
                    foreach (var claim in identity.FindAll("groups").ToList())
                    {
                        identity.RemoveClaim(claim);
                    }
                }

                await memberService.SignInAsync(member);
            }
        };
    });








// Invokes Umbraco’s startup extension to register everything the CMS needs
builder.CreateUmbracoBuilder()
    .AddBackOffice() // backoffice middleware
    .AddWebsite() // frontend rendering pipeline
    .AddComposers() // composers, notifications, services
    .Build(); // finalises Umbracos internal builder which marks the underlying IServiceCollection (i.e. any service registration)

//builder.WebHost.UseUrls("https://localhost:44351");

//builder.WebHost.ConfigureKestrel(options =>
//{
//    options.ListenAnyIP(44351, listenOptions =>
//    {
//        listenOptions.UseHttps();
//    });
//});

// Builds the final WebApplication object (the actual web host).
WebApplication app = builder.Build();

// Runs Umbraco’s internal dependency injection and database boot process.
await app.BootUmbracoAsync();

app.MapGet("/login", (HttpContext ctx) =>
{
    return Results.Challenge(
        new AuthenticationProperties { RedirectUri = "/" },
        new[] { OpenIdConnectDefaults.AuthenticationScheme }
    );
});

app.MapGet("/logout", async (HttpContext ctx) =>
{
    await ctx.SignOutAsync(OpenIdConnectDefaults.AuthenticationScheme);
    await ctx.SignOutAsync(); // cookie
    return Results.Redirect("/");
});


app.UseRouting();


// Add auth middleware BEFORE Umbraco
// Processes login and [Authorize] checks
app.UseAuthentication(); // inspects incoming requests for authentication cookies or tokens and sets HttpContext.User.
app.UseAuthorization(); // enforces [Authorize] attributes on controllers, Razor pages, etc.

//app.MapControllers();



//app.MapControllerRoute(
//    name: "default",
//    pattern: "{controller=Home}/{action=Index}/{id?}");


// Configures Umbraco’s middleware in the request pipeline.
app.UseUmbraco()
    .WithMiddleware(u =>
    {
        u.UseBackOffice(); // sets up all the Umbraco backoffice routing.
        u.UseWebsite(); // sets up the frontend pipeline for published pages.
    })
    .WithEndpoints(u =>
    {
        u.UseBackOfficeEndpoints();
        u.UseWebsiteEndpoints();
    });

// start the server
await app.RunAsync();
