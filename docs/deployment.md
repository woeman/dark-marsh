# Deploying Dark Marsh

This guide covers the project website, not the game. To play the prototype, [open it in Unity](https://github.com/woeman/dark-marsh/blob/main/unity/README.md). What you can deploy today is a small website with the README, the design document and the concept art. GitHub Pages builds it directly from the `main` branch. The game cannot be hosted there: see [known limitations](known-limitations.md).

- [Option A: Hosted preview](#option-a-hosted-preview) needs only a browser.
- [Option B: Local preview](#option-b-local-preview) runs the same site on your computer.
- [Before a public launch](#before-a-public-launch) lists what still needs a decision.

## Option A: Hosted preview

1. Open the repository's [Pages settings](https://github.com/woeman/dark-marsh/settings/pages). You need to be signed in as the owner.
2. Under **Build and deployment**, set **Source** to **Deploy from a branch**.
3. Set **Branch** to `main` and the folder to `/ (root)`, then select **Save**.
4. Open the [Actions page](https://github.com/woeman/dark-marsh/actions) and wait for the **pages build and deployment** run to turn green.
5. Visit <https://woeman.github.io/dark-marsh/>. This is the usual address for this repository. The Pages settings show the exact one.

After that, every push to `main` updates the site.

**To take it down:** open the Pages settings, open the menu beside the site address and select **Unpublish site**.

The preview is public. Anyone with the address can read it.

## Option B: Local preview

### 1. Get the project

Clone it with Git:

```bash
git clone https://github.com/woeman/dark-marsh.git
cd dark-marsh
```

Or [download the ZIP of `main`](https://github.com/woeman/dark-marsh/archive/refs/heads/main.zip), unzip it, and open a terminal in the `dark-marsh-main` folder.

### 2. Install Ruby

The site was tested with Ruby 3.2.

- **Windows:** use [RubyInstaller](https://rubyinstaller.org/downloads/) and pick a version **with Devkit**.
- **macOS:** install [Homebrew](https://brew.sh), run `brew install ruby`, and follow the note it prints about your `PATH`.
- **Ubuntu or Debian:**

```bash
sudo apt install ruby-full build-essential zlib1g-dev libssl-dev libffi-dev libyaml-dev
```

### 3. Install the site tools

```bash
gem install bundler
bundle config set --local path vendor/bundle
bundle install
```

If `gem install` reports a permission error on Linux, run it as `sudo gem install bundler`.

### 4. Run it

```bash
bundle exec jekyll serve --port 4173
```

Open <http://localhost:4173/dark-marsh/>. Press Ctrl+C in the terminal to stop.

## If something goes wrong

| Problem | What to try |
|---|---|
| The hosted site shows a 404 | Wait for the Actions run to finish, then check that the branch is `main` and the folder is `/ (root)` |
| The Actions run is red | Open the run and read the build step's error |
| `bundle install` fails on `openssl` | Install the OpenSSL development files; on Ubuntu this is `libssl-dev` |
| The local page is missing | Include `/dark-marsh/` at the end of the address |

## Before a public launch

The repository is already public. A launch here means promoting the project or releasing a build.

- [ ] **Names:** fill the 70 slots in the [rename register](design/game-design-document.md#appendix-a-rename-register). The 24 already used in the design come first.
- [ ] **Reference names:** remove the "Stands in for" column and the reference links from the register.
- [ ] **Distinct designs:** give each people, god and creature its own look and history, not only a new name.
- [ ] **Machine art:** redesign the brass, steam-venting giants so they do not resemble their inspiration.
- [ ] **Title:** check "Dark Marsh" for trademark and store-name conflicts.
- [ ] **Legal advice:** get it before any commercial release.
- [ ] **AI-generated art:** decide whether the concept art stays, and check the disclosure rules of any store you use.
- [x] **Engine:** Unity 6.7 with HDRP.
- [ ] **First playable:** finish [beats 1 to 4](design/game-design-document.md#11-first-playable). The prototype has the crocodile, but not its rope trap or broken spear.
- [ ] **Game deployment:** replace this guide with real build steps once the game runs.
