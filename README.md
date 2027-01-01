# حساب — Hisab

برنامج حسابات مكتبي لويندوز، بالعربية مع خيار الإنجليزية. البيانات محفوظة محليًا، ولا تحتاج إلى تثبيت قاعدة بيانات أو إنشاء حساب للاستخدام الشخصي.

**[تنزيل البرنامج لويندوز — اضغط هنا](https://github.com/Anas-M-Ardah/hisab/releases/latest/download/Hisab-Windows.zip)**

**[دليل البدء بالعربية (PDF)](https://github.com/Anas-M-Ardah/hisab/releases/latest/download/Setup-Guide-Arabic.pdf)**

## تنزيل البرنامج وفتحه

1. افتح **Releases**، ثم أحدث إصدار.
2. تحت **Assets** اضغط **Hisab-Windows.zip** وانتظر اكتمال التنزيل.
3. افتح مجلد **التنزيلات / Downloads** على الكمبيوتر.
4. اضغط بزر الفأرة الأيمن على الملف، ثم اختر **استخراج الكل / Extract All**.
5. افتح المجلد المستخرج، ثم افتح **Start-Hisab.cmd** بنقرتين.
6. اكتب اسم المحل إن أردت، واختر حجم الخط، ثم اضغط **ابدأ استخدام البرنامج**.
7. افتح **Setup-Guide-Arabic.pdf** الموجود في المجلد لشرح تجهيز العملاء والأصناف وأول فاتورة وحفظ نسخة احتياطية.

لا تحتاج إلى Git أو أوامر clone. ملف **Hisab-Windows.zip** في الإصدار يحتوي البرنامج الجاهز للتشغيل. خيار **Code → Download ZIP** وملفات **Source code (zip)** تحتوي ملفات التطوير.

## الإصدار ٠٫٤

- أيقونة خاصة للبرنامج واختصار **Hisab** على سطح المكتب يُنشأ تلقائيًا عند الفتح.
- حسابات رئيسية وفرعية مع أرصدة مجمعة، ووارد وصادر للمخزون.
- قبض بشيكات متعددة مع تاريخ استحقاق لكل شيك.
- حجم خط من ١٤ إلى ٢٨ نقطة وجداول أوضح.

- واجهة عربية من اليمين إلى اليسار، مع الإنجليزية والخط الكبير.
- فتح مباشر للاستخدام الشخصي، مع رمز فتح اختياري.
- فواتير بيع وشراء، سندات قبض وصرف، شيكات، مخزون، مرتجعات وتقارير.
- قاعدة بيانات محلية مشفرة ونسخ احتياطية محمولة بكلمة مرور.
- نسخ Windows x64 وx86 وARM64، يختارها ملف التشغيل تلقائيًا.

اجتاز الإصدار ١٣٣ فحصًا على كل من x64 وx86. جرى بناء نسخة ARM64، ولم تُختبر على جهاز ARM. الملفات التنفيذية غير موقّعة بشهادة توقيع برامج. الطباعة على طابعة فعلية واستخدام جهاز آخر يحتاجان إلى تحقق. تصدير ضريبة المبيعات الأردنية ورقة للمراجعة؛ ليس إقرارًا مقدمًا إلى الدائرة.

لا يتضمن الإصدار معاملات تجريبية أو أسماء عملاء أو أصناف. يبدأ الدفتر الجديد بالحسابات الأساسية فقط.

## Development

C# / .NET 10 / WPF, SQLite, encrypted local snapshots. The release includes `Source.zip`, architecture and validation notes, and third-party notices. See `source/build.ps1` for Windows builds.

## الضمان والاستبدال المجاني — 0.11.0

تسجيل ضمان الأجهزة حسب التسلسلي والفاتورة، واستلام المطالبات ومتابعة المورد، مع استبدال مجاني وشهادة ضمان وإيصال قابلين للطباعة. الجهاز التالف يبقى خارج المخزون المتاح، والبديل يرث نهاية الضمان الأصلية. [دليل الضمان والاستبدال](WARRANTIES.md).

Schema 7: back up before upgrading; older versions cannot open upgraded data.

## 0.15.0: Import customers and suppliers from Excel

Import customers or suppliers from a plain list of names, and items from a list that only has codes. Headings may start on any row, and repeated rows are skipped. See [Excel import](EXCEL-IMPORT.md).

## 0.14.0: Bulk delete and reset

Delete many unused items or accounts at once, cancel several documents together, and reset the whole ledger from Settings after an automatic safety copy. New ledgers no longer include customer or item names. See [release notes](release-notes.md).

## 0.13.0: Refined interface

Clearer pages, tables, forms and printed documents in Arabic and English. Long names show in full, and tables fit small windows and large text without sideways scrolling. Accounting rules and the database format are unchanged. See [release notes](release-notes.md).

## 0.12.0 — Accounting integrity and reporting

Comparative statements, cash-flow reporting, historical inventory/GRNI reconciliation, detailed opening balances, noncash disclosures and fixed report snapshots. See [release notes](release-notes.md) for upgrade instructions and scope.
