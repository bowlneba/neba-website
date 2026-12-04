# CanAccessManagementPortal

**Status: registered and enforced in the website only.** `ManagementPortalConfiguration.cs` builds it from the module list.

## What it means

Succeeds when the caller is signed in and holds the view permission of at least one registered portal module, or the
permission of one of the System tools. With nothing registered, nobody passes, Admin included.

## Why it is not in `AddNebaPolicies()`

The API registers everything in `AddNebaPolicies()`. An endpoint guarded by "any module" would let someone with
Addresses into Tax. The API does not know the name, so it cannot be used there; `PolicyExtensionsTests` and
`ManagementPortalPolicyTests` keep it that way.

## Who satisfies it

Whoever holds one of these. No role is granted the policy itself.

| In the portal | Permission |
| --- | --- |
| Bowlers > Addresses | `Bowlers.ViewAddresses` |
| Bowling Centers | `BowlingCenters.ViewCenters` |
| System > Users | `System.GetUsers` (creating and editing a user need `System.CreateUser` or `System.EditUser` as well) |
| System > Background Jobs (a link, no portal page) | `BackgroundJobs.ViewDashboard` |
| System > Clear Cache (a button, no portal page) | `Cache.Clear` |

## Where it's enforced

- The portal's Home (`/management`).
- The **Management** link in the account menu, and in the navigation menu on a phone.

It does not open any module. Every other `/management` page is locked to the policy of the module that owns its address, and a page that no module owns is refused.

## Related

- [management-portal.md](../architecture/management-portal.md): the rules for portal pages and endpoints.
- [ADR-0008](../adr/0008-policy-documentation-structure.md): why this file exists.
