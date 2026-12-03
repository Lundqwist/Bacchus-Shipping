# Stage 2: User stories and backlog

> Stage owner: ___ · Milestone: *Stage 2: User stories and backlog*

## What

Requirements rewritten from the **user's point of view**, small enough to build in a few days, collected in one
ordered list: the **product backlog**.

A user story: **As a** *role*, **I want** *something*, **so that** *a reason*.
Each story has **acceptance criteria**: testable sentences that say when it is done, often in the form
*Given … when … then …*.

Related ideas:

- **Epic:** a big story split into smaller ones (for example "Checkout").
- **Estimate:** relative size in story points (1, 2, 3, 5, 8) or T-shirt sizes (S, M, L).
- **Definition of Done (DoD):** what is true of *every* finished story (reviewed, tested, merged, works on mobile…).
- **INVEST:** a good story is Independent, Negotiable, Valuable, Estimable, Small, Testable.

## Why

Stories keep the team building things users need, in an order that delivers value early. Acceptance criteria are the
bridge to testing (stage 8): a good criterion becomes an automated test almost word for word.

## How

1. Take each role from stage 1 and brainstorm what they need to do (sticky notes per role on the whiteboard).
2. Group them into epics.
3. Write each as a user story with 2–5 acceptance criteria.
4. Estimate together (Planning Poker: everyone shows a number at once, discuss the highest and lowest).
5. Order the backlog: value first, risk early, dependencies respected.
6. Agree on a Definition of Done.

## In Bacchus Shipping

Stories you can read straight out of the code:

| Role | Story | Acceptance criterion in the code |
|---|---|---|
| Customer | As a customer I want to place an order so that drinks are delivered to me | `Placing_an_order_saves_totals_takes_stock_and_empties_the_cart` in [`OrderServiceTests.cs`](../../tests/BacchusShipping.Tests/OrderServiceTests.cs) |
| Customer | …I want to cancel an order so that I'm not charged for a mistake | `Cancelling_a_placed_order_puts_the_stock_back`; README: only until the shop starts preparing |
| Customer | …I want to order again in one click | `Reorder_skips_products_that_are_gone` |
| Distributor | As staff I want to prepare orders and keep stock so that orders go out right | `Staff.tsx`, `POST /api/staff/orders/{id}/prepare`, `PUT …/{id}/stock` |
| Driver | As a driver I can only hand over drinks after checking ID, so that we never sell to minors | `Full_delivery_flow_requires_an_id_check`, `Refused_delivery_cancels_the_order_and_restocks` |
| Admin | As an admin I want to see visits, orders and revenue | Admin → Analytics, `GET …/analytics` |
| Shop owner | Prices can't be changed by the customer's browser | `Prices_come_from_the_product_not_the_cart` |

Notice how the test **names** already read like acceptance criteria. That's the link between stories and tests.

## Your turn

1. Write **20–30 user stories** for the finished app, at least three per role. Each with acceptance criteria.
2. Group them into **5–7 epics** (for example: Catalogue, Accounts and age, Cart and checkout, Staff, Delivery, Admin, Launch).
3. Do a round of **Planning Poker** on 10 of them.
4. Put the stories as issues on the board (label `user-story`) or as a list here.
5. Write the team's **Definition of Done**.

## Done when

- [ ] Every role has stories; every story has acceptance criteria
- [ ] Stories grouped into epics and estimated
- [ ] Backlog ordered, with a written reason for the top 5
- [ ] Definition of Done agreed
- [ ] Reflection below filled in

## Our reflection

- **What we actually did:**
- **What we'd do differently:**
- **Open questions:**
