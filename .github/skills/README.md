# Project skills

These project-scoped skills provide focused guidance for this .NET 10 ASP.NET
Core Web API. They are loaded on demand by compatible coding agents.

## GitHub Awesome Copilot

The following skills come from the MIT-licensed
[GitHub Awesome Copilot](https://github.com/github/awesome-copilot) collection:

- `dotnet-best-practices`: general C# and .NET practices.
- `ef-core`: Entity Framework Core usage and data access.
- `csharp-async`: asynchronous C# patterns.
- `csharp-xunit`: xUnit tests.
- `dotnet-design-pattern-review`: review design pattern use.
- `architecture-blueprint-generator`: document a codebase's architecture.
- `create-architectural-decision-record`: write architecture decision records.
- `api-breaking-change-detector`: compare API contracts with JavaScript or
  TypeScript clients, when such clients are present.
- `containerize-aspnetcore`: containerization guidance for ASP.NET Core.

The API uses MVC controllers rather than Minimal APIs, so a Minimal API-specific
skill was intentionally not added. The chat's `dotnet-webapi` guidance is a
better fit for controller endpoint implementation.

## Microsoft HVE Core

`architecture` is copied from Microsoft's
[HVE Core](https://github.com/microsoft/hve-core) architecture skill. It covers
ADRs, C4 modeling, architecture reviews, SLOs, diagrams, and telemetry. Some
modes are Azure-specific. See the skill's `SKILL.md` for mode routing and
license/attribution details; all of its supporting files are kept alongside it.
