# antislop audit 001: Angular app (`web/src`), 2026-11-29

Mode: after (global preference). Scope: the step 9 Angular app only.

## Design Read (declared at audit time; it was not declared before the build)

Reading this as: an internal claims tool for claimants and insurance officers, in a plain
functional style (user direction: "plain styling, no UI library, no company branding"),
dial ENERGY 1 / RHYTHM 1 / MOTION 1.

## Evidence

- `ng build`: passes, no warnings.
- Playwright on Chrome, 360 / 768 / 1280 px: no horizontal scroll on 16 screens checked.
- Click-through (recorded):
  - New claim: an empty submit shows 3 field errors. A valid submit opens the new claim.
  - Answer, then Under review.
  - Another person's claim: "Not found".
  - Settle with 3 decimals: blocked in the browser.
  - Settle above the coverage limit: the server message is shown.
  - Settle dialog: Cancel, then confirm. The claim becomes Settled.
  - Pick up, Save reserve, Send question (empty, then valid), Answer.
  - Reject dialog: Escape cancels it. Confirm rejects the claim.
  - The user picker switches the role and the nav.
  - A notification link opens its claim.
  - Tab shows a 3 px focus ring.
  - No console errors.
- Contrast: 9 token pairs, from 6.34:1 to 10.2:1 (AA needs 4.5:1).

## Findings

| # | Priority | Rule | Finding | Proposed fix |
|---|---|---|---|---|
| 1 | HIGH | R-02 | The em dash `—` is the empty value in `MoneyPipe` and `TimestampPipe` (`shared/format.ts:27`, `:35`) | Show "Not set" |
| 2 | HIGH | R-39 | `cursor: pointer` is set only on `.btn`. The `select` (policy, Acting as) and `label[for]` show the default cursor | Set it once in the base CSS for `a[href]`, enabled `button`, `select`, `label[for]` |
| 3 | HIGH | R-39 | No distinct active (pressed) state on buttons, nav links and list rows. Only hover and disabled exist | Add `:active` styles with theme tokens |
| 4 | HIGH | R-27 | New claim: a claimant with no policies sees an empty policy list and a form that cannot succeed. No empty state | Show "You have no policies, so you cannot submit a claim." and hide the form |
| 5 | HIGH | R-39 | The page `<title>` is "Claim" on every claim page, so it is not unique, and no title says the app name | Titles like "Claim #4 · ClaimsHub" and "Queue · ClaimsHub" |
| 6 | HIGH | R-39 | No `footer` landmark | **Do not fix.** A footer with no content would only fill a template (C-3), and the global CLAUDE.md says to add nothing not asked for. Reported only |
| 7 | LOW | R-25 / R-29 | The placeholder color is the browser default (Chrome #757575 is 4.61:1, a narrow pass). Other browsers differ | Set `::placeholder` to the `--color-text-muted` token (7.56:1) |
| 8 | LOW | Part 1, R-31 | The error alert has a colored left stripe (`border-left: 4px`). The red title and tinted background already mark it as an error | Replace it with a 1px border on all sides in the danger color |
| 9 | LOW | R-21 | No dark mode or theme toggle | **Do not fix.** Conflicts with CLAUDE.md ("add no features I did not ask for") and the "plain styling" direction. Reported only |

No MEDIUM findings: no gradients, glows, glass, shadows, icons, illustrations or motion are used (R-01 to R-22).

## One-line reasons (R-31)

- **Color:** one deep teal for actions and the selected state. It is calm and readable, and it is not the default purple-blue. Status colors are semantic only (amber = the claimant must act, green = settled), always with words.
- **Layout:** one column, 760 px wide. Claims are read top to bottom (status, next step, action, details, timeline), and the same layout works on phones.
- **Typography:** system font. It is a work tool, so native text renders fast and reads well, with no web font download.
- **Spacing:** a 4 px scale. The space between groups (24 to 32 px) is larger than the space inside a group (4 to 16 px).
- **Panels:** a bordered white surface only for action areas and lists. There is no card inside a card.
- **Identity motif:** each claim starts with a plain-words "next step" line, the question a claimant asks first.
- **Pill shapes:** only on controls and status badges (Material 3). Inputs use 8 px and panels use 16 px.
- **Back link `←`:** shows the direction of navigation. It is the only arrow.
- **Settle and reject dialogs:** these are final legal decisions, so they need a confirm step.

## Follow-up (fixes approved: 1, 2, 3, 4, 5, 7, 8; skipped: 6, 9)

| # | Status | Evidence (Playwright, Chrome) |
|---|---|---|
| 1 | Fixed | Empty values say "Not set". No em dash in `web/src` (grep) or on the officer claim page |
| 2 | Fixed | `select` and `label[for]` compute `cursor: pointer`; disabled controls use `not-allowed` |
| 3 | Fixed | Pressed states on buttons, nav links and rows. The primary button goes from #0b5d57 to #08403c while pressed |
| 4 | Fixed | With no policies (mocked empty response), the page shows "You have no policies, so you cannot submit a claim." and no form |
| 5 | Fixed | Titles such as "Claim #4 · ClaimsHub" and "Submit a claim · ClaimsHub" |
| 6 | Skipped | By decision: no empty footer |
| 7 | Fixed | The placeholder computes to #4a5753 (7.56:1 on white) |
| 8 | Fixed | The alert border is 1px on every side, in the danger color |
| 9 | Skipped | By decision: no dark mode |

`ng build` passes. No HIGH or MEDIUM findings are left open.
