# Stage 4: Data model

> Stage owner: ___ · Milestone: *Stage 4: Data model*

## What

Deciding **what the system stores** and how it fits together: entities (tables), their attributes (columns),
keys, and relationships (one-to-many, one-to-one). Drawn as an **ER diagram** and later turned into code
(Entity Framework entities and migrations).

Key terms: primary key (PK), foreign key (FK), cardinality (1–1, 1–N, N–M), **normalisation** (each fact stored once),
constraints (unique, not null), indexes.

## Why

The database outlives every page and every framework. A wrong model leaks into every controller and every query, and
changing it after real orders exist is hard (you need migrations that keep old data). Thinking it through on paper is cheap.

## How

1. Underline the **nouns** in your user stories: those are candidate entities (user, product, order, delivery…).
2. For each entity, list the attributes and pick the primary key.
3. Find the **relationships** and their cardinality ("one order has many order items").
4. Normalise: no repeated groups, no copied data, unless you copy on purpose (see below).
5. Draw it (dbdiagram.io with DBML, draw.io or Mermaid) and walk each user story through the diagram.
6. Turn it into code-first entities and a first migration.

## In Bacchus Shipping

The model is in [`docs/schema.dbml`](../schema.dbml) (paste it into dbdiagram.io), the code in
[`server/Models/Entities.cs`](../../server/Models/Entities.cs) and [`ApplicationDbContext.cs`](../../server/Models/ApplicationDbContext.cs).

```mermaid
erDiagram
    Users ||--o{ Addresses : has
    Users ||--o{ CartItems : has
    Users ||--o{ Orders : places
    DeliveryZones ||--o{ Addresses : contains
    Categories ||--o{ Products : groups
    Products ||--o{ CartItems : in
    Products ||--o{ OrderItems : in
    Orders ||--|{ OrderItems : contains
    Addresses ||--o{ Orders : "delivered to"
    Campaigns |o--o{ Orders : "discounts"
    Orders ||--o| Deliveries : "has one"
    Users |o--o{ Deliveries : drives
```

Decisions worth understanding:

| Decision | Why |
|---|---|
| `OrderItems.UnitPrice` copies the product's price | Deliberate de-normalisation: if the price changes tomorrow, old orders must still show what was paid |
| `Orders.Subtotal`, `DeliveryFee`, `Total` stored | Same reason: a receipt must never change |
| `Products.Stock` is a **concurrency token** | Two customers can't both buy the last bottle; the second save fails and is retried/refused |
| `Products.IsActive` instead of deleting | Old orders point at old products (the made-up drinks 1001–5005 are hidden, not deleted) |
| `Users.Role` as one text column | Simple: one role per user is enough here. A `Roles` table would be needed if a user could have several |
| `Deliveries` separate from `Orders` | A delivery has its own life (assigned, picked up, refused) and its own person (the driver) |
| `PageViews (Day, Path)` unique, no user id | Analytics without personal data |
| Migrations `InitialCreate` → `SwedishTexts` → `OpenFoodFactsProducts` in `server/Migrations/` | The model changed twice after the first version: that's normal, and migrations keep the data |

## Your turn

1. From your stage 2 stories, list the nouns and draw your **own** ER diagram *before* opening `schema.dbml`. Compare.
2. Explain each relationship's cardinality out loud (why is `Orders → Deliveries` one-to-one?).
3. Find one place where the model is **not** normalised and explain why that's right (or wrong).
4. Design a change: customers can save **favourite drinks**. What table, keys and migration?
5. Open the three migrations and describe in one sentence what each one changed.

## Done when

- [ ] Own ER diagram, compared with the real one, differences explained
- [ ] Every de-normalised column justified
- [ ] One designed change (favourites) with its migration described
- [ ] Reflection below filled in

## Our reflection

- **What we actually did:**
- **What we'd do differently:**
- **Open questions:**
