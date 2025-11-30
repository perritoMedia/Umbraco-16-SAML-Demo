// Creates the ASP.NET Core builder (standard .NET 8 style).
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.CookiePolicy;
using Microsoft.AspNetCore.HttpOverrides;
using Sustainsys.Saml2;
using Sustainsys.Saml2.AspNetCore2;
using Sustainsys.Saml2.Metadata;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

// registers MVC and attribute routing so Sustainsys controllers can be
// found BEFORE umbraco locks services
builder.Services.AddControllers();

// Umbraco runs everything through its own routing (UseUmbraco()
// so Sustainsys middleware needs inserting BEFORE Umbracos endpoint
// mapping so /saml2/login reach the SAML middleware otherwise
// they get intercepted by Umbraco routing
var auth = builder.Services.AddAuthentication(options =>
    {
        // Registers cookie + SAML handlers
        options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
        options.DefaultSignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = Saml2Defaults.Scheme;
    });

auth.AddCookie(CookieAuthenticationDefaults.AuthenticationScheme, o =>
{
    o.Cookie.Name = ".Perrito.Auth";
    o.Cookie.Path = "/";
    o.Cookie.HttpOnly = true;
    o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    o.Cookie.SameSite = SameSiteMode.None;
    // required for Azure redirect
}); // Use cookies to persist authentication once logged in.

    // Use SAML2 to obtain authentication if the user isn’t logged in.
auth.AddSaml2(options =>
    {
        var saml = builder.Configuration.GetSection("saml2");
        //options.SPOptions.ModulePath = "/saml2";

        
        options.SPOptions.EntityId = new EntityId(saml["Issuer"]);
        options.SPOptions.ReturnUrl = new Uri("https://serco.perrito.co.uk/");

    var idp = new IdentityProvider(new EntityId(saml["IdPEntityId"]), options.SPOptions)
    {
        MetadataLocation = saml["IdPMetadata"],
            LoadMetadata = true,
            AllowUnsolicitedAuthnResponse = true
        };

        options.IdentityProviders.Add(idp);

        //options.Notifications.AcsCommandResultCreated = (result, samlResponse) =>
        //{
        //    Console.WriteLine($"AcsCommandResultCreated: {result.Principal?.Identity?.Name}");
        //};

        //options.Notifications.SignInCommandResultCreated = (result, samlResponse) =>
        //{
        //    Console.WriteLine("SignInCommandResultCreated – cookie should be issued now");
        //};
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

app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto,
    RequireHeaderSymmetry = false,
    ForwardLimit = null
});

app.UseCookiePolicy(new CookiePolicyOptions
{
    MinimumSameSitePolicy = SameSiteMode.None,
    HttpOnly = HttpOnlyPolicy.Always,
    Secure = CookieSecurePolicy.Always
});

//app.UseRouting();

// Add auth middleware BEFORE Umbraco
// Processes login and [Authorize] checks
app.UseAuthentication(); // inspects incoming requests for authentication cookies or tokens and sets HttpContext.User.
app.UseAuthorization(); // enforces [Authorize] attributes on controllers, Razor pages, etc.

//app.MapControllers();

// Handle all /Saml2/* requests before Umbraco routing
//app.MapWhen(ctx =>
//    {
//        var path = ctx.Request.Path.Value ?? "";
//        return path.StartsWith("/saml2", StringComparison.OrdinalIgnoreCase);
//    },
//    samlApp =>
//    {
//        samlApp.UseRouting();
//        samlApp.UseAuthentication();
//        samlApp.UseAuthorization();
//        samlApp.UseEndpoints(endpoints => endpoints.MapControllers());
//    });


//app.MapControllerRoute(
//    name: "default",
//    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapWhen(
    ctx => ctx.Request.Path.StartsWithSegments("/saml2", StringComparison.OrdinalIgnoreCase),
    samlApp =>
    {
        samlApp.UseRouting();
        samlApp.UseAuthentication();
        samlApp.UseAuthorization();
        samlApp.UseEndpoints(endpoints =>
        {
            endpoints.MapControllers();
        });
    }
);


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
