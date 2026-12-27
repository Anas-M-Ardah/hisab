# Hisab design system: Daftar

The interface is a bound ledger: a dark green binding, a white ruled sheet, and money that always stands in its own column. This file is the source of truth. Code uses the names below, never raw values.

## Principles (higher wins)
1. Numbers are the content. Figures are the easiest thing to find, compare and trust.
2. Clarity on money and status beats style.
3. Dense but calm: many rows, exact alignment, few lines, few colours.
4. One obvious next action.
5. Arabic is designed first, not mirrored afterwards.
6. Familiar Windows behaviour.

## Colour tokens (source/Theme.xaml)
| Token | Value | Use |
|---|---|---|
| Brush.Window | #F0F4F1 | The desk behind the sheet |
| Brush.Surface | #FCFEFC | Sheet, tables, fields, menus |
| Brush.Sunken | #E3EBE6 | Hover, read-only |
| Brush.Head | #E8EFEA | Table head, table foot, footer band |
| Brush.Text / Brush.Secondary | #15241E / #485A51 | Ink / supporting ink |
| Brush.Border | #71867B | Writing line of a field, control outline |
| Brush.Divider | #DAE4DD | Hairlines |
| Brush.FieldEdge | #A7B8AE | Sides and top of a field at rest |
| Brush.Rule | #B9483C | The margin rule before money. Never text, never a button |
| Brush.Primary, .Hover, .Pressed | #17594A, #0F4739, #0A372C | The one next action, links to the current place |
| Brush.OnPrimary | #FFFFFF | Text on primary |
| Brush.Selection | #D5E7DC | Selected row, highlighted choice |
| Brush.Focus / Brush.NavFocus | #A85200 / #FFC76B | Keyboard focus on paper / on the binding |
| Brush.Nav, NavText, NavMuted, NavHover | #1A4035, #FFFFFF, #B9CEC4, #28544A | The binding |
| Brush.Success + Tint | #1A6238 on #DDF0E2 | Cleared, accepted, fulfilled |
| Brush.Warning + Tint | #744600 on #FBEDC6 | Pending, open, expired |
| Brush.Danger + Tint | #A0221B on #FBE3E0 | Cancelled, bounced, error, destructive command |
| Brush.Info + Tint | #1D526E on #DEECF4 | Sent, issued, active |
| Brush.Neutral + Tint | #44534C on #E5EBE7 | Posted, draft, closed |
| Print.Paper, Ink, Soft, Line | #FFFFFF, #15241E, #485A51, #B9C7BF | Printed pages only: paper stays white and ink dark whatever the screen theme |

Windows high contrast maps every Brush.* to system colours in UiTheme.cs. Print.* is not mapped on purpose. No large area is pure white with pure black text: the sheet is #FCFEFC and the ink #15241E.

### Contrast (calculated, WCAG formula)
| Pair | Ratio | Needed |
|---|---|---|
| Text on Surface / Window / Selection | 15.90 / 14.52 / 12.50 | 7 |
| Secondary on Surface / Window / Head / Sunken / Selection | 7.25 / 6.62 / 6.29 / 6.05 / 5.70 | 4.5 |
| OnPrimary on Primary / Hover / Pressed | 8.19 / 10.60 / 13.16 | 4.5 |
| Primary on Surface / Window / Selection | 8.08 / 7.38 / 6.35 | 4.5 |
| NavText / NavMuted on Nav | 11.48 / 6.94 | 4.5 |
| Border on Surface / Window | 3.84 / 3.50 | 3 |
| Focus on Surface / Window / Selection | 5.35 / 4.89 / 4.21 | 3 |
| NavFocus on Nav | 7.46 | 3 |
| Rule on Surface / Head | 5.11 / 4.43 | 3 |
| Success, Warning, Danger, Info, Neutral on own tint | 6.19, 6.89, 6.27, 7.01, 6.71 | 4.5 |

Focus on Primary is only 1.51, so the focus ring never touches the button: it is drawn outside with a gap.

## Type
IBM Plex Sans Arabic 1.1.0 (SIL OFL 1.1, ThirdParty/IBM-PLEX-OFL.txt), weights 400, 500, 600, 700 (body 400, headers, buttons and the money that matters 500, titles and final totals 600), embedded as Resources, falling back to Segoe UI. All Western digits are 0.6 em wide in every weight, so figures are tabular without a font feature. The interface and the printed page show Western digits in both languages; digits typed inside a fixed sentence stay as written. Never letter-space Arabic. Never set Arabic in capitals or italics.

Every size is a ratio of the user's saved text size (14 to 28, default 20).

