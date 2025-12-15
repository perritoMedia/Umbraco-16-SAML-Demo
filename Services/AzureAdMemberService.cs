using System.Security.Claims;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Web.Common.Security;

namespace Umbraco16Demo.Services;

public class AzureAdMemberService
{
    private readonly IMemberService _memberService;
    private readonly IMemberGroupService _memberGroupService;
    private readonly IMemberManager _memberManager;
    private readonly IMemberSignInManager _memberSignInManager;
    private readonly IConfiguration _configuration;

    public AzureAdMemberService(
        IMemberService memberService,
        IMemberGroupService memberGroupService,
        IConfiguration configuration, IMemberSignInManager memberSignInManager, IMemberManager memberManager)
    {
        _memberService = memberService;
        _memberGroupService = memberGroupService;
        _configuration = configuration;
        _memberSignInManager = memberSignInManager;
        _memberManager = memberManager;
    }

    public async Task SignInAsync(IMember member)
    {
        var identityUser = await _memberManager.FindByNameAsync(member.Username);

        if (identityUser == null)
            throw new InvalidOperationException("Member identity user not found");

        await _memberSignInManager.SignInAsync(
            identityUser,
            isPersistent: true
        );
    }



    public IMember GetOrCreateMember(ClaimsPrincipal principal)
    {
        var email =
            principal.FindFirst(ClaimTypes.Email)?.Value
            ?? principal.FindFirst("preferred_username")?.Value
            ?? principal.FindFirst("upn")?.Value;

        var name =
            principal.FindFirst(ClaimTypes.Name)?.Value
            ?? email;

        var oid =
            principal.FindFirst("oid")?.Value
            ?? principal.FindFirst("http://schemas.microsoft.com/identity/claims/objectidentifier")?.Value;

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(oid))
        {
            throw new InvalidOperationException(
                $"Azure AD claims missing. Email='{email}', OID='{oid}'"
            );
        }

        var member =
            _memberService.GetMembersByPropertyValue("azureAdOid", oid).FirstOrDefault()
            ?? _memberService.GetByEmail(email);

        if (member == null)
        {
            member = _memberService.CreateMember(
                email,
                email,
                name,
                "Member" // member type alias
            );
        }

        // 4. Sync core fields
        member.Email = email;
        member.Name = name;
        member.SetValue("azureAdOid", oid);

        // 5. Sync groups
        SyncGroups(member, principal);

        _memberService.Save(member);

        return member;
    }

    private void SyncGroups(IMember member, ClaimsPrincipal principal)
    {
        var mappings =
            _configuration
                .GetSection("AzureAdGroups")
                .Get<Dictionary<string, string>>();

        if (mappings == null || mappings.Count == 0)
            return;

        var azureGroupIds =
            principal
                .FindAll("groups")
                .Select(c => c.Value)
                .ToHashSet();

        var targetGroups = mappings
            .Where(m => azureGroupIds.Contains(m.Key))
            .Select(m => m.Value)
            .Distinct()
            .ToList();

        foreach (var groupName in targetGroups)
        {
            var existingGroup = _memberGroupService.GetByName(groupName);
            if (existingGroup == null)
            {
                var group = new MemberGroup { Name = groupName };
                _memberGroupService.Save(group);
            }
        }

        _memberService.AssignRoles(
            new[] { member.Username },
            targetGroups.ToArray()
        );
    }
}