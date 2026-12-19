# PROJ-210 · RBAC authorization by functional floor and department

[Tiếng Việt](PROJ-210.vi.md)

> Sample ticket for the PR-512 example (not a real ticket). Use it with `check --ticket` so the tool checks AC/BR coverage.

## Acceptance criteria
- AC-1: A user without the endpoint's permission gets 403.
- AC-2: A user only sees orders of the tenants assigned to them.
- AC-3: A user assigned to several tenants sees data from all of them.
- AC-4: A role change takes effect immediately, without signing in again.

## Business rules
- BR-1: The Admin role has every permission.

## Related docs
- AUTH-01 §4
