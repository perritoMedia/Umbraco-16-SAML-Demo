# Umbraco 16 Authentication Demo

This repository demonstrates a **correct, enterprise-safe Azure AD (Microsoft Entra ID) authentication setup** with **Umbraco 16**, covering:

- Azure AD login for **website users (Members)**
- Separate authentication for **Umbraco backoffice users**
- Clean separation between frontend and backoffice authentication
- No passwords stored in Umbraco
- Azure AD as the single source of identity and MFA

---

## 🚀 Getting Started

### 1 — Create the Project

```bash
dotnet new install Umbraco.Templates
dotnet new umbraco --name Umbraco16Demo --friendly-name "Umbraco 16 Demo Site"
cd Umbraco16Demo
```

### 2 — Add Packages

This demo uses the built-in Umbraco 16 authentication stack plus OpenID Connect.

dotnet add package Microsoft.AspNetCore.Authentication.OpenIdConnect

### 3 — Configure Azure AD (Microsoft Entra ID)

Create an App Registration in Azure AD.

## Authentication

Platform: Web

Redirect URI:

https://localhost:{port}/signin-oidc


## Token configuration

# Optional claims:

- Email
- UPN

# Group claims:

- Security groups
- Emit as Group ID

Azure AD is used only as the identity provider.

### 4 — Umbraco Configuration

## Member Type

Ensure your main Member Type contains:

- azureAdOid (Textstring)
- Optional: azureAdGroups (Textarea)

 ## Member Groups

Member Groups are created and assigned automatically based on Azure AD group mapping.

### Authentication Architecture

Azure AD handles authentication and MFA.
Umbraco remains responsible for access control.

The two authentication paths are intentionally separate.

## Website (Members)

Users authenticate with Azure AD via OpenID Connect

On first login:

A corresponding Umbraco Member is automatically created or updated

The Azure AD Object ID is stored on the member (azureAdOid)

Azure AD group membership is read once at login and mapped to Umbraco Member Groups

The user is signed in using Umbraco Members authentication

No ASP.NET Identity cookies are used for the website

## Result

Seamless login

MFA enforced by Azure AD

No passwords stored in Umbraco

Editors manage access using Member Groups

## Backoffice (Users)

Backoffice authentication is completely separate

Users must already exist in Umbraco

Azure AD can be enabled as an external login for the backoffice

Website members never gain backoffice access

Umbraco’s OpenIddict-based backoffice authentication remains untouched

## Result

Secure, controlled admin access

No overlap with website authentication

No cookie collisions

### High-level Flow

Azure AD (Auth + MFA)
        |
        |  OpenID Connect
        |
+---------------------------+
|                           |
|   Website Login (/login)  |        Backoffice Login (/umbraco)
|                           |
+-------------+-------------+--------------------+
              |                                  |
              |                                  |
     Umbraco Members                      Umbraco Users
   (auto-created)                   (pre-created only)
              |                                  |
              |                                  |
     Member Groups                      User Groups / Roles
              |                                  |
              |                                  |
     Protected Content                  Umbraco Backoffice

###  Key Design Decisions
Members do not use ASP.NET Identity

In Umbraco 16:

Website Members must use Umbraco’s Members authentication

Signing Members into Identity.Application causes:

oversized cookies

conflicts with the backoffice

request header size errors

This project does not sign Members into ASP.NET Identity.

### Azure AD group claims are stripped

Azure AD group claims can be very large.

To avoid cookie bloat:

Group claims are read during login

Mapped to Umbraco Member Groups

Removed from the authentication principal before the cookie is issued

This keeps cookies small and reliable.

### What This Setup Guarantees

Azure AD is the single source of identity and MFA

No passwords stored in Umbraco

Frontend and backoffice authentication are isolated

Cookies do not collide

Editors control access without touching Azure AD

Upgrade-safe for Umbraco 16+