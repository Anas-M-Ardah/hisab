# Hisab design system: Refine

Hisab is an Arabic-first Windows (WPF) ledger for a Jordanian business owner or accountant who has it open all day. This track keeps the family people know (navy rail, blue action, cool light workspace, Segoe UI) and finishes it: clear hierarchy, dense tables, one edge for every column of figures, status in colour and words, forms that all behave the same, and a printed document worth sending to a customer.

This file is the source of truth. Code uses the tokens named here, never a literal colour. `source/Theme.xaml` holds the colours and control templates, `source/UiTheme.cs` the size scale and the high-contrast mapping, `source/Design*.cs` the layout pieces.

## 1. Principles (the higher one wins)

1. **Numbers are the content.** Figures are the easiest thing on the screen to find, compare and trust: three decimals, tabular, one shared edge with their heading.
2. **Clarity on money and status beats style.**
3. **Dense but calm.** Many rows, generous alignment, few lines, few colours.
4. **One obvious next action.** One filled blue button per screen or form.
5. **Arabic is designed first**, not mirrored afterwards.
6. **Familiar Windows behaviour.** Same keys, same popups, same message boxes.

## 2. Colour tokens

Ratios are calculated with the WCAG 2 formula. Text needs 4.5:1, control outlines and focus 3:1.

| Token (`Brush.*`) | Value | Use |
|---|---|---|
| Window | `#F3F6FA` | Workspace behind cards and tables, form footers |
| Surface | `#FFFFFF` | Tables, cards, form bodies, top bar |
| Sunken | `#EDF2F9` | Row hover, disabled field |
| Text | `#172A46` | Figures and body text. 14.42 on Surface, 11.72 on Selection |
| Secondary | `#4F607A` | Labels, notes, codes, dates, zeros. 6.39 Surface, 5.89 Window, 5.14 Selection |
| Border | `#7D8FA8` | Field outline. 3.30 on Surface, 3.04 on Window |
| BorderSoft | `#C4CFDE` | Button outline, header rule, table frame. Decorative: the label carries the meaning |
| Divider | `#E1E8F1` | Row rule |
| Primary / PrimaryHover / PrimaryPressed | `#2B5CC6` / `#224CA8` / `#1B3E8B` | The main action. White text 6.09 / 7.87 / 9.96 |
| OnPrimary | `#FFFFFF` | Text on Primary |
| PrimaryTint / PrimaryText | `#E8EEFB` / `#224CA8` | Step inside a form (add line, apply line), first command of a row, first task on Home. 6.77 |
| Disabled / DisabledText | `#EDF1F6` / `#66768D` | 4.08; still readable, clearly off |
| Focus | `#AA6100` | 2 px ring outside the control. 4.75 Surface, 4.38 Window |
| Selection / SelectionText | `#DFE8FA` / `#172A46` | Selected row and list item. 11.72 |
| Nav / NavHover / NavSelected | `#1A3150` / `#264168` / `#35598A` | Rail. White text 13.13 / 10.30 / 7.13. The selected entry is a lighter navy, not a saturated block, and SemiBold |
| NavMuted / NavLine / NavFocus | `#C3D1E6` / `#344E72` / `#FFC46B` | Quiet rail text 8.49, group rule, focus 8.35 |
| Elevation | `#172A46` | The one shadow, popups only (16% opacity) |

Status is always **tint + strong text + a word**.

| Tone | Tint | Text | Ratio | Meaning |
|---|---|---|---|---|
| Success | `#E3F4EA` | `#17603F` | 6.61 | Posted, cleared, accepted, active, fulfilled, in warranty |
| Warning | `#FDF0D5` | `#7F4B00` | 6.39 | Waiting for someone: pending, open, partial, at supplier |
| Danger | `#FCE8E6` | `#A8231C` | 6.10 | Cancelled, bounced, declined, expired, error |
| Info | `#E8EEFB` | `#224CA8` | 6.77 | On its way: sent, issued, converted, opening |
| Neutral | `#E9EEF5` | `#465872` | 6.21 | Draft, closed, released, a type rather than a state |

Danger is also the colour of a negative balance on Home, of a journal difference, and of an inline error (7.19 on Surface). Red buttons are only for cancelling, reversing or removing something recorded.

Paper has its own tokens, because paper has no theme: PrintPaper `#FFFFFF`, PrintInk `#111827` (17.74), PrintMuted `#4B5563` (7.56), PrintRule `#8A94A3` (3.07), PrintHead `#EEF1F4`. All survive a black-and-white printer.

**High contrast.** Every token maps to a Windows system colour in `UiTheme.Create`. Print tokens do not.

**Later dark theme.** Names describe a role, never a colour, so a second dictionary can replace the values.

## 3. Type and size

Segoe UI, for both languages. The saved text size (14 to 28, default 20) is the scale; each role is a share of it with a floor. Nothing in a table or a field label goes below 14. SemiBold is for titles, headings, the selected rail entry and amounts; names, codes, labels and pills are regular, so a full table stays light.

| Token (`Type.*`) | Share | at 14 | at 20 | at 24 | Use |
|---|---|---|---|---|---|
| Title | 1.30, floor 20 | 20 | 26 | 31 | Page title, SemiBold |
| Section | .95, floor 16 | 16 | 19 | 23 | Section heading, SemiBold |
| Body | .85, floor 14 | 14 | 17 | 20 | Fields, buttons, text |
| Table | .80, floor 14 | 14 | 16 | 19 | Cells |
| Label | .75, floor 14 | 14 | 15 | 18 | Field labels, table headings, notes |
| Caption | .70, floor 13 | 13 | 14 | 17 | Record count, breadcrumb, pill |

