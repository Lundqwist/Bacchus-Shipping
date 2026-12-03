# Stage 7: Building in sprints

> Stage owner: ___ · Milestone: *Stage 7: Building in sprints*

## What

Building the backlog in **short, fixed periods** (sprints, often 1–2 weeks). Each sprint:

1. **Sprint planning:** pick stories from the top of the backlog that fit; set a sprint goal.
2. **Daily stand-up** (15 min): what I did, what I'll do, what blocks me.
3. **Building:** stories move across the board *Todo → In progress → Review → Done*.
4. **Sprint review:** show working software.
5. **Retrospective:** improve how you work (see stage 10).

Two key ideas:

- **Vertical slices:** build a story through *all* layers (database, API, page) rather than "all the database first".
  After each sprint something works end to end.
- **Walking skeleton:** sprint 1 delivers the thinnest possible version of the whole system: sign in, see one
  product, nothing more, but deployed and tested. Everything else hangs on it.

## Why

Short cycles mean you find mistakes early, you always have something to show, and the plan adjusts to reality.
Vertical slices avoid the classic failure where every layer is "90% done" and nothing works.

## How

1. Order the backlog so dependencies come first (you can't check out without a cart).
2. Plan sprint 1 as the walking skeleton.
3. Track velocity (points done per sprint) to plan the next one honestly.
4. Keep the board up to date; it's the team's single source of truth.

## In Bacchus Shipping

The real history went fast and in big steps:

| Commit | What it added |
|---|---|
| [`1b9d254`](https://github.com/Lundqwist/Bacchus-Shipping/commit/1b9d254) | Almost the whole shop at once: catalogue, accounts, cart, checkout, staff, driver, admin, tests |
| [`f891cad`](https://github.com/Lundqwist/Bacchus-Shipping/commit/f891cad) | New shop front picture and interior background |
| [`7533ba0`](https://github.com/Lundqwist/Bacchus-Shipping/commit/7533ba0) | Swedish texts and real drinks from Open Food Facts |
| [`79affeb`](https://github.com/Lundqwist/Bacchus-Shipping/commit/79affeb), [`30652dd`](https://github.com/Lundqwist/Bacchus-Shipping/commit/30652dd) | Readability: panel under the page content |
| [`7dd91de`](https://github.com/Lundqwist/Bacchus-Shipping/commit/7dd91de), [`b7dade4`](https://github.com/Lundqwist/Bacchus-Shipping/commit/b7dade4) | README screenshots, MIT licence |
| [`2a9434b`](https://github.com/Lundqwist/Bacchus-Shipping/commit/2a9434b) | Beginner-friendly comments in every source file |

A plan a three-person team *could* have followed (two-week sprints):

| Sprint | Goal | Stories (examples) |
|---|---|---|
| 1 | Walking skeleton | Repo and skeleton, `Users` + `Products` tables, register/sign in, product list page, first test, runs on all three PCs |
| 2 | A customer can buy | Age gate, cart, addresses and delivery zones, checkout with time slots, order confirmation, rules tests |
| 3 | The shop can deliver | Staff room (prepare, stock), assign driver, driver page with ID check and refusal, order history, cancel |
| 4 | Make it a real shop | Campaigns, admin (users, roles, analytics), real drinks import, English/Swedish |
| 5 | Launch quality | Launch checklist (privacy, terms, SEO, contrast, mobile, spam protection, 404), production build, README |

## Your turn

1. Map your stage 2 stories onto the five sprints above (or make your own plan). Check that every sprint ends with something that works end to end.
2. For sprint 2, split each story into **tasks** for three people so nobody waits for anyone. Who builds the API endpoint, who the page, who the tests?
3. Pick one finished feature (for example delivery zones) and list the files it touches in every layer: `schema.dbml`, `Entities.cs`, migration, `Rules.cs`, controller, `api.ts`, page, test. That list *is* a vertical slice.
4. Run a **mini-sprint** of one week on a small new story (for example "favourite drinks" from stage 4 or the Stripe stretch goal), with stand-ups, branches, PRs and a review at the end.

## Done when

- [ ] Sprint plan with goals, every story placed
- [ ] One sprint broken down into tasks for three people
- [ ] One feature traced as a vertical slice
- [ ] Optional: one real mini-sprint done
- [ ] Reflection below filled in

## Our reflection

- **What we actually did:**
- **What we'd do differently:**
- **Open questions:**
