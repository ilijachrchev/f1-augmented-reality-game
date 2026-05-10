# F1 AR Race

A small AR app for iPhone where you put a Formula 1 race track on your desk or floor and watch a race happen on it. Made for the Augmented Reality course.

## Team

- [Ilija Chrchev] — @ilijachrchev
- [Luka Georgieski] — @luka.georgieski
- [Nikola Murgoski] — @nikolamurgo

## What the app does

You open the app on an iPhone. It asks you to scan a flat surface — a desk, a table, the floor. Once it finds a surface, you tap on it and a small F1 track shows up there. You pick a team and a driver from the 2024 season, then watch a race with 20 cars going for 5 laps. You don't drive. You walk around the table and watch from any angle.

That's the whole thing. A small race that happens on your desk.

## How it works in steps

1. Open the app
2. Move the phone around so it can see the floor or the table
3. Tap the floor where you want the track
4. Pick a team
5. Pick a driver
6. Cars line up, countdown starts
7. Race runs for 5 laps
8. Final results show up at the end

## What we are using

- Unity 6000.3.10f1 LTS
- AR Foundation
- ARKit XR Plugin
- Unity Splines
- C#
- GitLab for version control
- iPhone for testing
- Xcode (only on the team member with the MacBook)

## How to open the project

1. Install Unity Hub from `unity.com/download`
2. Install Unity 6000.3.10f1 LTS through Unity Hub. Make sure to add the iOS Build Support module while installing.
3. Clone this repo: `git clone https://gitlab.com/ilijachrchev-group/f1-ar/`
4. In Unity Hub, click Add → Add project from disk, pick the cloned folder.
5. Open the project. First load takes a few minutes.

## How to build for iPhone

Only the team member with a MacBook can do the actual iPhone build, because Apple needs Xcode and Xcode only runs on macOS. The workflow is:

1. Pull the latest from GitLab
2. In Unity, File → Build Profiles → iOS → Build
3. Open the generated Xcode project
4. Plug in the iPhone, sign in with an Apple ID in Xcode, hit run

Apps signed with a free Apple ID expire after 7 days on the iPhone, so we rebuild before the demo.

## Branches

- `main` — only stable demo builds go here
- `dev` — where we merge things together each week
- `feature/ar-track` — AR and track work
- `feature/race-engine` — cars and race logic
- `feature/ui-data` — UI, F1 data, sounds, builds