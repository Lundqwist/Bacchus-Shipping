# Learning the project lifecycle from Bacchus Shipping

Bacchus Shipping is (mostly) finished. This folder works **backwards** from the finished code to the stages a team
would normally go through to get there: planning, design, coding, testing and launch. For each stage you learn
**what** it is, **why** it matters and **how** it is done, and then you find the evidence of it in our own project.

Be honest about one thing: the git history is short (a few large commits on 2026-12-01 and 2026-12-02), so many
documents a real team would have written first, such as user stories and wireframes, were never written. Rebuilding
them now is the exercise. Where something is missing, write it the way it *should* have looked before the code.

## The stages

| # | Stage | Main question | Main output |
|---|---|---|---|
| 1 | [Idea and requirements](01-idea-and-requirements.md) | What problem, for whom, within which limits? | Project brief, requirements list (MoSCoW) |
| 2 | [User stories and backlog](02-user-stories-and-backlog.md) | What can each kind of user do? | User stories with acceptance criteria, prioritised backlog |
| 3 | [UX and visual design](03-ux-and-visual-design.md) | How will it look and feel? | User flows, wireframes, style guide |
| 4 | [Data model](04-data-model.md) | What do we store, and how is it related? | ER diagram (`docs/schema.dbml`) |
| 5 | [Architecture and API](05-architecture-and-api.md) | How are the parts built and connected? | Architecture diagram, endpoint list |
| 6 | [Setup and ways of working](06-setup-and-ways-of-working.md) | How do three people work in one codebase? | Repo rules, branching, Definition of Done |
| 7 | [Building in sprints](07-building-in-sprints.md) | In what order do we build, and how do we track it? | Sprint plan, working increments |
| 8 | [Testing](08-testing.md) | How do we know it works? | Automated tests, manual test plan |
| 9 | [Launch and deployment](09-launch-and-deployment.md) | Is it ready for real users? | Launch checklist, production build |
| 10 | [Retrospective](10-retrospective.md) | What did we learn? | Retro notes, presentation |

Stages 1–5 are mostly **planning and design**, 6–8 mostly **coding**, 9–10 **finishing**. In real projects they
overlap: you go back to stage 2 every sprint, and the data model changes while you build.

## How to work with this as a team of three

**Tools (all free for three people):**

- **These Markdown files:** the "what, why, how" and your own notes. Edit them in pull requests so everyone reviews.
- **GitHub Issues and Milestones:** one milestone per stage, one issue per exercise. The issues link back here.
- **GitHub Projects board** ("Bacchus Shipping: learning the lifecycle"): columns *Todo → In progress → Review → Done*.
- **Miro or Excalidraw:** whiteboard work (brainstorming, user flows, wireframes, the retro). Free Miro allows three
  boards you can edit, so use them for *Requirements*, *Design* and *Retro*. Put a screenshot or link in the stage file.
- **dbdiagram.io / draw.io / Mermaid:** diagrams. Mermaid diagrams are written as text in Markdown and GitHub draws them.

**A rhythm that works:**

1. Pick one stage per session (1–2 hours). Rotate the **stage owner** so each person leads three or four stages.
2. Everyone reads the stage file first (10 min).
3. Split the exercises in the stage's issues between the three of you, do them, then compare.
4. The stage owner fills in **Our reflection** at the bottom of the file and opens a pull request; the other two review.
5. Move the stage's issues to *Done* and close the milestone.

**Every stage file has the same parts:** What · Why · How · In Bacchus Shipping · Your turn · Done when · Our reflection.

## Team

We work as equals, with no fixed roles. Owning a stage only means leading that session and filling in its reflection.

| Person | Stages owned here |
|---|---|
| Kim Lindberg | |
| Bjarne Lundqwist | |
| John Young | |
