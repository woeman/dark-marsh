# Dark Marsh

![Dark Marsh working title treatment](assets/branding/title-treatment.svg)

A game about hunting enormous beasts in a vast, drowned marshland. It is set in an original world inspired by the structure and feel of Skyrim's.

**Status:** early prototype in Unity 6.7 with HDRP. The first scene, the Hollow, is in [`unity/`](https://github.com/woeman/dark-marsh/blob/main/unity/README.md). There is no downloadable or browser build yet.

- [Game design document](docs/design/game-design-document.md)
- [Rename register](docs/design/game-design-document.md#appendix-a-rename-register): names still waiting for the project owner
- [Beast design template](docs/design/beasts/_template.md)
- [The Hollow prototype](https://github.com/woeman/dark-marsh/blob/main/unity/README.md): how to open and play it
- [Deployment instructions](docs/deployment.md)
- [Known limitations](docs/known-limitations.md), including why the game cannot run in a browser
- [Licence](LICENSE)

## Getting started

### 1. Install the prerequisites

- [Git](https://git-scm.com/downloads)
- A text or Markdown editor
- A web browser, to view the SVG title art

To run the prototype you also need **Unity 6000.7.1f1**, installed through Unity Hub. Design, writing and art work does not need it.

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

Open the `unity` folder in Unity Hub and press Play. The [prototype guide](https://github.com/woeman/dark-marsh/blob/main/unity/README.md) has the steps and controls.

To preview the design document and art as a website, follow the [local preview steps](docs/deployment.md#option-b-local-preview).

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

For a large change, such as switching render pipeline or altering a design pillar, open an issue to discuss it first.

## Project structure

```text
docs/
  deployment.md      Hosted and local preview steps
  known-limitations.md
  design/            Game design document
    beasts/          One file per beast, copied from _template.md
unity/               Unity project (HDRP)
  Assets/DarkMarsh/  Scripts and first-open setup
tools/
  unity-check/       Compiles the scripts without opening Unity
  playtest/          Plays the story with scripted hunters and renders the models, without Unity
assets/
  branding/          Title treatment
  art/               Concept art and textures
  models/            Characters, beasts, environment
  animations/
  audio/             Music, ambience, beast sounds
```

## Asset rules

- Only add assets you made or have the right to share.
- Record the source and licence in a text file beside the asset.
- Do not add files taken from Elder Scrolls games.

## Licence and rights

Original work in this repository is available under the [MIT License](LICENSE).

Names in square brackets in the design document are placeholders for original names. The rename register mentions names from The Elder Scrolls for reference only. Those belong to their rights holder, are not covered by this licence, and will be removed before release. This project is not affiliated with or endorsed by them.
