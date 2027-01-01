using System.Data;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;
namespace Hisab;
public sealed partial class MainWindow
{
    AccountImportPlan? accountImportPlan;
    string accountImportFile="";
    string AccountImportField(string field)=>field=="Name"?T("اسم العميل أو المورد *","Customer or supplier name *"):T("كود الحساب (اختياري)","Account code (optional)");
    void StartAccountImport()
    {
        S.Require("master");var dialog=new OpenFileDialog{Filter="Excel workbook (*.xlsx)|*.xlsx",Title=T("اختر ملف العملاء أو الموردين","Choose customers or suppliers workbook")};if(dialog.ShowDialog(this)!=true)return;
        AccountImportMappingForm(dialog.FileName,ExcelWorkbook.Read(dialog.FileName));
    }
    void AccountImportMappingForm(string file,List<ImportSheet> sheets)
    {
        var (w,p,finish)=Dialog(T("استيراد عملاء أو موردين","Import customers or suppliers"),900,false);p.Children.Add(Text(Path.GetFileName(file),18,true));
        p.Children.Add(Text(T("يكفي عمود واحد فيه الأسماء. سترى كل صف قبل الحفظ.","One column of names is enough. You will see every row before anything is saved."),17));
        var type=new ComboBox{ItemsSource=new[]{new Choice("Customer",T("عملاء","Customers")),new Choice("Supplier",T("موردون","Suppliers"))},DisplayMemberPath="Label",SelectedValuePath="Key",SelectedIndex=0};p.Children.Add(Field(T("ما الذي في الملف؟","What is in the file?"),type));
        var accounts=UiAccounts();var parent=new ComboBox{DisplayMemberPath="Label",SelectedValuePath="Id"};
        void Parents(){parent.ItemsSource=new[]{new PositionChoice(null,T("المستوى الرئيسي","Top level"))}.Concat(accounts.Where(a=>a.Kind==(string)type.SelectedValue).Select(a=>new PositionChoice(a.Id,a.Name))).ToList();parent.SelectedIndex=0;}
        type.SelectionChanged+=(_,_)=>Parents();Parents();p.Children.Add(Field(T("أين توضع الحسابات؟","Where do the accounts go?"),parent));
        var columns=ImportColumns(p,sheets,AccountImportMapping.Fields,ImportHeaders.Accounts,AccountImportField);
        p.Children.Add(Text(T("دون كود؟ يُرقَّم الحساب تلقائيًا. الاسم الموجود أو المكرر يُتخطى.","No code? The account is numbered automatically. Names that already exist or repeat are skipped."),17));
        p.Children.Add(Btn(T("معاينة الاستيراد","Preview import"),()=>{var (sheet,header,map)=columns();var plan=A.PreviewAccountImport(AccountImportMapping.Read(sheet,header,map),(string)type.SelectedValue,(parent.SelectedItem as PositionChoice)?.Id);accountImportFile=file;accountImportPlan=plan;leaveAccountEditor=null;finish();Navigate("account-import");},true));w.ShowDialog();
    }
    void AccountImportPage()
    {
        if(accountImportPlan is not AccountImportPlan plan){Navigate("accounts");return;}
        bool customers=plan.Kind=="Customer";Heading(customers?T("معاينة استيراد العملاء","Customer import preview"):T("معاينة استيراد الموردين","Supplier import preview"),Path.GetFileName(accountImportFile));
        int Count(string action)=>plan.Rows.Count(r=>r.Action==action);
        string summary=T($"جديد: {Count("New")} · تخطي: {Count("Skip")} · أخطاء: {Count("Error")}",$"New: {Count("New")} · Skipped: {Count("Skip")} · Errors: {Count("Error")}");if(Count("Update")>0)summary+=T($" · تحديد النوع: {Count("Update")}",$" · Set type: {Count("Update")}");body.Children.Add(Text(summary,18,true));
        var skipped=new CheckBox{Content=T("إظهار المتخطى والأخطاء فقط","Show only skipped rows and errors"),IsChecked=false};body.Children.Add(skipped);
        DataTable Rows(){var table=new DataTable();table.Columns.Add("id",typeof(long));foreach(var c in new[]{"row","name","code","state","message"})table.Columns.Add(c,c=="row"?typeof(int):typeof(string));for(int i=0;i<plan.Rows.Count;i++){var r=plan.Rows[i];if(skipped.IsChecked==true&&r.Action is not ("Skip" or "Error"))continue;table.Rows.Add(i,r.Row,r.Name,r.Code,ImportAction(r.Action),ImportMessage(r.Message));}return table;}
        var grid=Grid(Rows(),("row",T("صف","Row"),.5),("name",T("الاسم","Name"),3),("code",T("الكود","Code"),1),("state",T("الإجراء","Action"),1),("message",T("التحقق","Validation"),2.4));skipped.Checked+=(_,_)=>grid.ItemsSource=Rows().DefaultView;skipped.Unchecked+=(_,_)=>grid.ItemsSource=Rows().DefaultView;
        int ready=Count("New")+Count("Update");
        var import=Btn(T("استيراد الصفوف المعتمدة","Import reviewed rows"),()=>
        {
            if(!Confirm(customers?T($"إضافة العملاء المعروضين ({ready})؟",$"Add the customers shown ({ready})?"):T($"إضافة الموردين المعروضين ({ready})؟",$"Add the suppliers shown ({ready})?")))return;
            int count;Mouse.OverrideCursor=Cursors.Wait;try{count=A.CommitAccountImport(plan,accountImportFile);}finally{Mouse.OverrideCursor=null;}
            accountImportPlan=null;lastAccountChange=null;Navigate("accounts");vm.Status=T($"تم استيراد {count} حساب.",$"Imported {count} accounts.");
        },true);import.IsEnabled=plan.CanImport;
        body.Children.Add(Actions(Btn(T("رجوع للحسابات","Back to accounts"),()=>Navigate("accounts")),Btn(T("اختيار الملف مجددًا","Reload workbook"),StartAccountImport),import));body.Children.Add(grid);
        body.Children.Add(Text(T("لم يُحفظ شيء بعد. إذا ظهرت أخطاء فصححها في الملف ثم أعد تحميله.","Nothing is saved yet. If there are errors, fix them in the workbook and reload it."),16));
    }
}
