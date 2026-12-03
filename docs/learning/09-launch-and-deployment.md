# Stage 9: Launch and deployment

> Stage owner: ___ · Milestone: *Stage 9: Launch and deployment*

## What

Getting from "works on our PCs" to "real people can use it safely":

- **Launch checklist:** legal pages, security, accessibility, SEO, speed, mobile, error pages.
- **Configuration per environment:** Development vs Production (connection strings, URLs, secrets, demo data off).
- **Build and deploy:** a repeatable script, database migrations, HTTPS.
- **After launch:** monitoring, analytics, backups, a way to roll back.

## Why

Launch problems are public. A missing privacy policy is a legal problem (GDPR), a missing HTTPS is a security
problem, and a slow page loses customers. A checklist turns "I think we're done" into "we checked".

## How

1. Write the checklist early and tick items off during the sprints, not on the last day.
2. Separate config from code: environment variables for anything that differs per environment.
3. Make the build one command, and test the production build locally before deploying.
4. Run database migrations as an explicit step.
5. Decide where it runs (a VPS, Azure App Service, a NAS with Docker…) and how HTTPS is provided.

## In Bacchus Shipping

| Part | Where |
|---|---|
| 20-item launch checklist, each with where/how | README → *Launch checklist* |
| Privacy policy and terms in both languages | [`Privacy.tsx`](../../client/src/pages/Privacy.tsx), [`Terms.tsx`](../../client/src/pages/Terms.tsx) |
| HTTPS redirect + HSTS outside Development, `Secure` + `HttpOnly` cookie | [`Startup.cs`](../../server/Startup.cs) |
| No cookie consent needed: only strictly necessary storage, one-time notice | [`CookieNotice.tsx`](../../client/src/components/CookieNotice.tsx) |
| SEO: per-page meta, `sitemap.xml` and `robots.txt` from the live catalogue | `client/src/site.ts`, `SeoController` |
| Cookieless analytics | `PageViews` table, Admin → Analytics |
| Production build: client into `server/wwwroot`, API to `publish/` | [`scripts/publish.ps1`](../../scripts/publish.ps1) |
| Production config by env vars; no auto-migration or demo accounts in Production | README → *Production build* |
| Known open item | Checklist #13: some small text colours still fail contrast |

Not done: the site isn't deployed anywhere public yet, and there's no backup or monitoring plan.

## Your turn

1. Go through the 20 checklist items and **verify each one yourselves** (split 7/7/6). Note anything that is not true any more.
2. Build the production version locally (`scripts\publish.ps1 -ClientOnly`, then `dotnet run --launch-profile production-like` in `server`) and check it at https://localhost:5111.
3. Write a **deployment plan** for one real host of your choice: where it runs, database, HTTPS, env vars, how to deploy an update, how to roll back, backups.
4. Run Lighthouse (Chrome DevTools) on three pages and record the scores. Fix one thing.

## Done when

- [ ] Checklist re-verified, problems written down as issues
- [ ] Production build run locally
- [ ] Deployment plan written
- [ ] Lighthouse scores recorded
- [ ] Reflection below filled in

## Our reflection

- **What we actually did:**
- **What we'd do differently:**
- **Open questions:**
