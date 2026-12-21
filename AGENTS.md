# Volleyball Trainer
- Work only in vitvolny26-art/volleyball-trainer. Do not use GO IRL infrastructure, credentials or deployment workflows.
- Verify the remote and current branch. Start from origin/main on a dedicated feature, fix or docs branch. Keep changes scoped and avoid duplicate work.
- Run npm ci, npm test and git diff --check. Run a port 3000 HTTP smoke check without a camera. Unit tests exercise the ball physics module; don't claim that they verify cameras, pose tracking or projector hardware.
- Push the task branch and open a PR to main. Report the PR link, exact head SHA, CI and remaining gaps. No direct push to main, no force-push, no merge without owner approval and passing CI for that head, no deploy without separate approval.
- Never commit secrets, recordings or local runtime files. If a GitHub write returns 403, report the actual operation; use an authorized Codex environment or the repository Codespace, not credentials in chat.
- Use the published GitHub branch as the handoff between chats. Never treat a temporary checkout as the source of truth. If direct Git push is unavailable, use the authorized GitHub connector for the scoped change and verify the remote SHA; never disable TLS certificate verification.
