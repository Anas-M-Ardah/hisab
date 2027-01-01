# حساب 0.14.0: حذف جماعي وإعادة ضبط

- «حذف أصناف…» و«حذف حسابات…»: حدد سجلًا أو عدة سجلات أو «تحديد كل الظاهر» ثم احذفها مرة واحدة. السجل المستخدم في مستند يبقى، ويظهر سبب بقائه.
- «إلغاء عدة مستندات…» في الفواتير والمستندات: سبب واحد لعدة مستندات. تبقى في السجل كمستندات ملغاة ويعود أثرها على الأرصدة والمخزون.
- «إعادة ضبط قاعدة البيانات…» في الإعدادات: دفتر فارغ كأنه جديد، بعد حفظ نسخة أمان تلقائيًا.
- الدفتر الجديد يبدأ بالحسابات الأساسية فقط، دون أسماء عملاء أو أصناف جاهزة.

## English

- **Delete items / Delete accounts:** tick one, several or all shown, then delete them together. Records used in documents stay, with the reason shown.
- **Cancel several documents:** one reason for many documents. They stay in history as cancelled, and their effect on balances and stock is undone.
- **Reset database** in Settings: an empty ledger, as if newly installed. A safety copy is saved first. Administrators only.
- New ledgers start with the core accounts only. The customer and item names that used to come with the app are gone.

## Upgrade and scope

The database format is the same as in 0.13.0 (schema 8). Existing ledgers keep their names until you delete them or reset the ledger. A reset erases accounts, items, documents, settings and users; the interface language is kept. To undo it, open Backups and restore the file in the backups folder whose name starts with `before-reset`. That file opens only on the same Windows profile, so save a portable backup if you need the data elsewhere.

## Validation

656 automated checks run on the packaged x64 and x86 programs before publishing. ARM64 is built but not run.
