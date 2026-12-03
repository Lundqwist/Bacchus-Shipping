# Stage 3: UX and visual design

> Stage owner: ___ · Milestone: *Stage 3: UX and visual design*

## What

Deciding **how the user moves through the site** (UX) and **how it looks** (UI), before or alongside coding:

- **User flows:** the steps a user takes for a goal, as boxes and arrows ("landing → age gate → shop → cart → checkout → confirmation").
- **Sitemap:** all pages and how they link.
- **Wireframes:** rough grey sketches of each page's layout. Low-fidelity first (paper, Excalidraw), high-fidelity later (Figma).
- **Style guide:** colours, fonts, spacing, buttons, with accessibility rules (contrast).

## Why

Moving a box in a sketch takes seconds; moving it in React takes an hour. Wireframes also let all three of you agree
on what is being built before anyone codes, and they are what you show users for early feedback.

## How

1. Draw the **user flow** for each main story from stage 2.
2. Make a **sitemap** from the flows.
3. Sketch **low-fi wireframes** for the key pages, mobile first (the smallest screen forces priorities).
4. Test them: give someone a task ("buy a cider") and watch where they hesitate.
5. Define the **style guide**: palette, typography, components, and check contrast (WCAG AA: 4.5:1 for text).
6. Plan for **languages** and **accessibility** now: alt texts, keyboard use, text that may be longer in Swedish.

## In Bacchus Shipping

```mermaid
flowchart LR
    L[Landing: shop front picture] -->|door| AG[Age gate] --> H[Shop home] --> P[Drinks] --> D[Product] --> C[Cart] --> CO[Checkout] --> OC[Confirmation]
    L -->|delivery carts| S[Staff sign-in] --> ST[Staff room]
    L -->|Christmas tree| CA[Campaigns]
```

| Design decision | Where |
|---|---|
| Landing page = one picture with clickable hotspots (door, carts, tree); buttons below on tall phones | [`Landing.tsx`](../../client/src/pages/Landing.tsx), README |
| Interior picture as background, content on a 60% see-through cream panel so text never sits on the picture | `client/src/index.css`, commits `79affeb` and `30652dd` |
| Navy / gold / cream palette, contrast measured page by page | README → Launch checklist #13 (it lists what still fails) |
| One clear call to action per page | Launch checklist #20 |
| Mobile checked at 375×812 | Launch checklist #14, `docs/screenshots/phone-*.jpg` |
| Images made small by a script, not by hand | [`design/make-assets.py`](../../design/make-assets.py) |
| Whole site in English and Swedish | `client/src/i18n.tsx`, `client/src/sv.ts` |

The screenshots in [`docs/screenshots/`](../screenshots/) are the finished design. The exercise is to draw what should
have come *before* them.

## Your turn

1. Draw the **sitemap** of all 19 pages in `client/src/pages/` (who can see each one: anyone, customer, staff, driver, admin).
2. Draw **user flows** for: customer buys, staff prepares, driver delivers (including the refused-delivery path).
3. Make **low-fi wireframes** of Landing, Products and Checkout, mobile and desktop, *without* looking at the screenshots first. Then compare.
4. Write a one-page **style guide** from `client/tailwind.config.js` and `index.css`.
5. Fix or plan a fix for one of the contrast problems listed in checklist #13.

## Done when

- [ ] Sitemap with access levels
- [ ] Three user flows, including an unhappy path
- [ ] Wireframes for three pages, mobile and desktop
- [ ] Style guide with contrast notes
- [ ] Reflection below filled in

## Our reflection

- **What we actually did:**
- **What we'd do differently:**
- **Open questions:**
