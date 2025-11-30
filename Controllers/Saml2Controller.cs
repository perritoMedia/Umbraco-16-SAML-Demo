using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Sustainsys.Saml2;
using Microsoft.Extensions.Configuration;
using Sustainsys.Saml2.AspNetCore2;
using Sustainsys.Saml2.Configuration;
using Sustainsys.Saml2.Metadata;
using System.IO;
using Sustainsys.Saml2.WebSso;

[Route("saml2")]
public class Saml2Controller : Controller
{

    [HttpGet("metadata")]
    public IActionResult Metadata()
    {
        var config = HttpContext.RequestServices.GetRequiredService<IConfiguration>();
        var saml = config.GetSection("saml2");

        var issuer = saml["Issuer"] ?? $"{Request.Scheme}://{Request.Host}/saml2";
        var acsUrl = $"{Request.Scheme}://{Request.Host}/saml2/acs";

        var xml = $@"<?xml version=""1.0"" encoding=""utf-8""?>
<EntityDescriptor xmlns=""urn:oasis:names:tc:SAML:2.0:metadata"" entityID=""{issuer}"">
  <SPSSODescriptor
      protocolSupportEnumeration=""urn:oasis:names:tc:SAML:2.0:protocol""
      AuthnRequestsSigned=""false""
      WantAssertionsSigned=""false"">
    <AssertionConsumerService
        Binding=""urn:oasis:names:tc:SAML:2.0:bindings:HTTP-POST""
        Location=""{acsUrl}""
        index=""0"" isDefault=""true"" />
  </SPSSODescriptor>
</EntityDescriptor>";

        return Content(xml, "application/samlmetadata+xml");
    }



    [HttpGet("login")]
    public IActionResult Login()
    {
        // Triggers the Sustainsys handler through ASP.NET authentication
        return Challenge(new AuthenticationProperties
        {
            RedirectUri = Url.Action("LoggedIn", "saml2")
        }, Saml2Defaults.Scheme);
    }

    [HttpGet("loggedin")]
    public IActionResult LoggedIn()
    {
        if (User?.Identity?.IsAuthenticated == true)
        {
            var name = User.Identity?.Name ?? "(no name)";
            return Content($"✅ Authenticated via SAML as {name}");
        }

        return Content("Not authenticated.");
    }

    [HttpGet("logout")]
    public IActionResult Logout()
    {
        return SignOut(new AuthenticationProperties
        {
            RedirectUri = "/"
        }, CookieAuthenticationDefaults.AuthenticationScheme, Saml2Defaults.Scheme);
    }

  


}