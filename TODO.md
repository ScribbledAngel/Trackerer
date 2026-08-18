# Trackerer — Things to Come Back To

A running list of ideas and follow-ups mentioned along the way but not yet built.
Add to this as new ideas come up; check items off (or delete them) once done.

## Priority

- [ ] **Backup / export before real data loss happens.** An `adb uninstall` (needed once
      already to clear a stale build artifact) wipes the app's SQLite database and all
      photos — normal Android behavior, not a bug, but there's currently no way to get
      data back afterward. Worth having *before* this is used for a real 75-day run, not
      after. Candidates:
      - Local-only backup: export the DB + Photos folder to a single zip the user can
        save off-device (share sheet / copy via file manager).
      - Cloud sync (bigger scope — would need picking a backend).

## Feature ideas (from early brainstorming)

- [ ] Change it from only being a challage app to also being a PB tracker app (e.g., for running, pushups, etc.) — would need to add a numeric input
      option for tasks, and a way to track PBs over time.
- [ ] Add a "streak freeze" feature to allow users to pause their streak for a day or two
      without losing progress (e.g., if they are traveling or sick).
- [ ] Add configurable end of day cutoff time (currently hardcoded to 11:59pm local time) so users can log their day after midnight if they want.
- [ ] Photo timeline/grid view — scroll through every day's photo in one place, not just
      one day at a time.
- [ ] Before/after slider comparing Day 1's photo to the most recent one.
- [ ] Home screen widget or a daily reminder notification to log before bed.
- [ ] End-of-challenge export — zip of all photos + a CSV/PDF summary (streak, XP,
      completion rate).
- [ ] Reconsider whether deleting a photo should un-complete an auto-complete-on-photo
      task and claw back its XP (deliberately left as-is for now — see
      `ChallengeTask.AutoCompleteOnPhoto` in code).



## Known cosmetic gaps (low priority)

- [ ] Bottom tab bar icons (`home.png`, `checklist.png`, `camera.png`, `chart.png`,
      `settings.png` referenced in `AppShell.xaml`) don't exist as actual image files —
      tabs currently show text labels only, no icons.

## Maintenance / technical debt

- [ ] `sqlite-net-pcl` / `SQLitePCLRaw.*` packages are pinned to 2.1.10, which NuGet
      flags with a known high-severity vulnerability (GHSA-2m69-gcr7-jv3q). Worth
      bumping when there's a slot to test the upgrade doesn't break anything.
- [ ] Never use MAUI's `Border` control in this project without first adding a
      MaterialComponents Android theme — it crashes on this app's current Android setup.
      Use `Frame` instead (already used everywhere else in the app).
