---
name: press-release
description: Write a member-facing article (for a Facebook post) that shows off the public features of a new release, with Playwright screenshots of each feature. Compares main's HEAD to the current branch the way release-notes does, keeps only what a public visitor, member or bowler can see, and writes press-release.md plus images. Not for release notes (release-notes), help docs (help-documentation) or publishing the post. Usage: /press-release [new-version]
---

Write a short, upbeat article about what is new on the website, with screenshots, ready for the owner to paste into a Facebook post. Output goes to `press-release.md` and `press-release-images/` at the repo root. Neither is committed.

The audience is bowlers and members of the New England Bowlers Association, not developers and not staff. "Public" means an anonymous visitor can see it on the site without logging in. Anything behind a login is out: management portal pages, admin and staff tools, tax work, auditing and infrastructure. The one exception: once non-staff users (members, bowlers) can log in and do things, features for those users belong here too, and only those. Staff-only features never do.

## Steps

### 1. Determine the range and version

Same rules as `release-notes`: fetch `origin/main` and compare `origin/main..HEAD` of the current branch (or the explicit base in `$1`). Ask for the new version if it was not passed; do not guess it. Use the `v` prefix.

### 2. Gather the changes

```
git log origin/main..HEAD --oneline
```

For each PR number, run `gh pr view <number> --json title,body,labels` and read the body. Skip PRs that only bump dependencies. Then cross-check the public surface:

```
git diff origin/main..HEAD --stat -- 'src/Neba.Website*/**/*.razor' 'docs/help/*.md'
```

If `docs/go-live/<version>.md` or a release-notes draft exists, read it for the owner's own wording.

### 3. Pick the public features and agree the list

Build a candidate list of features a visitor, member or bowler can now see or do. For each one give: a short name, one line on what they see, the page or route, the PR numbers, and a screenshot idea (route, viewport, what to click or scroll to). Drop anything behind staff login, and anything you cannot find a route for. Note for each whether it is anonymous-visible or a non-staff login feature.

Show the list to the user and ask which to feature (aim for 3 to 6), what to lead with, and whether anything is not ready to announce. Do not take screenshots or draft before they answer.

### 4. Take the screenshots with Playwright

Use the mock-backed setup the help docs use, so the screenshots show stable sample data and never touch a real database. Read `playwright.docs.config.ts` and one spec under `tests/e2e/docs-screenshots/` first, and reuse `gotoInteractive` from `tests/e2e/blazor.ts`.

1. Copy `playwright.docs.config.ts` to `playwright.press.config.ts` and change `testDir` to `./tests/e2e/press-release`. Keep the mock API and website `webServer` entries.
2. Write one spec per feature in `tests/e2e/press-release/`. Save images to `press-release-images/<nn>-<feature-slug>.png`.
3. Rules for the shots:
   - Viewport 1200x800 for desktop. Add a 390x844 phone shot only when the feature is mostly for phones.
   - `deviceScaleFactor: 2`, because people will see these.
   - Wait for the content (`expect(...).toBeVisible()`) before the shot. Scroll to or clip around the feature so the image shows the feature, not the whole page. Use `locator.screenshot()` for a card, table or panel.
   - Anonymous pages by default, with no login. For a non-staff member feature behind login, use the mock login helper the help-doc specs use with only member-level permissions. Never show a management or staff page.
   - If the mock data does not contain what the feature needs (for example, squad scores on a tournament page), add the sample data to the mock API locally for the shot. If the change is more than a few lines, tell the user instead of growing the mock. Do not commit mock changes from this skill.
   - Make sure the names and numbers in the shot look like plausible sample data and are not real people's details.
4. Run `npx playwright test --config=playwright.press.config.ts`. Look at every image with the Read tool and retake any that is blank, cut off, shows a loading state or an error.
5. Delete `playwright.press.config.ts` and `tests/e2e/press-release/` when done. Only the article and the images stay.

If the site will not start (no .NET, no dev cert, no browsers), say so and stop at the article, with a screenshot shot list for the owner. Do not fake images.

### 5. Write `press-release.md`

Structure, written for Facebook (plain text reads best, so avoid tables, nested lists and HTML):

```markdown
<Headline: the release in one line, with the version, e.g. "NEBA.com just got a big upgrade (v1.5.0)">

<Two or three sentence opener: what is new and why bowlers should care.>

<Feature 1 name>
<Two to four sentences: what you can now do, in the words a bowler uses.>
[image: press-release-images/01-feature-1.png]

<Feature 2 name>
...

<Short closing with a call to action: go look, and where to send feedback or questions.>

Link: https://www.bowlneba.com
```

Rules:
- Lead with what the bowler can do ("See every squad's scores as they post"), not what was built.
- Friendly and plain. No PR numbers, no code terms, no internal names, no version-jargon beyond the headline. A light emoji or two is fine, not one per line.
- Keep it about 150 to 300 words. Facebook posts that run longer get skipped.
- Every feature section names its image file, and every image is used.
- Do not promise anything that is not in the release, and do not mention features the user dropped.
- Offer one alternate short headline and a 40-word version for a caption.

### 6. Report back

Tell the user: the files written, the range covered, which public features were left out and why, and any screenshot you could not take. Remind them the files are not committed, and that publishing the post is their step. Never post anywhere yourself.

## Gotchas

- Screenshots come from the mock API, not production, so they show sample data. Say that when it matters.
- Do not commit `press-release.md`, `press-release-images/`, `playwright.press.config.ts` or `tests/e2e/press-release/`. The main suite would pick up a committed `tests/e2e/press-release/` spec.
- Use the range base `origin/main`, the same as `release-notes`.
- Anonymous-visible features, plus non-staff login features once those exist. If a release has none, say so instead of padding the article.
