using System.IO;
namespace Hisab;
public static class BulkRemovalTests
{
    public static void Run(string directory,List<string> results)
    {
        void Check(bool ok,string name){if(!ok)throw new Exception(name);results.Add("PASS "+name);}
        void Reject(Action action,string name){try{action();}catch(InvalidOperationException){results.Add("PASS "+name);return;}throw new Exception("Did not reject: "+name);}
        long Number(Store s,string sql)=>Convert.ToInt64(s.Scalar(sql));
        bool Sound(Store s)=>s.Table("PRAGMA foreign_key_check").Rows.Count==0&&Number(s,"SELECT count(*) FROM (SELECT doc FROM entries GROUP BY doc HAVING sum(debit)!=sum(credit))")==0;
        string folder=Path.Combine(directory,"bulk");Directory.CreateDirectory(folder);var day=DateTime.Today.AddDays(-5);
        using(var s=new Store(Path.Combine(folder,"bulk.db")))
        {
            var a=new AccountingService(s);var names=s.Accounts().Where(x=>x.Kind=="Unclassified").ToList();
            s.SaveAccount(names[0].Id,names[0].Code,names[0].Name,"Customer");s.SaveAccount(names[1].Id,names[1].Code,names[1].Name,"Supplier");s.SaveAccount(names[2].Id,names[2].Code,names[2].Name,"Customer");long customer=names[0].Id,supplier=names[1].Id,quoted=names[2].Id;
            var items=s.Items();long sold=items[0].Id,offered=items[1].Id,ruled=items[2].Id;
            long purchase=a.Invoice(false,day,supplier,null,0,0,false,"Wrong purchase",[new(sold,"Goods",5,10,0)]);long sale=a.Invoice(true,day.AddDays(1),customer,null,0,0,false,"Wrong sale",[new(sold,"Goods",2,20,0)]);
            a.SaveQuote(null,0,quoted,DateTime.Today,DateTime.Today.AddDays(5),0,false,"",[new(offered,"Offer",1,5,0)]);
            s.Exec("INSERT INTO reorder_rules(item,location,minimum,target) VALUES(@p0,1,1,2)",ruled);

            var removed=s.DeleteItems(s.Items().Select(i=>i.Id).ToList());
            Check(removed.Done==items.Count-2&&removed.Kept.Count==2&&s.Items().Select(i=>i.Id).Order().SequenceEqual(new[]{sold,offered}.Order()),"Deleting all items keeps only those in documents and quotations");
            Check(Number(s,"SELECT count(*) FROM reorder_rules")==0&&Number(s,"SELECT count(*) FROM audit WHERE action='item-delete'")==removed.Done,"Deleted items take their reorder rule and leave an audit line");
            Check(s.Quotes().Single().Lines.Single().Item==offered&&Sound(s),"Quotation still opens after bulk item deletion");

            s.SaveAccount(null,"BULK-P","Parent","Expense");long parent=s.AccountId("BULK-P");s.SaveAccount(null,"BULK-C","Child","Expense",parent);long child=s.AccountId("BULK-C");
            var half=s.DeleteAccounts([parent]);Check(half.Done==0&&half.Kept.Count==1&&s.Accounts().Any(x=>x.Id==parent),"Parent account stays while a sub-account remains");
            Check(s.DeleteAccounts([parent,child]).Done==2&&s.Accounts().All(x=>x.Code is not ("BULK-P" or "BULK-C")),"Parent and sub-accounts are deleted together");
            s.Exec("INSERT INTO accounts(code,name,kind,system) VALUES('3102','Old partner','Equity',1)");
            int core=s.Accounts().Count(x=>x.System&&x.Code is not ("3101" or "3102"));s.DeleteAccounts(s.Accounts().Select(x=>x.Id).ToList());var left=s.Accounts();
            Check(left.Count(x=>x.System)==core&&left.Where(x=>!x.System).Select(x=>x.Id).Order().SequenceEqual(new[]{customer,supplier,quoted}.Order())&&Sound(s),"Deleting all accounts keeps core accounts and those in use");

            Reject(()=>a.CancelDocuments([purchase,sale]," "),"Bulk cancellation requires a reason");
            var cancelled=a.CancelDocuments([purchase,sale],"Entered by mistake");
            Check(cancelled.Done==2&&cancelled.Kept.Count==0&&s.Items().Single(i=>i.Id==sold).Qty==0&&s.Balance(customer)==0&&s.Balance(supplier)==0&&Sound(s),"Bulk cancellation undoes a purchase and the sale that used it");
            Check(Number(s,"SELECT count(*) FROM documents WHERE id IN ("+purchase+","+sale+") AND reversed=1")==2,"Cancelled documents stay in history");
            Check(a.CancelDocuments([purchase,sale],"Again").Done==0,"Cancelled documents are not cancelled twice");
            long first=a.Invoice(false,day,supplier,null,0,0,false,"Stock",[new(sold,"Goods",5,10,0)]);a.Invoice(true,day.AddDays(1),customer,null,0,0,false,"Valid sale",[new(sold,"Goods",2,20,0)]);long voucher=a.Voucher(true,DateTime.Today,customer,s.AccountId("1101"),1,"Wrong receipt");
            var mixed=a.CancelDocuments([first,voucher],"Mistake");Check(mixed.Done==1&&mixed.Kept.Count==1&&s.Items().Single(i=>i.Id==sold).Qty==3000&&Sound(s),"A refused cancellation is reported and leaves the others done");
        }
        string path=Path.Combine(folder,"reset.hdb");Store.SampleNames=false;
        try
        {
            string saved;using(var s=new Store(path,true))
            {
                Check(s.Items().Count==0&&s.Accounts().All(x=>x.System),"A new ledger has no names but the core accounts");
                s.EnablePersonalMode();s.Set("language","en");s.Set("company","Old company");s.SaveItem(null,"OLD","Old item",true,1);s.SaveAccount(null,"OLD-C","Old customer","Customer");
                new AccountingService(s).Voucher(true,DateTime.Today,s.AccountId("OLD-C"),s.AccountId("1101"),10,"Old receipt");
                s.SaveUser("reader","12345678","Accountant");s.SaveUser("boss","12345678","Admin");s.Login("reader","12345678");Reject(()=>s.ResetDatabase(),"Accountant cannot reset the database");s.Login("boss","12345678");
                saved=s.ResetDatabase();
                Check(s.Items().Count==0&&s.Accounts().All(x=>x.System)&&Number(s,"SELECT count(*) FROM documents")==0&&Number(s,"SELECT count(*) FROM users")==0,"Reset empties the ledger and its users");
                Check(s.Setting("company")!="Old company"&&s.Setting("language")=="en"&&!s.PersonalMode,"Reset clears company details and keeps the language");
            }
            using(var s=new Store(path,true))
            {
                Check(Number(s,"SELECT count(*) FROM documents")==0&&s.Items().Count==0,"Reset is still empty after reopening");
                s.Restore(saved);Check(s.Items().Single().Code=="OLD"&&Number(s,"SELECT count(*) FROM documents")==1,"Safety copy brings the old ledger back");
            }
        }
        finally{Store.SampleNames=true;}
    }
}
