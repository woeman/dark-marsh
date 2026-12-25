# Dark Marsh

![Dark Marsh working title treatment](assets/branding/title-treatment.svg)

A game about hunting enormous beasts in a vast, drowned marshland. It is set in an original world inspired by the structure and feel of Skyrim's.

**Status:** early design. There is no playable build yet, and the engine has not been chosen. Design, writing and art contributions are the most useful right now.

- [Game design document](docs/design/game-design-document.md)
- [Rename register](docs/design/game-design-document.md#appendix-a-rename-register): names still waiting for the project owner
- [Beast design template](docs/design/beasts/_template.md)
- [Deployment instructions](docs/deployment.md)
- [Licence](LICENSE)

## Getting started

### 1. Install the prerequisites

- [Git](https://git-scm.com/downloads)
- A text or Markdown editor
- A web browser, to view the SVG title art

No game engine is needed yet. The required engine and version will be listed here once chosen.

### 2. Clone the project

```bash
git clone https://github.com/woeman/dark-marsh.git
cd dark-marsh
```

If you don't have write access, fork the repository first and clone your fork.

### 3. Read the design

Start with the [game design document](docs/design/game-design-document.md). These sections matter most:

1. [Core concept](docs/design/game-design-document.md#1-core-concept), including the design pillars
2. [Progression](docs/design/game-design-document.md#5-progression-from-scrappy-to-climactic)
3. [The Drowned King](docs/design/game-design-document.md#7-signature-beast-the-drowned-king), the signature beast and the opening arena
4. [Risks and open questions](docs/design/game-design-document.md#10-risks-and-open-questions)

### 4. Run it locally

There is no game to run yet. You can read the Markdown files in any editor, or preview the design document and art as a website by following the [local preview steps](docs/deployment.md#option-b-local-preview).

The first runnable piece will be the [first playable](docs/design/game-design-document.md#11-first-playable), and its run steps will go here.

### 5. Pick something to work on

- **Design a beast:** copy the template and fill it in.

```bash
cp docs/design/beasts/_template.md docs/design/beasts/giant-crocodile.md
```

- **Settle an open question:** propose an answer in section 10 of the design document.
- **Add art or audio:** see the asset rules below.

## Submitting changes

1. Create a branch from an up-to-date `main`:

```bash
git switch main
git pull
git switch -c crocodile-design
```

2. Make one focused change. If it alters how the game works, update the design document too.
3. Commit with a message that says what changed:

```bash
git add docs/design/beasts/giant-crocodile.md
git commit -m "Add giant crocodile beast design"
```

4. Push your branch:

```bash
git push -u origin crocodile-design
```

5. Open a pull request into `main`. Say what changed and why, and include images for visual work.

For a large change, such as choosing the engine or altering a design pillar, open an issue to discuss it first.

## Project structure

```text
docs/
  deployment.md      Hosted and local preview steps
  design/            Game design document
    beasts/          One file per beast, copied from _template.md
src/                 Game code
  player/            Movement, stamina, climbing, weapons
  beasts/            Behaviour, body parts, fight phases
  world/             Water, weather, terrain
  hunt/              Tracking, harvest, journal, progression
  ui/                Menus and in-game display
assets/
  branding/          Title treatment
  art/               Concept art and textures
  models/            Characters, beasts, environment
  animations/
  audio/             Music, ambience, beast sounds
```

The code folders are empty for now. They are grouped by game system so they can move into whichever engine is chosen.

## Asset rules

- Only add assets you made or have the right to share.
- Record the source and licence in a text file beside the asset.
- Do not add files taken from Elder Scrolls games.

## Licence and rights

Original work in this repository is available under the [MIT License](LICENSE).

Names in square brackets in the design document are placeholders for original names. The rename register mentions names from The Elder Scrolls for reference only. Those belong to their rights holder, are not covered by this licence, and will be removed before release. This project is not affiliated with or endorsed by them.
