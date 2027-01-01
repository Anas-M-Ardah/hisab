using System.IO;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
namespace Hisab;
// A plain list as shop owners keep it: two unrelated columns, headings on the second row, gaps and repeated rows.
public static class ListImportTests
{
    public static string Fixture(string directory,string name)
    {
        var rows=new (uint Row,string Code,string Customer)[]{(2,"الكود","المستلم"),(3,"","مدرسة  تجريبية أولى "),(4,"XY-01\n","Sample School"),(5,"AB-20"," شركة\u00a0مثال\u200e "),(6,"sample fee","مدرسه تجريبية اولى"),(7,"ab-20 ","sample school"),(8,"","عميل أخير"),(9,"لوح تجريبي","")};
        string path=Path.Combine(directory,name+".xlsx");using var book=SpreadsheetDocument.Create(path,SpreadsheetDocumentType.Workbook);var wb=book.AddWorkbookPart();wb.Workbook=new Workbook();var ws=wb.AddNewPart<WorksheetPart>();var data=new SheetData();
        foreach(var (number,code,customer) in rows){var row=new Row{RowIndex=number};foreach(var (column,value) in new[]{("B",code),("C",customer)})if(value.Length>0)row.Append(new Cell{CellReference=column+number,DataType=CellValues.InlineString,InlineString=new InlineString(new Text(value){Space=SpaceProcessingModeValues.Preserve})});data.Append(row);}
        ws.Worksheet=new Worksheet(data);wb.Workbook.Append(new Sheets(new Sheet{Name="Sheet1",SheetId=1,Id=wb.GetIdOfPart(ws)}));wb.Workbook.Save();return path;
    }
    public static Dictionary<string,int> Map(ImportSheet sheet,string[] fields,string[][] aliases){var row=sheet.Rows.Single(r=>r.Number==ImportHeaders.Detect(sheet,aliases));return fields.Select((field,i)=>(field,column:ImportHeaders.Column(row,aliases[i]))).ToDictionary(x=>x.field,x=>x.column);}
    public static void Run(string directory,List<string> results)
    {
        void Check(bool ok,string name){if(!ok)throw new Exception(name);results.Add("PASS "+name);}
        void Reject(Action action,string name){try{action();}catch(InvalidOperationException){results.Add("PASS "+name);return;}throw new Exception("Expected rejection: "+name);}
        string path=Fixture(directory,"plain-list");List<ImportSheet> sheets;using(new FileStream(path,FileMode.Open,FileAccess.ReadWrite,FileShare.ReadWrite))sheets=ExcelWorkbook.Read(path);var sheet=sheets.Single();
        using var s=new Store(Path.Combine(directory,"lists-"+Guid.NewGuid()+".db"));var a=new AccountingService(s);var today=DateTime.Today;
        var itemMap=Map(sheet,ItemImportMapping.Fields,ImportHeaders.Items);var accountMap=Map(sheet,AccountImportMapping.Fields,ImportHeaders.Accounts);
        Check(ImportHeaders.Detect(sheet,ImportHeaders.Items)==2&&itemMap["Code"]==1&&itemMap["Name"]==-1&&accountMap["Name"]==2&&accountMap["Code"]==-1,"Headings below the first row are found and item codes are not taken as customer codes");

        var items=a.PreviewItemImport(ItemImportMapping.Read(sheet,2,itemMap),today,1);
        Check(items.CanImport&&items.Rows.Count==5&&items.Rows.Count(r=>r.Action=="New")==4&&items.Rows.Single(r=>r.Row==7) is {Action:"Skip"} again&&again.Message.Contains("row 5"),"A code-only list previews each product once");
        Check(a.CommitItemImport(items,path)==4&&s.Items().Single(i=>i.Code=="XY-01") is {Name:"XY-01",Stock:true,Qty:0}&&s.Items().Any(i=>i.Code=="لوح تجريبي"),"Items without a name column use the code as the name");
        Check(!a.PreviewItemImport(items.Input,today,1).CanImport,"Importing the same item list again adds nothing");
        var plain=ItemImportTests.Input("PLAIN","","") with {Barcode=""};
        Check(a.PreviewItemImport([plain,plain with {Row=3,Name="Another name"}],today,1).Rows.All(r=>r.Action=="Error"),"Repeated codes with different details stay errors");

        s.SaveAccount(null,"OLD-1","شركة مثال","Unclassified");long old=s.AccountId("OLD-1");s.SaveAccount(null,"GROUP","Customers","Customer");long group=s.AccountId("GROUP");s.SaveAccount(null,"SAME","عميل أخير","Supplier");
        var read=AccountImportMapping.Read(sheet,2,accountMap);int before=s.Accounts().Count;var plan=a.PreviewAccountImport(read,"Customer",group);
        Check(plan.CanImport&&plan.Rows.Select(r=>r.Action).SequenceEqual(["New","New","Update","Skip","Skip","New"])&&s.Accounts().Count==before,"Customer preview finds repeats despite spelling variants and writes nothing");
        Check(plan.Rows[0].Name=="مدرسة تجريبية أولى"&&plan.Rows[2].Name=="شركة مثال"&&plan.Rows[0].Code=="CUS-0001"&&plan.Rows[5].Code=="CUS-0003","Customer names are cleaned and codes are numbered");
        Check(a.CommitAccountImport(plan,path)==4&&s.Accounts().Count==before+3&&s.Accounts().Count(x=>x.ParentId==group&&x.Kind=="Customer")==4&&s.Accounts().Single(x=>x.Id==old) is {Kind:"Customer",Code:"OLD-1"},"Customers are added under the chosen account and an unclassified match is reused");
        Reject(()=>a.CommitAccountImport(plan,path),"A customer batch cannot be committed twice");Check(a.PreviewAccountImport(read,"Customer").Rows.All(r=>r.Action=="Skip"),"Importing the same customer list again adds nothing");
        Check(a.PreviewAccountImport([new(2,"New supplier","")],"Supplier").Rows.Single().Code=="SUP-0001","Supplier lists get their own codes");
        var coded=a.PreviewAccountImport([new(2,"Branch","B-1"),new(3,"Branch","B-2"),new(4,"Other","b-1"),new(5,"Taken","GROUP"),new(6,"","B-3")],"Customer");
        Check(!coded.CanImport&&coded.Rows.Select(r=>r.Action).SequenceEqual(["New","New","Error","Error","Error"]),"Conflicting codes and missing names are errors, and branches may share a name");
        Reject(()=>a.PreviewAccountImport(read,"Supplier",group),"Parent of another type is rejected for an import");Reject(()=>a.PreviewAccountImport(read,"Cash"),"Only customers and suppliers can be imported");
        s.SaveAccount(null,"TREE","Group name","Unclassified");s.SaveAccount(null,"LEAF","Leaf","Unclassified",s.AccountId("TREE"));Check(a.PreviewAccountImport([new(2,"Group name",""),new(3,"Leaf","")],"Customer").Rows.All(r=>r.Action=="Skip"),"Unclassified accounts inside a group are not changed by an import");
        var pair=a.PreviewAccountImport([new(2,"Roll one","R-1"),new(3,"Roll two","R-2")],"Customer");s.Exec("CREATE TRIGGER reject_account BEFORE INSERT ON accounts WHEN NEW.code='R-2' BEGIN SELECT RAISE(ABORT,'test failure'); END");bool failed=false;try{a.CommitAccountImport(pair,path);}catch(Microsoft.Data.Sqlite.SqliteException){failed=true;}s.Exec("DROP TRIGGER reject_account");Check(failed&&!s.Accounts().Any(x=>x.Code=="R-1"),"A failed customer import saves nothing");
        s.SaveUser("list-viewer","list-viewer-password","Viewer");s.Login("list-viewer","list-viewer-password");Reject(()=>a.PreviewAccountImport(read,"Customer"),"Viewer cannot import customers");
    }
}