| Role | Ratio | At 20 | Floor |
|---|---|---|---|
| Title | 1.30 | 26 | 19 |
| Heading (dialog title) | 1.10 | 22 | 17 |
| Section | 0.95 | 19 | 16 |
| Body, buttons, fields | 0.80 | 16 | 14 |
| Table | 0.78 | 15.6 | 14 |
| Label, hint | 0.75 | 15 | 14 |
| Small (counts, date) | 0.68 | 13.6 | 13 |

## Space and shape
Spacing 4, 8, 12, 16, 24, 32. Corners 4 on controls and surfaces. Control.Height is max(40, 2 x size). Row.Height is max(36, 2 x size); account organizer rows never go below 40. One shadow, only on popups. Hover and focus only, no movement.

## Components
- **Binding and tabs.** Dark bar with the product name and section tabs. The open tab is paper and joins the page. The second line lists the pages in that section, the current one with a green underline, and carries company and date at the far end. The company name is always shown: it takes a line of its own when it does not fit whole, wraps to its full length when it is longer than the window (never dots), and the date is the first to give way. Tabs wrap when the window is too narrow.
- **Buttons.** Primary (solid green), secondary (paper with outline), quiet (text on the command strip), danger (red text and outline, only for cancel, remove, reverse). A lone button is as wide as its words. Focus is an outer ring.
- **Command strip.** Commands for the selected row are quiet buttons on a strip joined to the top of its table. The buttons the app already ties to the selection stay disabled until a row is selected; the others behave as before.
- **Table.** Head and rows share an edge. Text starts at the reading edge; figures end at the physical right in both languages. A red rule stands before the first money column. Rows are divided by one hairline. Money never wraps or ends in dots; names, and codes longer than their column, take a second line. Each column keeps room for its longest figure, code or word (FitColumns). When the columns do not fit, the text eases down by at most a tenth (never below 14), then the side padding goes from 12 to 8 (Table.Cell, Table.Head). When that is not enough the row becomes a stacked record, at the full text size. A table never scrolls sideways. Report tables end on a whole row (FitRows). The scrollbar has its own gutter. An empty table says so.
- **Stacked record.** The name, the number or code and the main amounts stay in columns. The other columns move to a full-width second line of the same row as "label: value" pairs that wrap: quiet label, normal value, empty values left out. The table head gets a second line with the same names (FoldedHead); they sort like headings and show the arrow. One hairline closes the whole record, and selection covers both lines. The order of what stays is in FoldRank (DesignRecords.cs). A debit column and its credit column (Twin) stay together or move together. When a table has one balance, that is the main figure; only a table without one, such as the trial balance, keeps the debit and credit balances as its main pair. Use LedgerGrid, not DataGrid, for every table.
- **Totals.** Label and figure on one line, figures share an edge, single rule above a result, double rule under the final one.
- **Fields.** Hairlines at rest with a slightly darker bottom line; the line thickens and turns green only where the cursor is. Labels sit beside the field when there is room, above it when not; all rows of one form change together. Text is clipped only by the full height of a field, never by its line height, because final ya and jim reach below the line. In a wide form every field starts on the same edge: a full-width row measures its label like the two-column rows around it, and a long label wraps instead of pushing its field. Read-only is sunken. Dates read yyyy-MM-dd.
- **Checkbox.** Square; the tick is never mirrored; a long label wraps.
- **Folding section.** The heading wraps, and the control carries it as its accessible name.
- **Status.** Soft tint, strong text, and always the word.
- **Dialog.** Opens as tall as its content, up to the screen, then keeps the size the user gives it. Title at the top, fields in the middle, a footer band with totals at the start and actions at the end. In a narrow dialog the totals stand above the actions. The primary is always the outermost. Errors appear under the title as a danger band.
- **Bidi.** Codes, dates, ranges and amounts are separate left-to-right runs when shown. Stored values, exports and searches never change.

## Print
A4, letterhead with company and logo opposite the document name and number, one ink rule, party and facts side by side, table, totals block with single and double rules, terms, signature line, document name and page x / y at the foot of every page. A table that runs on repeats its headings on the next page and no row splits across pages. Column widths are measured and shared out to a sum of one: WPF drops the last column when star widths sum to more than about 100. Totals share the edge of the last table column, with JOD in a column of its own. A wide table prints in smaller type (12.5 down to 9.5 by column count). Works without a logo and without colour.

## Wording
No long dash. Use a colon, comma, full stop or brackets. A cell with no value shows "-". Number ranges keep the short dash (1–30).

## Do not
Sidebar with blue, gradients, blur, glow, pills everywhere, cards in a grid, a coloured stripe on every card, oversized figures, icons without words, red as decoration, total rules on anything that is not a total, zebra stripes, centred text in tables, raw colours in C#.
