# Copilot instructions

- Read `.github/prompts/poker-planning.prompt.md` before changing the project.
- Work one implementation phase at a time and stop at the end of a phase until the user confirms the next one.
- Do not introduce database, ORM, Redis, external persistence or unrelated infrastructure.
- Keep server state in memory and treat the backend as the source of truth.
- Do not expose secret participant or administrative credentials to other clients or logs.
- Preserve public/private/revealed DTO separation.
- Use existing project conventions and add focused tests for new behavior.
