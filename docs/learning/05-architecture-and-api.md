# Stage 5: Architecture and API

> Stage owner: ___ · Milestone: *Stage 5: Architecture and API*

## What

The **big picture of the code**: which parts exist, what each is responsible for, and how they talk. For a web shop:

- **Client** (React) shows pages and calls the API.
- **API** (ASP.NET Core) owns the rules and the data; it answers HTTP requests with JSON.
- **Database** (SQL Server) stores everything.
- **Contract** between client and API: the list of endpoints (method, URL, request, response, who may call it).

Also decided here: authentication (who are you?), authorisation (what may you do?), where business rules live,
and how errors are reported.

## Why

Three people can work in parallel only if the boundaries are clear: once the endpoint list is agreed, the frontend
can build against it while the backend builds it. Architecture also decides security: rules that live only in the
browser can be bypassed.

## How

1. Pick the layers and draw them (boxes and arrows).
2. Decide **where rules live**: in a service layer the controllers call, never only in the client.
3. List the **endpoints** from the user stories: `GET /api/products`, `POST /api/orders`… with the role that may call each.
4. Choose authentication (cookie, JWT…) and how roles are checked.
5. Agree on error format and status codes (400 validation, 401 not signed in, 403 wrong role, 404, 409 conflict).
6. Write it down: a diagram plus the endpoint list (OpenAPI or a Postman collection).

## In Bacchus Shipping

```mermaid
flowchart LR
    B[Browser: React 18 + TypeScript<br/>client/src] -- "fetch /api/... (cookie)" --> C[Controllers<br/>server/Controllers]
    C --> S[Services: OrderService, UserService, Rules<br/>server/Services]
    S --> E[EF Core 10<br/>ApplicationDbContext]
    E --> DB[(SQL Server Express<br/>BacchusShipping)]
```

| Decision | Where | Why |
|---|---|---|
| Thin controllers, rules in services | [`Rules.cs`](../../server/Services/Rules.cs) (age, totals, zones, time slots, spam), [`OrderService.cs`](../../server/Services/OrderService.cs) | Rules can be unit-tested without HTTP, and every endpoint uses the same rule |
| Cookie authentication with `PasswordHasher`, no ASP.NET Identity | [`Startup.cs`](../../server/Startup.cs), [`AccountController.cs`](../../server/Controllers/AccountController.cs) | Simpler than Identity for four fixed roles; `HttpOnly` + `Secure` cookie keeps it away from scripts |
| Role-based `[Authorize(Roles = …)]` | [`StaffControllers.cs`](../../server/Controllers/StaffControllers.cs) | The server, not the menu, decides who may prepare orders or deliver |
| Prices read from the database at checkout | `OrderService.PlaceOrder` | Never trust prices sent by the browser |
| `GET /api/.../quote` lists problems instead of throwing | `Quote_lists_problems_instead_of_throwing` | Checkout can show all problems at once |
| Rate limiting, security headers, compression | [`WebInfrastructure.cs`](../../server/Services/WebInfrastructure.cs) | Security and speed for free |
| One origin in production (API serves the built client) | [`scripts/publish.ps1`](../../scripts/publish.ps1) | No CORS, cookies just work |
| Endpoint contract | [`docs/BacchusShipping.postman_collection.json`](../BacchusShipping.postman_collection.json) | Import into Postman to try every endpoint |

## Your turn

1. Draw the architecture yourselves, then compare with the diagram above.
2. Make an **endpoint table** from `server/Controllers` (method, URL, role, what it does). There are 56 endpoints: split them three ways.
3. Follow one request **end to end**: from the *Place order* button in `Checkout.tsx` through `api.ts`, the controller,
   `OrderService.PlaceOrder`, to the database. Write each step down.
4. Try it: import the Postman collection, sign in as `driver`, and try to mark a delivery delivered without the ID check. What does the API answer, and where in the code is that decided?
5. Discuss: what would change if a mobile app had to use the same API?

## Done when

- [ ] Architecture diagram drawn and explained
- [ ] Endpoint table with roles
- [ ] One request traced end to end
- [ ] Reflection below filled in

## Our reflection

- **What we actually did:**
- **What we'd do differently:**
- **Open questions:**
