using System.IO;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Threading;
namespace Hisab;
public sealed partial class MainWindow
{
    void BulkPreviewChecks(string path,string language)
    {
        bool ok=true;string step="";void Need(bool condition,string name){if(condition||!ok)return;ok=false;step=name;}
        void Toggle(CheckBox box)=>((IToggleProvider)new CheckBoxAutomationPeer(box).GetPattern(PatternInterface.Toggle)).Toggle();
        // Runs while the dialog is open, before the preview captures and closes it.
        void During(Action<Window> check,Action open){bool ran=false;Dispatcher.BeginInvoke(()=>{ran=true;check(OwnedWindows.Cast<Window>().Last());},DispatcherPriority.ContextIdle);open();Need(ran,"dialog did not open");}
        void Picks(Window window)
        {
            var all=Descendants<CheckBox>(window).Single(box=>box.Name=="BulkSelectAll");var list=Descendants<ListBox>(window).Single();var search=Descendants<TextBox>(window).Single(box=>box.Name=="BulkSearch");var rows=list.Items.Cast<BulkRow>().ToList();
            var submit=Descendants<Button>(window).Single(button=>IsStyled(button,"PrimaryButton"));Need(!submit.IsEnabled,"nothing selected should disable the command");
            Toggle(all);Need(rows.All(row=>row.Chosen==row.Free)&&submit.IsEnabled,"select all");Toggle(all);Need(rows.All(row=>!row.Chosen),"clear all");
            search.Text=rows[0].Detail.Split(" · ")[0];int shown=list.Items.Count;Toggle(all);Need(shown<rows.Count&&rows.Count(row=>row.Chosen)==list.Items.Cast<BulkRow>().Count(row=>row.Free),"select all follows the search");search.Text="";Need(all.IsChecked==null,"part of the list selected");
            window.UpdateLayout();
        }
        int items=S.Items().Count,accounts=S.Accounts().Count;long documents=Convert.ToInt64(S.Scalar("SELECT count(*) FROM documents"));
        Navigate("items");During(Picks,()=>PreviewDialog("bulk-items",()=>BulkItemsButton().Command.Execute(null)));
        Navigate("accounts");During(Picks,()=>PreviewDialog("bulk-accounts",()=>BulkAccountsButton(()=>true).Command.Execute(null)));
        Navigate("invoices");During(window=>{},()=>PreviewDialog("bulk-documents",()=>BulkCancelButton().Command.Execute(null)));
        PreviewDialog("bulk-kept",()=>KeptRecords(T("حذف أصناف","Delete items"),T("حُذف: 3 · بقي: 1","Deleted: 3 · Kept: 1"),[new("Sample item 1 · ITM-001","مستخدم في مستندات أو سجلات / Used in documents or records")]));
        Navigate("settings");Dispatcher.Invoke(()=>{},DispatcherPriority.ContextIdle);contentViewport.ScrollToEnd();Dispatcher.Invoke(()=>{},DispatcherPriority.ContextIdle);UpdateLayout();Capture(this,Path.Combine(path,language+"-settings-reset.png"));
        During(window=>
        {
            var word=Descendants<TextBox>(window).Single(box=>box.Name=="ResetWord");var go=Descendants<Button>(window).Single(button=>IsStyled(button,"PrimaryButton"));Need(!go.IsEnabled,"reset needs the word");word.Text="x";Need(!go.IsEnabled,"wrong word");word.Text=T("مسح","RESET");Need(go.IsEnabled,"right word");
        },()=>PreviewDialog("reset",ResetForm));
        Need(items==S.Items().Count&&accounts==S.Accounts().Count&&documents==Convert.ToInt64(S.Scalar("SELECT count(*) FROM documents")),"preview changed data");
        File.AppendAllText(Path.Combine(path,"ui-checks.txt"),language+": bulk selection and reset="+(ok?"True":step)+Environment.NewLine);if(!ok)throw new InvalidOperationException("Bulk preview failed: "+step);
    }
}
