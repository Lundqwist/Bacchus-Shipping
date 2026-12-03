# Stage 8: Testing

> Stage owner: ___ · Milestone: *Stage 8: Testing*

## What

Showing that the system does what the acceptance criteria say, and keeps doing it after every change.

- **Unit tests:** one rule or function, no database, milliseconds ("is a person born on 29 February old enough?").
- **Integration tests:** several parts together, often with a test database ("placing an order takes stock and empties the cart").
- **End-to-end (E2E) tests:** a robot clicks through the real site (Playwright, Cypress).
- **Manual testing:** a written test plan a person follows, including exploratory testing ("try to break it").
- The **test pyramid:** many unit tests, fewer integration tests, few E2E tests.

## Why

Tests let you change code without fear. They also document the rules: a test name like
`Exactly_the_minimum_age_is_allowed` explains the business rule better than a comment. For an alcohol shop, the age
and price rules are exactly the things that must never silently break.

## How

1. Turn acceptance criteria into test names first, then write the tests (*Arrange, Act, Assert*).
2. Test the **edges**: exactly at the limit, one below, empty, too many, wrong user.
3. Keep rules in pure functions so they are easy to unit-test (stage 5).
4. Run all tests before every pull request (or automatically with GitHub Actions).
5. Write a manual test plan for what isn't automated (layout, language switch, mobile).

## In Bacchus Shipping

Tests are in [`tests/BacchusShipping.Tests`](../../tests/BacchusShipping.Tests) (xUnit, EF Core InMemory). Run them with `dotnet test`.

| File | Kind | Examples |
|---|---|---|
| [`RulesTests.cs`](../../tests/BacchusShipping.Tests/RulesTests.cs) | Unit | Age in whole years, leap-day birthdays, discount on goods not on the fee, rounding to whole öre, campaign end date inclusive, postal code → zone, time slots, spam checks, English/Swedish messages |
| [`OrderServiceTests.cs`](../../tests/BacchusShipping.Tests/OrderServiceTests.cs) | Integration (in-memory DB) | Order saves totals and takes stock, prices come from the product, zone minimum, out of stock, under age, someone else's address, cancel restocks, full delivery flow needs ID check, only the assigned driver |
| [`ImportedProductsTests.cs`](../../tests/BacchusShipping.Tests/ImportedProductsTests.cs) | Data quality | Every imported drink is complete and credited, alcohol matches category, ids/barcodes unique, every photo exists |

What's missing (good learning material):

- **No E2E tests** of the React pages.
- **No automatic test run** on GitHub (no Actions workflow).
- **InMemory isn't SQL Server:** it doesn't enforce every constraint, and the `Stock` concurrency token behaves differently. A test against a real database would catch more.
- **No frontend unit tests.**

## Your turn

1. Read the test **names** only, and write the business rules they describe as a list. Compare with the README's *Business rules*.
2. Find one rule in `Rules.cs` without an edge-case test and write the test (each of you a different rule).
3. Write a **manual test plan** of 15 steps for customer → staff → driver, in English and in Swedish, on phone size.
4. Add a **GitHub Actions** workflow that runs `dotnet test` on every pull request.
5. Stretch: one Playwright E2E test: age gate → add a drink → checkout page shows the total.

## Done when

- [ ] Rules list from test names
- [ ] At least three new tests merged through PRs
- [ ] Manual test plan written and run once
- [ ] Tests run automatically on pull requests
- [ ] Reflection below filled in

## Our reflection

- **What we actually did:**
- **What we'd do differently:**
- **Open questions:**
