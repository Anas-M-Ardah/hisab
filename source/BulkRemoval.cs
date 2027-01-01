using System.Data;
using System.IO;
using static Hisab.Store;
namespace Hisab;

public record KeptRecord(string Name,string Reason);
public record RemovalResult(int Done,IReadOnlyList<KeptRecord> Kept);

public sealed partial class Store
{
    const string CoreAccount="حساب أساسي يحتاجه البرنامج / Core account the app needs";
    const string UsedRecord="مستخدم في مستندات أو سجلات / Used in documents or records";
    const string HasSubAccounts="له حسابات فرعية باقية / Has sub-accounts that remain";
    // Settings that belong to one record and go with it. Every other reference is history and keeps the record.
    static readonly HashSet<(string Table,string Column)> OwnedSettings=[("reorder_rules","item"),("account_reporting","account"),("accounts","parent_id")];
    // Partner accounts that earlier versions created as core accounts; nothing in the app posts to them by itself.
    static readonly HashSet<string> RemovableCoreCodes=["3101","3102"];

    HashSet<long> ReferencedIds(string target)
    {
        var used=new HashSet<long>();
        foreach(DataRow table in Table("SELECT name FROM sqlite_master WHERE type='table'").Rows)
            foreach(DataRow key in Table($"PRAGMA foreign_key_list(\"{table["name"]}\")").Rows)
            {
                string source=(string)table["name"],column=(string)key["from"];
                if((string)key["table"]!=target||OwnedSettings.Contains((source,column)))continue;
                foreach(DataRow row in Table($"SELECT DISTINCT \"{column}\" FROM \"{source}\" WHERE \"{column}\" IS NOT NULL").Rows)used.Add((long)row[0]);
            }
        return used;
    }
    // Why a record cannot be deleted, by id. Records that are not listed can go.
    public Dictionary<long,string> ItemsInUse()
    {
        var used=ReferencedIds("items");
        // Quotations keep their lines as text, so the database does not know about these references.
        foreach(var quote in Quotes())used.UnionWith(quote.Lines.Select(line=>line.Item));
        return used.ToDictionary(id=>id,_=>UsedRecord);
    }
    public Dictionary<long,string> AccountsInUse()
    {
        var blocked=ReferencedIds("accounts").ToDictionary(id=>id,_=>UsedRecord);
        foreach(var account in Accounts().Where(a=>a.System&&!RemovableCoreCodes.Contains(a.Code)))blocked[account.Id]=CoreAccount;
        return blocked;
    }
    public RemovalResult DeleteItems(IReadOnlyCollection<long> ids)
    {
        Require("master");using var tx=BeginTransaction();var blocked=ItemsInUse();var kept=new List<KeptRecord>();int done=0;
        foreach(var item in Items().Where(i=>ids.Contains(i.Id)))
        {
            if(blocked.TryGetValue(item.Id,out var reason)){kept.Add(new(item.ToString(),reason));continue;}
            Exec("DELETE FROM reorder_rules WHERE item=@p0",item.Id);Exec("DELETE FROM items WHERE id=@p0",item.Id);Audit("item-delete",item.ToString());done++;
        }
        tx.Commit();return new(done,kept);
    }
    public RemovalResult DeleteAccounts(IReadOnlyCollection<long> ids)
    {
        Require("master");using var tx=BeginTransaction();var all=Accounts();var blocked=AccountsInUse();
        var chosen=all.Where(a=>ids.Contains(a.Id)).ToList();var going=chosen.Where(a=>!blocked.ContainsKey(a.Id)).ToDictionary(a=>a.Id);
        // A parent goes only together with everything under it.
        for(bool changed=true;changed;)
        {
            changed=false;foreach(var child in all)if(child.ParentId is long parent&&!going.ContainsKey(child.Id)&&going.Remove(parent)){blocked[parent]=HasSubAccounts;changed=true;}
        }
        foreach(long id in going.Keys)Exec("UPDATE accounts SET parent_id=NULL WHERE id=@p0",id);
        foreach(var account in going.Values){Exec("DELETE FROM account_reporting WHERE account=@p0",account.Id);Exec("DELETE FROM accounts WHERE id=@p0",account.Id);Audit("account-delete",account.ToString());}
        tx.Commit();return new(going.Count,chosen.Where(a=>!going.ContainsKey(a.Id)).Select(a=>new KeptRecord(a.ToString(),blocked[a.Id])).ToList());
    }
    // Back to a new, empty ledger. The old one is saved first and can be brought back from Backups.
    public string ResetDatabase()
    {
        Require("restore");string language=Setting("language","ar"),folder=System.IO.Path.GetDirectoryName(Path)!;
        using var blank=new Store(System.IO.Path.Combine(folder,"reset-"+Guid.NewGuid()+".db"),memoryOnly:true);blank.Set("language",language);
        string saved=SafetyBackup("before-reset-");ReplaceWith(blank,"Reset","reset",System.IO.Path.GetFileName(saved));return saved;
    }
    string SafetyBackup(string prefix)
    {
        var dir=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Path)!,"backups");Directory.CreateDirectory(dir);
        string file=System.IO.Path.Combine(dir,prefix+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+(Encrypted?".hdb":".db"));Backup(file);return file;
    }
    void ReplaceWith(Store candidate,string actor,string action,string detail)
    {
        byte[] before=EncryptedStorage.Snapshot(Db);var previousUser=User;
        try{if(Encrypted)EncryptedStorage.Load(Db,EncryptedStorage.Snapshot(candidate.Db));else candidate.Db.BackupDatabase(Db);Persist();User=new(0,actor,"Admin");Audit(action,detail);}
        catch{User=previousUser;if(Encrypted){EncryptedStorage.Load(Db,before);Persist();}throw;}
    }
}

public sealed partial class AccountingService
{
    // Posted documents are never erased: each one gets a reversing entry, exactly as when it is cancelled alone.
    public RemovalResult CancelDocuments(IReadOnlyCollection<long> ids,string reason)
    {
        store.Require("post");if(string.IsNullOrWhiteSpace(reason))throw new InvalidOperationException("اكتب سبب الإلغاء / Enter a cancellation reason");
        using var tx=store.BeginTransaction();
        // Newest first, so a sale or a return goes before the purchase or the invoice it depends on.
        var waiting=Table("SELECT id,number FROM documents WHERE reversed=0 AND kind<>'RV' ORDER BY date DESC,id DESC").Rows.Cast<DataRow>().Where(r=>ids.Contains((long)r["id"])).Select(r=>(Id:(long)r["id"],Number:(string)r["number"])).ToList();
        var problems=new Dictionary<long,string>();int done=0;
        // A cancellation can free another one that was refused earlier, so go round until nothing changes.
        for(int before=-1;before!=done&&waiting.Count>0;)
        {
            before=done;
            foreach(var document in waiting.ToList())
            {
                try{Reverse(document.Id,reason);waiting.Remove(document);done++;}
                catch(InvalidOperationException ex){problems[document.Id]=ex.Message;}
            }
        }
        tx.Commit();return new(done,waiting.Select(d=>new KeptRecord(d.Number,problems[d.Id])).ToList());
    }
}
