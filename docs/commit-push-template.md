# Commit and push checklist

Use this template when preparing a change for review. Replace the bracketed prompts and remove sections that do not apply.

## Commit message

```text
<type>(<scope>): <short summary>

<Why this change is needed and what it does.>

<Important implementation details or behavior changes.>

Tests: <commands run and results>
```

Common types: `feat`, `fix`, `docs`, `refactor`, `test`, `build`, and `chore`.

## Change overview

- **Purpose:** [Problem solved or feature added]
- **Key changes:**
  - [Change one]
  - [Change two]
- **Database/schema impact:** [None, or describe the migration and backup requirements]
- **Configuration/secrets impact:** [None, or describe required configuration without including secret values]
- **Known limitations:** [None, or list relevant limitations]

## Verification

- [ ] Build/type-check: `[command and result]`
- [ ] Tests: `[command and result]`
- [ ] Manual checks: `[behavior verified]`
- [ ] No unrelated or generated files included
- [ ] No databases, credentials, local settings, or other secrets staged

## Review before committing

```powershell
git status --short --branch
git diff --check
git diff --stat
git diff
```

Stage only intended files; avoid `git add .` if the working tree contains unrelated changes:

```powershell
git add <path-to-file> <another-path>
git diff --cached --check
git diff --cached --stat
git diff --cached
```

## Commit and push

Confirm the branch and remote before pushing. If no remote is configured, add the approved remote URL first; never put credentials or access tokens in the URL.

```powershell
git branch --show-current
git remote -v
git commit -m "<type>(<scope>): <short summary>"
git push -u origin <branch-name>
```

For subsequent commits on an already tracked branch, `git push` is sufficient. Review the final status and the remote branch after pushing.
