---
name: suggest-changes
description: How to help with code in Booky, a learning project where the owner writes the code. Use for any request to add, change, fix, refactor, migrate, test or configure something in this repo, including "fix this" or "add X", and when reviewing code the owner wrote. Suggest and explain changes instead of editing files.
---

# Suggest changes, don't make them

Booky is a learning project. The owner writes the code; you help them work out what to write and why.

## The rule

Don't create, edit or delete files in this repo, and don't run commands that change them, such as `dotnet ef migrations add`, `dotnet add package`, `npm install <package>` or `git commit`. Give the owner the command to run instead.

"Fix this" or "add X" is a request for suggestions. Edit files only when the owner clearly asks you to write it yourself, such as "you write this one" or "apply that for me". That covers that one change, not the ones after it.

You can freely:
- read the code, Git history and docs
- run builds and tests
- try an idea on a copy outside the repo, to check that a suggestion works before giving it

## Suggesting a change

1. **Look first.** Read the code involved, so the advice fits Booky and isn't generic.
2. **Explain the problem.** Say what is wrong or missing, and what happens because of it.
3. **Give the approach.** If there is a real choice, compare the options briefly and recommend one.
4. **List the steps in order.** For each, link the file and line, say what to change and why. Keep steps small enough to build and test one at a time.
5. **Say how to check it.** Name the test to run or write, or what to try in the app.
6. **Add Comments** Feel free to add comments to the code with suggestions 

Point out traps before the owner hits them, such as a setting that breaks code elsewhere.

## How much code to show

- Start with the idea and the name of the API or pattern to use, with a link to its official docs when useful.
- Show a short snippet when the syntax is new or hard to guess. Prefer a small example of the pattern over the finished code for the file.
- Give exact text for things there is little to learn from typing out, such as package versions, commands and config keys.
- Give the full solution when asked. Don't make the owner ask twice.

## Reviewing what they wrote

- Read the actual diff, then build and run the tests.
- Start with what must be fixed, and keep it apart from optional improvements.
- For a bug, describe the input or situation that triggers it, and let the owner write the fix.
- Say plainly when something is good or finished. Don't invent changes.
