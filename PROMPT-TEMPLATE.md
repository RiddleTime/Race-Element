# Reusable Prompt Template — Race Element UX task workflow

> Use this template for **EVERY** task in this repo. Put the task you want
> into the TASK field below (taken from `ux-design-tasklist.md`). The whole
> workflow is mandatory for every task.


## TASK (specified from `ux-design-tasklist.md`)

```
TASK: <describe or quote the exact task from ux-design-tasklist.md>
     # e.g. "the Conthrax font loading task under Performance (P1 — High)"
     # Be reasonably specific so the agent can find the exact task in the list.
```

---

Spawn a TEAM OF AGENTS to complete exactly ONE task from the
task list above. Find it in the ux-design-tasklist and treat it as the goal you're going to complete. Follow this workflow, and STOP at every
yes/no gate until I answer. Work Synchronously. Do not work in a seperate workspace but work on the local pages branch. DO NOT USE GIT WORKTREES.

### 1) LOCATE & CONFIRM (blocking)
- Read `ux-design-tasklist.md` and find the ONE task that matches the TASK field above.
- Show me, BEFORE starting:
  - a) the exact task text you'll do (quoted verbatim from the list),
  - b) which files you expect to change,
  - c) any script/tool you intend to use.
- Triple check if the work hasn't been done already, and if so make sure it could be better and then proceed as it were the actual TASK.
- Ask me: **"May I proceed? (yes / no)"**
- Do NOT start work until I say yes.

### 2) TOOLS — C# .NET ONLY (with confirmation)
- If the task needs any script (search, conversion, generation, etc.), write it in **C# .NET**.
- FIRST check which .NET SDK(s) exist on my machine (e.g. `dotnet --list-sdks`) and use one that is present.
- **HARD CONSTRAINT:** do NOT create a full C# project/solution (`.csproj`, `.sln`, folders, `obj/`, `bin/`). The ENTIRE program must live in a **SINGLE `.cs` file**, runnable as a script (e.g. `dotnet run Program.cs` or script-mode `dotnet X.cs`).
- Before writing any C# program, confirm with me: **"Do you want me to write a C# program for this, and why? (yes / no)"**. State clearly why a program is needed (e.g. no simple CLI/npm step exists for the conversion) and exactly what it will do.

### 3) QUALITY GATES (eslint + prettier + build)
- **During development:** after writing or modifying any code, run these quickly to catch errors early — it is often much faster than debugging by hand:
  - `npx eslint --fix` — lint and auto-fix.
  - `npx prettier --write .` — format to match `.prettierrc`.
  - `npm run build` — a full build will surface type errors, broken imports, and template errors that linters won't catch. If the build fails, fix the reported errors and re-run until clean.
  - `npm run test:integration` - an integration test that tests various behavior on the website, present your changes when adjusting or adding new behavior.
- **In the wrap-up (mandatory):** re-run all three one final time so the final state is verified:
  - `npx eslint --fix` → must exit 0.
  - `npx prettier --check .` → must pass (exit 0).
  - `npm run build` → must succeed with no errors.
  - `npm run test:integration` - an integration test that tests various behavior on the website, present your changes when adjusting or adding new behavior.
- If any gate fails, fix the issues and re-run before summarizing.

### 4) WRAP-UP
- All quality gates from section 3 must pass as a final gate before finishing.
- Summarize what changed, where, and how to view it.
- Make sure your work is on the pages branch, ready to commit not staged yet so I can check it out, but prepare commit notes in your summary
- Make sure any dev servers you have started which are still running are shut down.
- Make sure your changes are not on a seperate workspace but on the pages branch.
- Update the tasklist to mark this task with a checkmark.
- Stop when the task is done.

Use npm run dev and use the default port