# CanLookUpAddresses

**Status: registered and enforced.** `Permissions.CanLookUpAddressesPolicyName` and `Permissions.AddressLookupPermissions` are defined in `Permission.cs`, and `AddNebaPolicies()` (`PolicyExtensions.cs`) registers the policy for both the API and the website.

## What it means

Succeeds when the caller holds **any** of `Bowlers.VerifyAddresses` or `BowlingCenters.VerifyAddress`.

## Why it is its own policy

Bowler addresses and bowling center addresses use one lookup. A Tournament Director verifies bowler addresses but not centers, so neither permission alone fits.

## Who satisfies it

- `Roles.Admin`, `Roles.Webmaster`, `Roles.Manager`: hold both.
- `Roles.TournamentDirector`: holds `Bowlers.VerifyAddresses`.
- Other roles: do not.

## Where it's enforced

- `LookUpAddressEndpoint` (`POST /address-lookups`).

A lookup saves nothing. Saving needs the module's own verify permission.

## Related

- [ADR-0008](../adr/0008-policy-documentation-structure.md): why this file exists.
