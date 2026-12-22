# Volleyball Trainer
- Work only in vitvolny26-art/volleyball-trainer. Do not use GO IRL infrastructure, credentials or deployment workflows.
- Verify the remote and current branch. Start from origin/main on a dedicated feature, fix or docs branch. Keep changes scoped and avoid duplicate work.
- Run npm ci, npm test and git diff --check. Run a port 3000 HTTP smoke check without a camera. Unit tests exercise the ball physics module; don't claim that they verify cameras, pose tracking or projector hardware.
- Push the task branch and open a PR to main. Report the PR link, exact head SHA, CI and remaining gaps. No direct push to main, no force-push, no merge without owner approval and passing CI for that head, no deploy without separate approval.
- Never commit secrets, recordings or local runtime files. If a GitHub write returns 403, report the actual operation; use an authorized Codex environment or the repository Codespace, not credentials in chat.
- Use the published GitHub branch as the handoff between chats. Never treat a temporary checkout as the source of truth. If direct Git push is unavailable, use the authorized GitHub connector for the scoped change and verify the remote SHA; never disable TLS certificate verification.

## Ball000 — physics development
For owner-approved Ball000 work, the dedicated Ball000 branch from training is the source and working base instead of main. Keep this work in Ball000; do not merge into trainer main or deploy a trainer preview. For an approved public release, transfer only the verified training files through a separate GO IRL pull request; this repository stays independent. The public route is https://go-irl.fun/training, served by the existing GO IRL project, not the trainer Vercel project. Preserve the three WebP backgrounds, ten-attempt series and existing target geometry. Record source SHA, CI, public SHA and deployment evidence separately.

## COURT000 — 3D court
Dedicated COURT000 uses the verified Ball000 baseline; only the 3D court mode and an entry link to it are in scope. Do not merge into trainer main or deploy a trainer preview. The public route stays go-irl.fun/training on GO IRL main. Use pinned Three.js, build only the independent 3D mode and keep generated bundles untracked.
