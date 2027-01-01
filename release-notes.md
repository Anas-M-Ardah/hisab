# حساب 0.15.0: استيراد العملاء والأصناف من Excel

- «دليل الحسابات» ثم «استيراد Excel»: أضف كل العملاء أو الموردين من ملف Excel مرة واحدة. يكفي عمود واحد فيه الأسماء، والكود يُرقَّم تلقائيًا.
- استيراد الأصناف يقبل الآن قائمة فيها أكواد فقط؛ يصبح الكود هو اسم الصنف ويمكن تعديله لاحقًا.
- يمكن أن يكون العملاء والأصناف في الملف نفسه. يعثر البرنامج على صف العناوين وحده، ويتخطى الأسماء والأكواد المكررة والموجودة.
- ترى كل صف قبل الحفظ، ولا يُحفظ شيء حتى تؤكد.

## English

- **Accounts, then Import Excel:** add all customers or suppliers from a workbook at once. One column of names is enough, and codes are numbered automatically.
- **Item import** now accepts a list that only has codes. The code becomes the item name, which you can edit later.
- Customers and items can be in the same file. The heading row is found automatically, and names and codes that repeat or already exist are skipped.
- A workbook that is still open in Excel can be read.
- You see every row before saving, and nothing is saved until you confirm.

## Upgrade and scope

The database format is the same as in 0.14.0 (schema 8). Items imported without a type are stock items with zero quantity; change services by editing the item. Customer opening balances are entered separately.

## Validation

673 automated checks run on the packaged x64 and x86 programs before publishing. ARM64 is built but not run.
