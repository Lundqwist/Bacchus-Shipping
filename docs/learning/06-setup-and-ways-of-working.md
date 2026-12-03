# Stage 6: Setup and ways of working

> Stage owner: ___ · Milestone: *Stage 6: Setup and ways of working*

## What

Everything that lets **three people build one codebase without stepping on each other**:

- Repository layout, `.gitignore`, README with "how to run it".
- **Branching strategy:** for example GitHub Flow (`main` is always working; every change is a short branch → pull request → review → merge).
- **Pull requests and code review:** at least one other person reads every change.
- **Conventions:** naming, commit messages, formatting.
- **Secrets handling:** what may and may not be committed.
- **Team agreements:** who facilitates what, meetings, how you decide, Definition of Done. Scrum names roles
  (Scrum Master, Product Owner, developers); a small team of equals can rotate those duties instead of assigning them.

## Why

Without agreements, three people produce merge conflicts, "it works on my machine", and a `main` that doesn't build.
Code review spreads knowledge: if only one person understands the checkout, the team has a single point of failure.

## How

1. Create the repo with a README, a `.gitignore` for the stack, and a licence.
2. Add the skeleton: empty API, empty client, test project, all building.
3. Protect `main`: changes only through pull requests with one approval (GitHub → Settings → Branches).
4. Agree on branch names (`feature/checkout`, `fix/age-gate`) and commit messages (imperative: "Add delivery zones").
5. Put secrets in environment variables or user secrets, never in git.
6. Write the team agreement: who facilitates what (fixed or rotating), when you meet (daily stand-up, sprint planning, review, retro), how you decide.

## In Bacchus Shipping

| Practice | What we did | What a team would normally do |
|---|---|---|
| Starting point | Built from our `ECommerceWebsite` template (README) | Same: a template saves the first week |
| Layout | `client/`, `server/`, `tests/`, `design/`, `docs/`, `scripts/`, one solution file `BacchusShipping.slnx` | ✔ |
| `.gitignore` | [`.gitignore`](../../.gitignore): build output, `node_modules`, local secrets | ✔ |
| Secrets | `client/.env` is committed on purpose and says why nothing secret may go there; real settings are env vars (README → Production build) | ✔ |
| Branching | **Everything on `main`**, 8 commits, no pull requests | Feature branches + PRs, one approval each |
| Commits | Few and very large (the comments commit `2a9434b` touched 73 files) | Many small commits, one idea each |
| Roles | No fixed roles: all three work as equals across planning, backend, frontend and testing | Works well for a small team, as long as you agree how decisions are made and rotate who facilitates meetings and reviews |
| Licence | MIT, with a note that the Open Food Facts data keeps its own licence | ✔ |

The honest lesson here: the project's *code* is in good shape, but its *history* doesn't show teamwork. For the
next project (and for this learning exercise), work in branches and pull requests.

## Your turn

1. Write the **team agreement** for three equals: who facilitates what (rotating), meetings, how you decide, how you handle a stuck task.
2. Turn on **branch protection** for `main` (require a pull request and one approval).
3. Each of you: make a branch, change one thing in your stage file, open a PR, and review someone else's. Practise review comments that are kind, specific and actionable.
4. Each of you: clone the repo on your own PC and get it running from the README alone. Note every step that was unclear and fix the README.
5. Write a `CONTRIBUTING.md`: branch names, commit style, how to run tests before a PR.

## Done when

- [ ] Team agreement written
- [ ] `main` protected; every change since goes through a PR
- [ ] All three have the app running locally
- [ ] `CONTRIBUTING.md` merged through a reviewed PR
- [ ] Reflection below filled in

## Our reflection

- **What we actually did:**
- **What we'd do differently:**
- **Open questions:**
