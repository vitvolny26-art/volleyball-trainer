# Volleyball Trainer
- Work only in vitvolny26-art/volleyball-trainer. Do not use GO IRL infrastructure, credentials or deployment workflows.
- Verify the remote and current branch. Start from origin/main on a dedicated feature, fix or docs branch. Keep changes scoped and avoid duplicate work.
- Run npm ci, npm test and git diff --check. Run a port 3000 HTTP smoke check without a camera. Unit tests exercise the ball physics module; don't claim that they verify cameras, pose tracking or projector hardware.
- Push the task branch and open a PR to main. Report the PR link, exact head SHA, CI and remaining gaps. No direct push to main, no force-push, no merge without owner approval and passing CI for that head, no deploy without separate approval.
- Never commit secrets, recordings or local runtime files. If a GitHub write returns 403, report the actual operation; use an authorized Codex environment or the repository Codespace, not credentials in chat.
- Use the published GitHub branch as the handoff between chats. Never treat a temporary checkout as the source of truth. If direct Git push is unavailable, use the authorized GitHub connector for the scoped change and verify the remote SHA; never disable TLS certificate verification.

## Branch and production binding

The repository may contain separate product lines and production paths. Never assume that `main` is the production source.

Before any edit, identify and record:

- production URL;
- production Vercel project;
- production commit;
- source repository;
- source branch;
- exact base commit;
- entry file for the current feature.

For COURT work, the canonical chain is:

```
COURT000
  ↓
feature/bump000-court002
  ↓
PR into COURT000
  ↓
CI + Vercel
  ↓
verify /training/court.html
```

Rules for COURT work:

- `COURT000` is the canonical base and contains the authoritative 3D scene;
- preserve `public/court.html` and `public/court/`;
- preserve the existing camera, perspective, geometry, and WASD/arrow controls;
- BUMP000 must be an isolated overlay/module;
- never replace the COURT scene with the legacy `public/index.html` trainer;
- do not mix BUMP000 logic, COURT001/002 scene code, and the unrelated main/Vercel production route.

Use `main` as a base only after verifying that it contains COURT002 and is the branch used to build the intended production.

Before creating or merging a PR, verify:

1. The PR base is the canonical source branch.
2. Changed files do not replace or regress the 3D scene.
3. Vercel deploys the expected project.
4. The production URL serves the expected entry file.
5. The runtime URL is checked after deployment.

If the production commit, branch, Vercel project, and repository do not match, stop and report the mismatch before creating a PR.
