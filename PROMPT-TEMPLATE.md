# Reusable Prompt Template — Race Element UX task workflow

> Use this template for **EVERY** task in this repo. Put the task you want
> into the TASK field below (taken from `ux-design-tasklist.md`). The whole
> workflow is mandatory for every task.

## TASK (specify from `ux-design-tasklist.md`)
```
TASK: <describe or quote the exact task from ux-design-tasklist.md>
     # e.g. "the Conthrax font loading task under Performance (P1 — High)"
     # Be reasonably specific so the agent can find the exact task in the list.
```

---

Spawn a TEAM OF AGENTS to complete exactly ONE task from the
task list above. Follow this workflow, and STOP at every
yes/no gate until I answer.

### 1) LOCATE & CONFIRM (blocking)
- Read `ux-design-tasklist.md` and find the ONE task that matches the TASK field above.
- Show me, BEFORE starting:
  - a) the exact task text you'll do (quoted verbatim from the list),
  - b) which files you expect to change,
  - c) any script/tool you intend to use.
- Ask me: **"May I proceed? (yes / no)"**
- Do NOT start work until I say yes.

### 2) TOOLS — C# .NET ONLY (with confirmation)
- If the task needs any script (search, conversion, generation, etc.), write it in **C# .NET**.
- FIRST check which .NET SDK(s) exist on my machine (e.g. `dotnet --list-sdks`) and use one that is present.
- **HARD CONSTRAINT:** do NOT create a full C# project/solution (`.csproj`, `.sln`, folders, `obj/`, `bin/`). The ENTIRE program must live in a **SINGLE `.cs` file**, runnable as a script (e.g. `dotnet run Program.cs` or script-mode `dotnet X.cs`).
- Before writing any C# program, confirm with me: **"Do you want me to write a C# program for this, and why? (yes / no)"**. State clearly why a program is needed (e.g. no simple CLI/npm step exists for the conversion) and exactly what it will do.

### 3) LIVE PREVIEW (I own the server)
- Boot a **PowerShell** window in the repo root and run `npm run dev` so I can preview live.
- I can close that window myself. I handle restarting it.
- Present your work **WHILE you work** — show each change as you make it, not only at the end.
- Give me a **SIMPLE PowerShell one-liner** that shows my changes (e.g. `git status` / `git diff` / list changed files). No logging is required. If you want richer logging, spin up your OWN local viewer/server — don't make me log.

### 4) RESTART LOOP (only when a change requires it)
I handle the restart; you orchestrate the confirmation:
1. If an important file change needs the dev server restarted, you MUST ask me: **"Please shut down the running `npm run dev`."**
2. Then ask me: **"Did you shut it down? (yes / no)"**
3. You **VERIFY** it is actually stopped (check the process).
4. If it's STILL running, ask me: **"Please run `npm run dev` again."**
5. Repeat until confirmed. After each confirmation, **WAIT for me**.

### 5) WRAP-UP
- Summarize what changed, where, and how to view it.
- Stop when the task is done.
