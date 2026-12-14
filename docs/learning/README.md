# Learning the code of Bacchus Shipping

Bacchus Shipping is a full-stack web shop: a **React 18 + TypeScript** client, an **ASP.NET Core (.NET 10)** API
and a **MySQL** database reached through **EF Core**. This folder takes the finished code apart, one technology at a
time, and explains **what** each part is, **why** we used it and **how** it is used in our code, with real
excerpts from the project.

## The topics

Read them in this order: it follows the data from the database up to the browser, then tests and publishing.

| # | Topic | Questions it answers |
|---|---|---|
| 1 | [The stack and one request](01-the-stack-and-one-request.md) | Which parts exist, why this stack, and what happens when someone clicks *Add*? |
| 2 | [MySQL](02-mysql.md) | How we install MySQL, keep the password out of Git, column types, the `DateOnly` converter |
| 3 | [Entity Framework Core](03-entity-framework-core.md) | Entities, the `DbContext`, relationships, migrations, seed data, LINQ, concurrency |
| 4 | [ASP.NET Core Web API](04-aspnet-core-web-api.md) | Startup, dependency injection, the middleware pipeline, controllers, validation, errors |
| 5 | [Services and business rules](05-services-and-business-rules.md) | Why rules live in services, `Rules.cs`, `OrderService`, a fake clock, the order flow |
| 6 | [Authentication and security](06-authentication-and-security.md) | Password hashing, cookie sign-in, claims and roles, rate limiting, spam checks, security headers |
| 7 | [React and TypeScript](07-react-and-typescript.md) | Routing, guards, hooks, context, `api.ts`, the dev proxy |
| 8 | [Tailwind CSS](08-tailwind-css.md) | Why utility classes, our theme, our own CSS, responsive design |
| 9 | [English and Swedish](09-english-and-swedish.md) | Translation in the client, the API and the database |
| 10 | [Testing with xUnit](10-testing-with-xunit.md) | Facts and theories, a fake clock, the in-memory database, what is and isn't tested |
| 11 | [Build and publish](11-build-and-publish.md) | Production build, one server for both, environments, caching, our Python scripts, SEO |

Every topic has the same three parts:

- **What it is:** the technology in a few sentences.
- **Why we used it:** the reasons, and what we could have used instead.
- **How we use it:** the important code, copied from the project, with links to the exact lines.

The code excerpts are sometimes shortened; `...` marks where lines were left out. Line links point at the code as
it was when these pages were written, so if a link lands a few lines off, search the file for the method name.

## Running it while you read

1. MySQL running with a `bacchus_shipping` database and the connection string in user secrets (topic 2).
2. `dotnet run` in `server` (API on http://localhost:5110; creates the tables and the demo accounts).
3. `npm install` once, then `npm start` in `client` (shop on http://localhost:3110).
4. `dotnet test` from the repository root runs the tests (no MySQL needed).

Demo accounts in Development: `admin` / `admin123`, `distributor` / `distributor123`, `driver` / `driver123`,
`user` / `user123`.

## Optional code-navigation tool: Serena

Serena is an optional coding assistant that uses language-server information to navigate code by symbols and references,
trace callers across files, and support focused edits or renames. It is most useful when exploring unfamiliar code or
making multi-file changes; for a straightforward build error or missing installed dependency, the compiler output and
package manager are usually quicker.

This repository's [Serena project configuration](../../.serena/project.yml) enables the TypeScript language server for
the workspace. Serena's language-server features are therefore configured for the client, not the C# API. Serena
complements, but does not replace, builds and tests.

## The board

[Bacchus Shipping: learning the code](https://github.com/users/Lundqwist/projects/5) has one card per topic. Assign
yourself to the topics you read, and move the card *Todo → In Progress → Review → Done* as you go.

## Team

Kim Lindberg, Bjarne Lundqwist and John Young: one school group, working as equals.
