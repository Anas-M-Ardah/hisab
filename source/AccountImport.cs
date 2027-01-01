using System.Data;
using System.Globalization;
using static Hisab.Store;
namespace Hisab;
public record AccountImportInput(int Row,string Name,string Code,string Error="");
public record AccountImportRow(int Row,string Name,string Code,string Action,string Message,long? Existing=null);
public record AccountImportPlan(IReadOnlyList<AccountImportInput> Input,string Kind,long? Parent,IReadOnlyList<AccountImportRow> Rows)
{
    public bool CanImport=>Rows.All(r=>r.Action!="Error")&&Rows.Any(r=>r.Action is "New" or "Update");
}
public static class AccountImportMapping
{
    public static readonly string[] Fields=["Name","Code"];
    public static List<AccountImportInput> Read(ImportSheet sheet,int headerRow,IReadOnlyDictionary<string,int> map)
    {
        if(sheet.Error.Length>0)throw new InvalidOperationException(sheet.Error);
        int name=map.GetValueOrDefault("Name",-1),code=map.GetValueOrDefault("Code",-1);
        if(headerRow<1||headerRow>100||name<0)throw new InvalidOperationException("اختر عمود الاسم / Choose the name column");
        if(name==code)throw new InvalidOperationException("لا تستخدم العمود لأكثر من حقل / Map each column only once");
        var result=new List<AccountImportInput>();foreach(var row in sheet.Rows.Where(r=>r.Number>headerRow))
        {
            var label=sheet.Cell(row,name);var number=sheet.Cell(row,code);
            if(ImportHeaders.Clean(label.Text).Length+number.Text.Length+label.Error.Length+number.Error.Length==0)continue;
            string error=label.Error.Length>0?label.Error:number.Error.Length>0?number.Error:number.Text.Length>0&&!number.IsText?"احفظ الكود كنص للحفاظ على الأصفار / Store codes as text to preserve leading zeros":"";
            result.Add(new(row.Number,ImportHeaders.Clean(label.Text),number.Text.Trim(),error));
        }
        if(result.Count==0||result.Count>ExcelWorkbook.MaxRows)throw new InvalidOperationException("اختر من 1 إلى 5000 صف بيانات / Select 1 to 5000 data rows");return result;
    }
}
public sealed partial class AccountingService
{
    public AccountImportPlan PreviewAccountImport(IReadOnlyList<AccountImportInput> input,string kind,long? parent=null)
    {
        store.Require("master");if(kind is not ("Customer" or "Supplier"))throw new InvalidOperationException("اختر عملاء أو موردين / Choose customers or suppliers");
        if(input.Count==0||input.Count>ExcelWorkbook.MaxRows)throw new InvalidOperationException("اختر من 1 إلى 5000 صف بيانات / Select 1 to 5000 data rows");
        var accounts=Accounts();if(parent!=null&&accounts.SingleOrDefault(a=>a.Id==parent)?.Kind!=kind)throw new InvalidOperationException("اختر حسابًا رئيسيًا من نفس النوع / Choose a parent of the same account type");
        var byId=accounts.ToDictionary(a=>a.Id);var byName=new Dictionary<string,Account>();var parents=accounts.Where(a=>a.ParentId!=null).Select(a=>a.ParentId!.Value).ToHashSet();
        // An account of the chosen type takes precedence over an unclassified one with the same name; other types are someone else.
        foreach(string match in new[]{kind,"Unclassified"})foreach(DataRow r in Table("SELECT id,name,name_ar,name_en FROM accounts WHERE kind=@p0 ORDER BY id",match).Rows)foreach(string column in new[]{"name","name_ar","name_en"}){string key=ImportHeaders.NameKey(r[column].ToString()??"");if(key.Length>0)byName.TryAdd(key,byId[(long)r["id"]]);}
        var byCode=accounts.GroupBy(a=>a.Code,StringComparer.OrdinalIgnoreCase).ToDictionary(g=>g.Key,g=>g.First(),StringComparer.OrdinalIgnoreCase);
        string prefix=kind=="Customer"?"CUS-":"SUP-";long highest=byCode.Keys.Concat(input.Select(r=>r.Code)).Where(c=>c.StartsWith(prefix,StringComparison.OrdinalIgnoreCase)).Select(c=>long.TryParse(c.AsSpan(prefix.Length),NumberStyles.None,CultureInfo.InvariantCulture,out long n)&&n<1000000000?n:0).DefaultIfEmpty(0).Max();
        var names=new Dictionary<string,AccountImportInput>();var codes=new HashSet<string>(StringComparer.OrdinalIgnoreCase);var result=new List<AccountImportRow>();
        foreach(var row in input)
        {
            string name=ImportHeaders.Clean(row.Name),code=row.Code.Trim(),key=ImportHeaders.NameKey(name);
            AccountImportRow Done(string action,string message,Account? existing=null)=>new(row.Row,name,existing?.Code??code,action,message,existing?.Id);
            AccountImportRow Check()
            {
                if(row.Error.Length>0)return Done("Error",row.Error);
                if(name.Length==0||name.Length>500)return Done("Error","اسم مطلوب حتى 500 حرف / Name is required (max 500 characters)");
                if(code.Length>100)return Done("Error","الكود 100 حرف كحد أقصى / Code is limited to 100 characters");
                if(names.TryGetValue(key,out var first)&&(code.Length==0||code.Equals(first.Code.Trim(),StringComparison.OrdinalIgnoreCase)))return Done("Skip",$"مكرر في الملف، الصف {first.Row} / Repeated in the file, row {first.Row}");
                names.TryAdd(key,row);
                if(code.Length>0&&!codes.Add(code))return Done("Error","الكود مكرر في الملف لاسم آخر / Code is repeated in the file for another name");
                if(code.Length>0&&byCode.TryGetValue(code,out var owner)&&byName.GetValueOrDefault(key)?.Id!=owner.Id)return Done("Error","الكود مستخدم لحساب آخر / Code belongs to another account");
                if(byName.TryGetValue(key,out var existing))
                {
                    if(existing.Kind==kind)return Done("Skip","الاسم موجود؛ لا تغيير / Name already exists; unchanged",existing);
                    if(existing.ParentId!=null||parents.Contains(existing.Id))return Done("Skip","يوجد حساب غير مصنف ضمن مجموعة بهذا الاسم؛ غيّر نوعه من الحسابات / An unclassified account inside a group has this name; change its type in Accounts",existing);
                    return Done("Update","حساب غير مصنف موجود؛ سيُحدد نوعه فقط / Existing unclassified account; only its type will be set",existing);
                }
                if(code.Length==0)code=prefix+(++highest).ToString("D4",CultureInfo.InvariantCulture);
                return Done("New","حساب جديد / New account");
            }
            result.Add(Check());
        }
        return new(input.ToArray(),kind,parent,result);
    }
    public int CommitAccountImport(AccountImportPlan reviewed,string filename)
    {
        store.Require("master");using var tx=store.BeginTransaction();var fresh=PreviewAccountImport(reviewed.Input,reviewed.Kind,reviewed.Parent);
        if(!fresh.CanImport||!fresh.Rows.SequenceEqual(reviewed.Rows))throw new InvalidOperationException("تغيرت البيانات أو توجد أخطاء؛ أعد المعاينة / Data changed or contains errors; preview again");
        int count=0;foreach(var row in fresh.Rows.Where(r=>r.Action is "New" or "Update"))
        {
            if(row.Existing is long id)Exec("UPDATE accounts SET kind=@p0,parent_id=@p1 WHERE id=@p2",fresh.Kind,fresh.Parent,id);
            else Exec("INSERT INTO accounts(code,name,kind,parent_id) VALUES(@p0,@p1,@p2,@p3)",row.Code,row.Name,fresh.Kind,fresh.Parent);
            count++;
        }
        Audit("account-import",System.IO.Path.GetFileName(filename)+": "+count+" "+fresh.Kind+"; "+fresh.Rows.Count(r=>r.Action=="Skip")+" skipped");tx.Commit();return count;
    }
}
