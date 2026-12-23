# Prompt templates

Paste, fill the brackets, send. One message should carry the whole problem, what it is judged on, and how Claude checks itself. Attach files instead of describing them.

## 1. Feature or fix (full problem)

```
Goal: [what should be true when this is done, in business terms]
Inputs: [attach screenshots, PDFs, mockups; issue #N]
Judged on: [e.g. matches the mockup, all existing tests pass, no new analyzer warnings, correct for edge case X]
Check yourself by: [run the tests for what you changed once; render the page and compare to the screenshot; run the repro]
Constraints: [what must stay the same]
Scope: [only this / ticket only, no code]
Also tell me anything in the attachments or code that doesn't match up.
When you think you're done, run /critique, then tell me what is still weak or unchecked.
```

## 2. Screenshot or sketch to UI

```
Here is [screenshot/sketch] (attached). Build it as [page/component] in the existing theme (tokens, dark mode, phone layout).
Show it beside the original. Judged on: layout matches, no crowded/clipped/overlapping text at phone width, light and dark both work.
Whatever is not marked in the image stays as it is.
```

## 3. Change request on existing work (replaces "make it better")

```
Same checks as the last request. Changes: [marked-up image or list].
Whatever I did not mention stays as it was. If a change forces related edits (docs, mocks, tests), make them so everything stays consistent.
```

Specific beats vague: instead of "improve it" write what is wrong ("cleared rows look broken", "dark mode text is low contrast"), or just run `/second-pass`.

## 4. Issue from an idea

`/issue [paste text, attach files]`. Ticket only: no branch, no code.

## 5. Performance

```
[Page/query] is slow. Measure it with [command]. Fix the biggest cause. Keep a change only if clearly faster and every test passes. Show before and after times. [Behavior that must not change].
```

## 6. Bug from pasted output

`/debug-paste [paste]`. Or: "Here is the output. Find the cause, write the failing test first, fix it. Get any further output yourself."
