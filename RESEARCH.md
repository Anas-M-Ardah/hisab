# Shared research (27 Dec 2026)

Lessons are quoted from the page itself. A page that could not be opened has no lesson here. "Inference" marks our own step beyond the source.

| Source | Opened | Lesson for Hisab |
|---|---|---|
| Business Central list pages | yes | Important columns first: "only the first few columns will be made visible". One main grid per list: "Use a single repeater control in the content area of a list page." |
| Business Central page types | yes | Pick the layout from the task; "Columns are ordered relative to their importance." Header fields that control a grid (invoice, journal) are a worksheet, not a list. |
| Business Central card pages | yes | "Place the most important fields in the first FastTab"; "show the most important fields by default and let users show more fields as needed." |
| SAP table usage | NO (HTTP 403) | No lesson taken. |
| Carbon data table | yes | "The column header row should always match the row size of the table." Row scale 24/32/40/48/64; default small: extra-large rows only for two lines of content. Header 14 SemiBold, 16 between columns. |
| Elastic table layout | yes | "Never wrap or truncate any numeric, boolean, monetary values and short-text columns." Scroll sideways rather than "compressing columns into illegibility". |
| A List Apart, tables | yes | "Right-align numbers"; "match the alignment of headings to the alignment of the data"; "Avoid zebra striping, tints and fills"; lining tabular figures; no centred text. |
| Intuit numbers | yes | "place the minus symbol in front of the currency symbol". Hisab always keeps JOD's 3 decimals, which overrides Intuit's 2-decimal rule. No alignment advice there. |
| Xero design language | yes | Colour and type "are stored as tokens that flow directly from design into code"; "tabular numbers and aligned decimals". |
| Workday RTL and bidi | NO (HTTP 404) | No lesson taken. |
| Apple right to left | page shell only; text read from Apple's own page data file | "Don't reverse the order of numerals in a specific number." Flip back/next and progress. Do not flip logos, "universal symbols and marks like the checkmark", or clocks. Align every item of a list the same way, whatever its script. |
| WPF font packaging | yes | Build action Resource, not EmbeddedResource. Code form: `new FontFamily(new Uri("pack://application:,,,/"), "./resources/#Family Name")`; the part after # is the family name, not the file name. A wrong reference falls back silently, so prove the font loaded. |

## Accounting products (page text; screens actually seen are in the next section)
| Product | Observation |
|---|---|
| Xero | Branded template: "Add your logo to a customizable template for branded invoices and quotes". Customer details entered once, reused. |
| QuickBooks | A draft is reviewed before it goes out: "review the draft, make edits, download, and send". |
| Odoo Accounting | Page says nothing about invoice editing or print. It stresses speed of operations. |
| Zoho Books | Quotes convert to invoices; purchase orders become bills. |
| Qoyod (Arabic) | Save as draft, review, then issue ("احفظ الفاتورة مسودة، وراجعها، ثم أصدرها"). Invoice carries the firm's logo and colours. |
| Daftra (Arabic) | Marketing page; print and layout not described in the text read. |

## What we take
1. One row height per table, header included. Numbers never wrap, never truncate, and share an edge with their header.
2. Few rules, no zebra, no fills for decoration.
3. Most-used fields first; the invoice form is a worksheet: small header, big line table, totals.
4. A tick, a clock and a logo keep their shape in Arabic; back/next arrows flip.
5. The printed invoice is the brand: letterhead first, reviewable before issue.

## Baseline observation not in the brief
The report title range runs backwards in Arabic ("27-12-2026 ← 01-01-2026"): `main-reports`. Fix in presentation only.

## Real product screens seen later the same night
Images: C:/Users/lenovo/Desktop/hisab-overnight/refs/screens/img (from the products' own public pages; study structure only, copy no look, icon, logo or artwork).

| Screen | What is visible | Structural lesson |
|---|---|---|
| Xero, edit invoice (`xero2.jpg`) | One white sheet on a quiet grey page. Five header fields in one row. Lines with thin rules only, no boxes. Totals block under the amount column, one rule, then a larger bold Total. Status beside the title. One filled button; Preview is outlined, the rest is behind a menu. | The form reads like the paper invoice: header row, lines, totals on the same edge as the amounts. One filled action. |
| Xero, customer view (`xero1.png`) | The amount is the largest text, due date next, then label/value pairs. | On a document, first the total, then when it is due. |
| Odoo, reconciliation (`odoo-user-interface.png`) | Very dense, hairline rows, no zebra to speak of, numbers and headers on one edge, a pale selected row, only the negative amount is red. | Density stays calm when only rules, weight and one tint separate things. Selected row is pale, not a saturated fill. |
| Odoo, journal items (`odoo-journal-entry.png`) | Debit and credit columns with totals beneath, set off by a heavier rule. | Totals sit under their own columns, never in a sentence. |
| Odoo, register payment (`odoo-partial-payment.png`) | Two columns of label/value, actions together at the reading start of the footer, one filled. | A voucher fits one screen without scrolling. |
| Daftra, order (`daf-a1.png`, Arabic) | Item name strong, price and discount beneath in grey; totals as label at the right, number at the left; Western digits in Arabic text; large saturated green button. | Arabic totals: label right, figure left, digits stay left to right. The big saturated bar is what we avoid. |

Zoho's public images are marketing composites, not screens, so nothing was taken from them. Qoyod, QuickBooks and Business Central gave no usable screenshot.
