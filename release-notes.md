# حساب 0.13.0: واجهة أوضح وأرتب

- شاشات وجداول ونماذج أوضح، بنفس القائمة الجانبية ونفس طريقة العمل.
- الأسماء الطويلة تظهر كاملة، والجداول تناسب النوافذ الصغيرة والخط الكبير دون تمرير جانبي.
- عمود «إجمالي السطر» في الفواتير، وترتيب صحيح للأعمدة الرقمية، وصافي الضريبة في عموده الصحيح.
- كلمات واضحة للحالات والصلاحيات، وزر «المساعدة»، وتسمية الطرف في المستند حسب نوعه.
- مستندات وتقارير مطبوعة أوضح.

## English

This release refines the interface. Accounting rules and saved data are unchanged.

- Clearer pages, tables and forms, with the same side menu and the same workflow.
- Long names show in full. In small windows or with large text, less important columns move to a second line in the same row.
- A line total column on invoices, correct sorting of numeric columns, and net sales tax shown in its own column.
- Readable statuses and roles, a Help button, and party labels that match the document type.
- Clearer printed documents and reports.
- New ledgers start with text size 18. Existing ledgers keep their saved size.

## Upgrade and scope

The database format is the same as in 0.12.0 (schema 8). Save a backup before upgrading. Saved report snapshots keep their original wording. The pictures in the Arabic PDF guide show the previous look.

## Validation

640 automated checks run on the packaged x64 and x86 programs before publishing. ARM64 is built but not run. Physical printing, screen readers, high contrast and scaled displays remain manual checks.
