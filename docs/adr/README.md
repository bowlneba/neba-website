# Architecture Decision Records (ADRs)

This directory contains Architecture Decision Records (ADRs) that document significant architectural and infrastructure decisions for the NEBA Website project.

## What is an ADR?

An ADR is a document that captures an important architectural decision along with its context and consequences. ADRs help teams:

- Understand why decisions were made
- Avoid revisiting settled questions
- Onboard new team members
- Review past decisions when circumstances change

## When to Create an ADR

Create an ADR when making decisions about:

- Technology choices (frameworks, databases, cloud services)
- Architectural patterns and structures
- Infrastructure and deployment approaches
- Security and compliance strategies
- Performance optimization strategies
- Cost management approaches
- Development workflow and tooling

## ADR Format

Each ADR follows this structure:

1. **Title**: Brief, descriptive name
2. **Status**: Proposed | Accepted | Deprecated | Superseded
3. **Context**: Background, problem statement, and constraints
4. **Decision**: What was decided and why
5. **Consequences**: Positive and negative outcomes, trade-offs, and mitigation strategies

## Naming Convention

ADRs are numbered sequentially:

```list
0001-container-apps-revision-mode-and-cost-management.md
0002-next-decision.md
0003-another-decision.md
```

## Creating a New ADR

1. Determine the next number in sequence
2. Create a new file: `NNNN-brief-title.md`
3. Use the template structure above
4. Start with status "Proposed"
5. Update to "Accepted" after team review/approval
6. Reference related ADRs when relevant

## ADR Lifecycle

- **Proposed**: Under discussion
- **Accepted**: Approved and implemented
- **Deprecated**: No longer valid but kept for reference
- **Superseded**: Replaced by a newer ADR (reference the new one)

## Current ADRs

- [ADR-0001](0001-container-apps-revision-mode-and-cost-management.md): Container Apps Revision Mode and Cost Management
- [ADR-0002](0002-azure-key-vault-for-secrets-management.md): Azure Key Vault for Secrets Management
- [ADR-0003](0003-handler-decoration-over-direct-service-calls.md): Handler Decoration Over Direct Service Calls
- [ADR-0004](0004-error-code-naming-convention.md): Error Code Naming Convention
- [ADR-0005](0005-shadow-db-pk-for-natural-key-aggregates.md): Shadow Database PK for Natural-Key Aggregates
- [ADR-0006](0006-explicit-new-on-stronglytypedid-partial-structs.md): Explicit `New()` on StronglyTypedId Partial Structs
- [ADR-0007](0007-in-repo-user-help-documentation.md): In-Repo User Help Documentation
- [ADR-0008](0008-policy-documentation-structure.md): Policy Documentation Structure
- [ADR-0009](0009-reference-data-feature-area.md): Reference Data as a Dedicated Feature Area
- [ADR-0010](0010-humanizer-for-ui-display-formatting.md): Humanizer for UI Display Formatting
- [ADR-0011](0011-envelope-encryption-for-sensitive-values.md): Envelope Encryption and a Second Key Vault for Sensitive Values
- [ADR-0012](0012-questpdf-for-printed-reports.md): QuestPDF for Printed Reports
- [ADR-0013](0013-live-updates.md): Live Updates over Postgres Notifications and Server-Sent Events

## Resources

- [Documenting Architecture Decisions](https://cognitect.com/blog/2011/11/15/documenting-architecture-decisions) by Michael Nygard
- [ADR GitHub Organization](https://adr.github.io/)
