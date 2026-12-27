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
