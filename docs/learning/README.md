# Learning the code of Bacchus Shipping

Bacchus Shipping is a full-stack web shop: a **React** client, an **ASP.NET Core** API and a **SQL Server Express**
database. This folder takes the finished code apart, one technology at a time, and explains **what** each part is,
**why** we used it and **how** it is used in our code.

## The topics

Read them in this order: it follows the data from the database up to the browser, then tests and publishing.

| # | Topic | Questions it answers |
|---|---|---|
| 1 | [The stack and one request](01-the-stack-and-one-request.md) | Which parts exist, why this stack, and what happens when someone clicks *Add to cart*? |
| 2 | [SQL Server Express](02-sql-server-express.md) | Why SQL Server Express, how we connect, what the tables look like |
| 3 | [Entity Framework Core](03-entity-framework-core.md) | Why an ORM, code-first entities, relationships, migrations, seed data, concurrency |
| 4 | [ASP.NET Core Web API](04-aspnet-core-web-api.md) | Startup, dependency injection, the middleware pipeline, controllers, validation, errors |
| 5 | [Services and business rules](05-services-and-business-rules.md) | Why rules live in services, `Rules.cs`, `OrderService`, a fake clock |
| 6 | [Authentication and security](06-authentication-and-security.md) | Cookie sign-in, password hashing, claims and roles, rate limiting, security headers, HTTPS |
| 7 | [React and TypeScript](07-react-and-typescript.md) | Components, hooks, routing, context, guards, `api.ts`, the dev proxy |
| 8 | [Tailwind CSS](08-tailwind-css.md) | Why utility classes, our theme, responsive design, our own CSS |
| 9 | [English and Swedish](09-english-and-swedish.md) | Translation in the client, the API and the database |
| 10 | [Testing with xUnit](10-testing-with-xunit.md) | Facts and theories, the in-memory database, what is and isn't tested |
| 11 | [Build and publish](11-build-and-publish.md) | Production build, one server for both, environments, caching, our Python scripts |

Every topic has the same three parts:

- **What it is:** the technology in a few sentences.
- **Why we used it:** the reasons, and what we could have used instead.
- **How we use it:** the important code, with links to the files.

## The board

[Bacchus Shipping: learning the code](https://github.com/users/Lundqwist/projects/5) has one card per topic. Assign
yourself to the topics you read, and move the card *Todo → In Progress → Review → Done* as you go.

## Team

Kim Lindberg, Bjarne Lundqwist and John Young: one school group, working as equals.
