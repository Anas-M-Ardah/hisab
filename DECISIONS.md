# Decisions: Refine

The skills used for judgement ask for approval of a direction. The brief approves it in advance, so choices are recorded here.

1. **Direction.** Same navy, same blue. Values were tuned only to reach a calculated contrast. The change people see is order: one main action, grouped commands, twice the rows.
2. **Selected rows are a blue tint, not solid blue.** Status colours and secondary text stay readable on the selected row. Accounts already worked this way.
3. **"Posted" is green, not grey.** It answers "is it in the books?", the question the column exists for. A cancelled document is red.
4. **Cancel stays at the top of a form.** Every form already had it there and it is the first tab stop. Only the main action moved, always to the end of the footer.
5. **A form that has its own Close button no longer shows Cancel as well.** Both did the same thing.
6. **Date pickers.** Changing the picker's culture would change what it accepts when typed. Instead the date is drawn as `yyyy-MM-dd` over the box until the caret enters it.
7. **The due date moved up beside the customer on the invoice.** The brief asks for the dates in a compact header.
8. **Line commands sit together above the line table** (add, edit, remove), instead of one above and two below.
9. **Totals are laid out from the sentence the form already builds.** The sentence is still what confirmations show, so no calculation or wording was touched.
10. **No group captions in the rail.** They would be new wording; a hairline and a gap do the job.
11. **No animation at all**, instead of a short one that has to be switched off for some users.
12. **Softer for a full day** (added when the user asked for it during the night). The blue is less saturated, the selected rail entry is a lighter navy, the first task on Home is tinted instead of filled, and names and codes lost their SemiBold. Every ratio was calculated again; none fell below its limit.
13. **Totals moved beside the main action.** Compared with the Xero invoice, our totals stood on the far side from the amounts. They now sit at the end edge with the result in the Title size.
14. **Numbers in Arabic fields start at the Arabic edge**, under their label, like dates and names. They stay left-to-right.
15. **Arabic text is tagged `ar-001`, not `ar-JO`.** Under `ar-JO`, WPF draws a code that follows Arabic letters backwards (`PI-000001` becomes `000001-PI`). A small test showed both tags format bound numbers and dates identically. Date pickers keep the window's `ar-JO`, so typed dates are read as before, and English keeps its own culture.
16. **The rail is a little wider in English**, so "Warranties & exchanges" fits on one line.
17. **English figures stop 20 units from the edge**, so the overlaid scrollbar never touches the last column.
18. **Long dashes left the wording** in Arabic and English, by an approved list. Stored data and frozen files keep theirs.
19. **Search and commands share a row a little earlier**, so the English items list keeps its rows beside the wider rail.
20. **A table keeps its figures before its names.** When the window is narrow or the text large, names wrap, then the space inside the cells shrinks, and then the row becomes a stacked record (33). A figure is never trimmed.
21. **Printed column widths are shares that add up to one.** WPF gives columns nothing at all once the shares pass 100, which dropped the last column of a printed report. Widths are now measured from the text; a very wide table prints a little smaller (never below 8.5) rather than losing a word.
22. **One rule for emphasised rows, on screen and on paper.** Where every row of a statement is marked as a result, as in the cash flow, only the net, total and closing lines stand out.
23. **A report ends on a whole row** and uses the height the page has left. On a small window the first five rows stay together and the page scrolls.
24. **In Arabic print the currency has its own cell**, so digits end on the edge of the amounts above.
25. *Replaced by 33.* Text no longer shrinks in a table: it stays at the size the user chose.
26. **The rail gives room back in a narrow window.** Below 1200 with text above 20 it is 216 wide and its labels are 17, with the line under the product name at most 16. Every entry stays; long ones wrap, and so does that line. The visible list ends on a whole entry, and a fade shows there is more once it is scrolled.
27. **A search box on its own row is as wide as the table.** The create buttons drop below first, then the filter, so the box never shrinks to nothing beside a long filter. Before this, the English warranties page at text size 24 drew nothing below its title.
28. **Shown words, stored values.** States, roles, yes/no and places are translated in one file, `DesignWords.cs`. A table gets an extra column of words beside the stored one, so its commands still read the original id or state. The user form shows a translated role and saves Admin, Accountant or Viewer.
29. **Digits are 0-9 everywhere**, dates and record counts included, because people type and store them that way. It is set once at the top of every window, menu, tooltip and printed document.
30. **"Close" where nothing is waiting, "Cancel" where something is.** A dialog with no enabled input is for reading and closes. A review before saving has no input either, so it is marked as pending and keeps Cancel.
31. **The line total rounds as the invoice does** (`Store.M` of quantity x price less discount), so the lines add up to the net, or to the total when prices include tax. It sorts by amount.
32. **A new ledger starts at text size 18**, chosen in the welcome window only. A ledger with a user, a document or finished setup keeps its saved size, even one that is not in the list.
33. **A row that does not fit becomes a record of two lines.** The identifier and the main amounts stay in columns; the rest moves to a full-width line under them, as "label: value" pairs that wrap. Names wrap as far as they need, with no dots and no line limit. The text keeps its size and nothing scrolls sideways, down to a window of 640. We chose this over cards because the amounts still stand under each other and can be compared. At text size 28 in a 640 window some reports have room for the first column only, so there the amounts are in the second line too.
34. **The heading says what the second line holds.** Its fields are listed under the column headings, and each one sorts on a click or with the keyboard. A copied row keeps every column, and so do a saved snapshot, CSV and print.
35. **Columns come back only with 24 units to spare**, more than a scrollbar takes, and at most six times in one layout. So a record and a table never alternate.
36. **A long name asks for more width**, about a quarter of its length, before it wraps. Without this one long customer made a tall stack of single words.
37. **Totals stand above the buttons of a form when both do not fit.** At large text in a narrow window the total was cut before this.
38. **The accounts page scrolls in a short window**, so the tree keeps room for a few records. The title of a long printed document wraps in its footer too.
39. **Each report keeps the figure it is read for.** The ledger keeps its balance, cash-flow details the movement, a comparison its current period. Keeping simply the last figure left a column of zero credit balances in the ledger at 640.
40. **A dropdown wraps the name it shows**, and the two report dates go one under the other when they would be cut.

## Round five, last fixes
- English text inside an Arabic screen (fields and labels in document branding, names in two languages) keeps its left-to-right order, or "within 30 days" is shown scrambled.
- Button labels, tool cards and folded-section headings wrap instead of being cut in the narrowest window at the largest text.
