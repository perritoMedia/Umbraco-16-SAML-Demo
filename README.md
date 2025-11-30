# Umbraco 16 SAML Authentication Demo

A demo Umbraco 16 website showing how to:

- Integrate **SAML 2.0 Single Sign-On** using the Sustainsys.Saml2 middleware.  
- Use **Umbraco Workflow** to automate content approvals.  
- Provide a simple **“My Account”** area for logged-in users.

---

## 🚀 Getting Started

- Why are we using the Sustainsys.Saml2 middleware package?
	It's the .NET Standard for SAML 2.0
	Sustainsys.Saml2 (previously Kentor AuthServices) is by far the most widely-used 
	SAML 2.0 middleware for ASP.NET Core.
	It’s mature, battle-tested, and actively maintained by community contributors.
	Microsoft’s own identity stack (ASP.NET Core Identity) doesn’t natively implement SAML 
(only OpenID Connect and OAuth2) — so Sustainsys fills that gap.
	Umbraco 16 runs on ASP.NET Core 8, and Sustainsys 2.x is Core-compatible.
	No conflicts with Umbraco’s own UseAuthentication() pipeline, unlike older OWIN-based SAML libraries.



### 1 — Create the Project

```bash
dotnet new install Umbraco.Templates
dotnet new umbraco --name Umbraco16Demo --friendly-name "Umbraco 16 Demo Site"
cd Umbraco16Demo
```

### 2 - Add packages

```bash
dotnet add package Sustainsys.Saml2.AspNetCore2
dotnet add package Umbraco.Workflow
```

### 3 — Edit appsettings.json
See (https://saml2.sustainsys.com/en/v2/asp.net-core.html) for asp.net core handler config

```bash
"saml2": {
  "IdPMetadata": "https://login.microsoftonline.com/{tenantid}/federationmetadata/2007-06/federationmetadata.xml",
  "Issuer": "https://localhost:44351/",
  "ReturnUrl": "https://localhost:44351/saml2/Acs",
  "CertificateFile": "App_Data/samlcert.pfx",
  "CertificatePassword": "password"
}
```




