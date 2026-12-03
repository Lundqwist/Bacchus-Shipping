# Stage 1: Idea and requirements

> Stage owner: ___ · Milestone: *Stage 1: Idea and requirements*

## What

Turning a vague idea ("an online booze delivery service") into a clear description of **the problem, the users,
the goals and the limits**. Two outputs:

- A **project brief** (one page): problem, target users, goals, scope, constraints, success criteria.
- A **requirements list**: *functional* requirements (what the system does) and *non-functional* ones (how well:
  security, speed, accessibility, languages, law).

## Why

Everything later depends on this. A missing requirement found in week 1 costs a sentence; found in the last week it
costs a rewrite. Requirements also decide what you **don't** build, which is how a three-person team finishes on time.

## How

1. **Problem statement:** one or two sentences. *Who* has *what problem*, and *why* existing options aren't enough.
2. **Stakeholders and users:** everyone who uses or is affected by the system. List them; each becomes a role later.
3. **Goals and success criteria:** measurable if you can ("a customer can order in under 3 minutes").
4. **Constraints:** time, team size, required tech (the course), law, budget (free tools only).
5. **Requirements:** brainstorm on a whiteboard, then sort with **MoSCoW**:
   *Must* have, *Should* have, *Could* have, *Won't* have (this time).
6. **Risks:** what could stop the project, and what you'd do about it.

## In Bacchus Shipping

| Part | Where you find it |
|---|---|
| Problem and product | First lines of the [README](../../README.md): drinks shop with home delivery in a two-hour window |
| Users (roles) | Customer, Distributor (shop staff), Driver, Admin: `Role` in [`docs/schema.dbml`](../schema.dbml) |
| A must-have born from law | Age checks three times (age gate, date of birth at registration, ID check by the driver), minimum age 20 (`Shop:MinimumAge` in `server/appsettings.json`) |
| Non-functional requirements | README → *Launch checklist*: HTTPS, privacy, contrast, mobile, speed, spam protection |
| Language requirement | English and Swedish across the whole site |
| A "Won't have (this time)" | Card payment: README says pay on delivery, Stripe test mode is a stretch goal and not built |
| A constraint found during the work | Systembolaget has no open product API, so real drinks came from Open Food Facts |

**A real-world lesson:** in Sweden, retail sale of strong alcohol to consumers is largely Systembolaget's monopoly.
A real company would have to check the law *before* writing code; that one requirement can change the whole idea
(for example to B2B, alcohol-free only, or a school demo). Research like this belongs in stage 1.

## Your turn

1. Write the **project brief** as it should have looked on day one (one page, in this folder or on Miro).
2. List **at least 15 requirements** found in the finished app and sort them with MoSCoW. Mark 3 non-functional ones.
3. Write **5 risks** (technical, legal, team) with a counter-measure each.
4. Discuss: which requirement, if it had been missed, would have been most expensive to add late? Why?

## Done when

- [ ] Brief: problem, users, goals, scope, constraints, success criteria
- [ ] Requirements list sorted with MoSCoW, functional and non-functional marked
- [ ] Risk list with counter-measures
- [ ] Reflection below filled in

## Our reflection

- **What we actually did:**
- **What we'd do differently:**
- **Open questions:**
