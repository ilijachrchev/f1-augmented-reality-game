# F1 AR Race

A small AR app for iPhone where you put a Formula 1 race track on your desk or floor and watch a race happen on it. Made for the Augmented Reality course.

## Team

- [Ilija Chrchev] — @ilijachrchev
- [Luka Georgieski] — @luka.georgieski
- [Nikola Murgoski] — @nikolamurgo

## What the app does

You open the app on an iPhone. It asks you to scan a flat surface, a desk, a table, the floor. Once it finds a surface, you tap on it and a small F1 track shows up there. You pick a team and a driver from the 2024 season, then watch a race with 20 cars going for 5 laps. You don't drive. You walk around the table and watch from any angle.

That's the whole thing. A small race that happens on your desk.

## How it works in steps

1. Open the app
2. Pick a team
3. Pick a driver
4. Move the phone around so it can see the floor or the table
5. Tap the floor where you want the track
6. Cars line up, countdown starts
7. Race runs for 5 laps
8. Final results show up at the end

## What we are using

- Unity 6000.3.10f1 LTS
- AR Foundation
- ARKit XR Plugin
- C#
- GitLab for version control
- iPhone for testing
- Xcode

## How to open the project

1. Clone this repo: `git clone https://gitlab.com/ilijachrchev-group/f1-ar/`
2. In Unity Hub, click Add → Add project from disk, pick the cloned folder.
3. Open the project.

## How to build for iPhone

Xcode on Macbook needed. The workflow is:

1. Pull the latest from GitLab
2. In Unity, File → Build Profiles → iOS → Build
3. Open `Builds/iOS/Unity-iPhone.xcodeproj` in Xcode
4. In Signing & Capabilities, choose an Apple Developer team if Xcode asks for signing.
5. Plug in the iPhone, sign in with an Apple ID in Xcode, hit run


## Branches

- `main` — only stable demo builds go here
- `dev` — where we merge things together each week
- `feature/ar-track` — AR and track work
- `feature/race-engine` — cars and race logic
- `feature/ui-data` — UI, F1 data, sounds, builds
