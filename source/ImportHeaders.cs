using System.Globalization;
namespace Hisab;
// Finds the heading row and the columns of a workbook the user made, which may start on any row.
public static class ImportHeaders
{
    public static readonly string[][] Items=[["code","itemcode","sku","كود","الكود","كودالصنف","رمزالصنف","رقمالصنف"],["name","itemname","اسم","الاسم","الصنف","اسمالصنف"],["type","النوع"],["price","sellingprice","سعرالبيع"],["barcode","الباركود"],["openingquantity","quantity","qty","الكميةالافتتاحية"],["unitcost","cost","تكلفةالوحدة"],["serialized","تتبعالأجهزة"],["serials","serialnumbers","أرقامالأجهزة"]];
    // A plain "code" heading is left alone: in a sheet that also lists items it belongs to them.
    public static readonly string[][] Accounts=[["name","customer","customers","customername","client","clientname","supplier","suppliers","suppliername","accountname","recipient","اسم","الاسم","العميل","العملاء","اسمالعميل","الزبون","اسمالزبون","المستلم","المورد","الموردون","الموردين","اسمالمورد","اسمالحساب"],["customercode","suppliercode","accountcode","كودالعميل","رقمالعميل","كودالمورد","رقمالمورد","كودالحساب","رقمالحساب"]];
    static string Normalize(string value)=>new(value.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
    public static int Column(ImportSheetRow? row,string[] names)=>row==null?-1:row.Cells.Where(c=>names.Contains(Normalize(c.Value.Text))).Select(c=>c.Key).DefaultIfEmpty(-1).Min();
    public static int Detect(ImportSheet sheet,string[][] aliases)
    {
        var top=sheet.Rows.Where(r=>r.Number<=100).ToList();if(top.Count==0)return 1;
        // The first of the best rows wins; without any known heading, the first row that has something in it.
        return top.MaxBy(row=>aliases.Count(names=>Column(row,names)>=0))!.Number;
    }
    // Spaces, line breaks and the invisible direction marks that come with text pasted into Excel.
    public static string Clean(string value)=>string.Join(' ',new string(value.Where(c=>char.GetUnicodeCategory(c)!=UnicodeCategory.Format).ToArray()).Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries));
    // The same name typed twice often differs only in hamza, taa marbuta or diacritics.
    public static string NameKey(string value)=>new(Clean(value).Where(c=>c!='ـ'&&char.GetUnicodeCategory(c)!=UnicodeCategory.NonSpacingMark).Select(c=>c switch {'أ' or 'إ' or 'آ'=>'ا','ة'=>'ه','ى'=>'ي',_=>char.ToLowerInvariant(c)}).ToArray());
}