| Token | Formula | at 14 | at 20 | at 24 |
|---|---|---|---|---|
| Control.Height | max(40, 2.0 x size) | 40 | 40 | 48 |
| Row.Height | max(36, 2.0 x size) | 36 | 40 | 48 |

Spacing: 4, 8, 12, 16, 24, 32. Between label and field 4, between fields 12, between groups 16, page edge 24.
Radii: 4 pills and ticks, 6 controls, 8 surfaces. Nothing is fully round.
Elevation: popups and menus only.

## 4. Arabic and numbers

- Codes, dates, signed numbers and "JOD" are separate left-to-right runs inside Arabic (`BidiText`). The text itself is unchanged: nothing is added to stored, copied, searched or exported values.
- A date range is one left-to-right run, so it reads start, arrow, end in both languages.
- A cell with no Arabic letter in it (a Latin item name) is left-to-right and starts at the Arabic edge, so its lines start there.
- A date that is only displayed is `yyyy-MM-dd`. A date picker shows the same while it is not being typed in; when the caret enters, it shows the Windows format it accepts.
- Icons, ticks and logos do not mirror. Disclosure arrows do.
- No letter-spacing. Wrapped Arabic gets 1.5 line height.
- Digits are 0-9 in both languages, dates and counts included (`MainWindow.Digits`).
- Money keeps three decimals. Zero is quiet (Secondary) in tables, so real amounts stand out.

## 5. Components

| Component | Rule |
|---|---|
| **Primary button** | Filled blue. One per screen. In a form it sits in the footer, at the end edge |
| **Secondary button** | White, soft outline |
| **Tonal button** | Blue tint. A step inside a form that saves nothing (add line, apply line), and the first command for a selected row |
| **Quiet button** | No outline. Commands on the selected row, close, language |
| **Danger button** | Red text, red tint on hover. Filled red never appears |
| **Text field, dropdown, date** | Same height, outline, radius. Hover darkens the outline, focus is a 2 px blue outline, error a red one, disabled a sunken fill with readable text |
| **Checkbox** | The tick is drawn left-to-right in both languages |
| **Table** | One row height, heading included; a row grows where a name wraps, as far as it needs. Room runs out in a fixed order: names wrap, cell padding goes from 12 to 7 (`DesignFit.cs`), then the less important columns move to a second line of the row as "label: value" pairs, named under the headings where they still sort (`DesignRecord.cs`). Text keeps its size and tables do not scroll sideways, down to 640 wide. Figures, codes and dates are never trimmed or wrapped; only a code longer than about 16 times the text size wraps. A wrapped heading aligns with its figures. White heading, SemiBold label, one rule under it. Hairline between rows, no stripes. Slim scrollbar laid over the end margin, so row rules reach the edge |
| **Command bar** | Commands for the selected row are attached to the top of their table, off until a row is selected where the screen already worked that way |
| **Status pill** | Section 2 tones |
| **Totals block** | One label and one figure per line, figures share an edge, a rule above the result. Only the result is SemiBold, its figure in the Title size |
| **Empty table** | Says it is empty, in the middle of the space under the headings |
| **Form** | Title and Cancel on top (Close when there is nothing to save), fields in columns when there is room, footer with the totals and the main action together at the end, on the side of the amount columns; the totals move above the buttons when both do not fit |
| **Menu, tooltip, calendar** | Same surface, outline, radius and type as the dropdown |
| **Scrollbar** | One slim style for the whole app. Thumb at least 28. On pages and forms it lies over the margin, so no edge moves when it appears |
| **Inline error** | Red tint box under the form title, announced to screen readers |

Motion: hover, press and focus change at once, with no animation. This also respects the Windows setting.

## 6. Screens

- **Shell.** The rail is grouped by hairlines: daily work, stock, review and tools. Each entry has its own icon. A slim white bar holds the company name, the date and the language button.
- **Lists.** Title, one line of help, one row of search, filters and create buttons, then the table with its command bar. At text size 20 the invoices list shows at least 8 rows in the standard window.
- **Home.** Balances in one strip, four actions in one row, recent activity below. Only the data the screen already loads.
- **Invoice.** Date, customer and due date on one line; the item table is the main area; tax, payment and notes under it; net, tax and total aligned in the footer beside the one primary button.
- **Reports.** Report, dates and View on one line; output commands in one quiet bar, grouped; total rows are SemiBold.
- **Print.** Column widths are measured from the text and are fractions of one. Result rows follow the same rule as on screen. The preview shows a white page with an edge on the pale workspace. Letterhead (company, logo), document title and number over a rule, party and dates in two columns, a table with rules only, a totals block at the end edge, notes, signature. A document of several pages repeats its name and numbers every page. A flow document cannot repeat column headings, so page 2 has none.

## 7. Do not

- Two filled buttons in one view, or a button stretched across a page.
- Colour without a word, or a coloured stripe down a card.
- A card inside a card, a grid of identical cards, shadows on anything that is not a popup.
- Gradients, glass, glow, emoji, pill-shaped buttons.
- A number that wraps, is trimmed, or sits away from its heading.
- Text below the floors in section 3. A click target below 36.
- A new literal colour in C#.
- Replacing a Windows message box: that is behaviour, not design.

## 8. Contracts the preview checks rely on

See `WorkspaceLayout.cs`, `DropdownSearch.cs` and the `*PreviewChecks.cs` files. In short: button captions stay strings where they are searched for; the first text box in a page is its search box; dropdown template part names stay; stock and purchasing keep their tables as direct children of the page; the More menu has four entries; tables stay virtualized inside a finite height.
