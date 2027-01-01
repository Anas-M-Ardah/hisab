using System.ComponentModel;
using System.Data;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
namespace Hisab;

public sealed partial class MainWindow
{
    bool CanEditRecords=>S.User.Role is "Admin" or "Accountant";
    sealed class BulkRow(long id,string name,string detail,bool free=true):INotifyPropertyChanged
    {
        bool chosen;
        public long Id=>id;public string Name=>name;public string Detail=>detail;public bool Free=>free;
        public bool Chosen{get=>chosen;set{if(chosen==value||!free)return;chosen=value;PropertyChanged?.Invoke(this,new(nameof(Chosen)));}}
        public event PropertyChangedEventHandler? PropertyChanged;
    }
    Button BulkItemsButton()
    {
        var button=Danger(Btn(T("حذف أصناف…","Delete items…"),()=>
        {
            var used=S.ItemsInUse();
            BulkForm(T("حذف أصناف","Delete items"),T("حدد الأصناف الخاطئة ثم احذفها. الصنف المستخدم في مستند يبقى حتى لا يتغير السجل.","Tick the wrong items, then delete them. An item used in a document stays, so your records do not change."),
                UiItems().Select(i=>new BulkRow(i.Id,i.Name,i.Code+(used.TryGetValue(i.Id,out var why)?" · "+OneLanguage(why):""),!used.ContainsKey(i.Id))),
                T("حذف المحدد","Delete selected"),T("حذف نهائي للأصناف المحددة","Permanently delete the selected items"),T("حُذف","Deleted"),(ids,_)=>S.DeleteItems(ids),"items");
        }));
        button.IsEnabled=CanEditRecords;return button;
    }
    Button BulkAccountsButton(Func<bool> leave)
    {
        var button=Danger(Btn(T("حذف حسابات…","Delete accounts…"),()=>
        {
            if(!leave())return;var used=S.AccountsInUse();
            BulkForm(T("حذف حسابات","Delete accounts"),T("حدد الحسابات الخاطئة ثم احذفها. الحساب الأساسي أو المستخدم يبقى، والحساب الرئيسي يُحذف مع كل فروعه فقط.","Tick the wrong accounts, then delete them. Core and used accounts stay, and a parent goes only together with all its sub-accounts."),
                UiAccounts().Select(a=>new BulkRow(a.Id,a.Name,a.Code+" · "+AccountKind(a.Kind)+(used.TryGetValue(a.Id,out var why)?" · "+OneLanguage(why):""),!used.ContainsKey(a.Id))),
                T("حذف المحدد","Delete selected"),T("حذف نهائي للحسابات المحددة","Permanently delete the selected accounts"),T("حُذف","Deleted"),(ids,_)=>{var result=S.DeleteAccounts(ids);lastAccountChange=null;selectedAccountId=null;leaveAccountEditor=null;return result;},"accounts");
        }));
        button.IsEnabled=CanEditRecords;return button;
    }
    Button BulkCancelButton()
    {
        var button=Danger(Btn(T("إلغاء عدة مستندات…","Cancel several…"),()=>
            BulkForm(T("إلغاء عدة مستندات","Cancel several documents"),T("حدد المستندات الخاطئة واكتب السبب. تبقى في السجل كمستندات ملغاة، ويعود أثرها على الأرصدة والمخزون.","Tick the wrong documents and enter a reason. They stay in history as cancelled, and their effect on balances and stock is undone."),
                DocumentTable("",int.MaxValue).Rows.Cast<DataRow>().Where(r=>(long)r["reversed"]==0&&(string)r["kind"]!="RV").Select(r=>new BulkRow((long)r["id"],r["number"]+" · "+r["type"],string.Join(" · ",new[]{r["date"],r["party"],r["amount"]+" JOD"}.Select(part=>part.ToString()).Where(part=>part!="")))),
                T("إلغاء المحدد","Cancel selected"),T("إلغاء المستندات المحددة","Cancel the selected documents"),T("أُلغي","Cancelled"),(ids,reason)=>A.CancelDocuments(ids,reason),"invoices",true)));
        button.IsEnabled=CanEditRecords;return button;
    }
    // Messages from the ledger come as "Arabic / English"; a list has room for one of them.
    string OneLanguage(string message){var parts=message.Split(" / ");return parts.Length==2?parts[vm.Arabic?0:1]:message;}
    void BulkForm(string title,string intro,IEnumerable<BulkRow> source,string action,string question,string done,Func<List<long>,string,RemovalResult> run,string route,bool askReason=false)
    {
        // Records that can go come first, so "select all" is easy to check.
        var rows=source.OrderByDescending(row=>row.Free).ToList();var (w,p,finish)=Dialog(title,820,false);
        p.Children.Add(Text(intro,18));var reason=Input();if(askReason)p.Children.Add(Field(T("سبب الإلغاء","Cancellation reason"),reason));
        var search=Input();search.Name="BulkSearch";p.Children.Add(Field(T("بحث","Search"),search));
        var all=new CheckBox{Name="BulkSelectAll",Content=T("تحديد كل الظاهر","Select all shown"),Margin=new(0,0,24,0),VerticalAlignment=VerticalAlignment.Center};var count=Text("",16);count.Foreground=muted;count.Margin=new(0);count.VerticalAlignment=VerticalAlignment.Center;
        var line=new WrapPanel{Margin=new(0,0,0,8)};line.Children.Add(all);line.Children.Add(count);p.Children.Add(line);
        var list=new ListBox{Name="BulkList",MaxHeight=340,MinHeight=160,Margin=new(0,0,0,12),ItemTemplate=BulkTemplate(),HorizontalContentAlignment=HorizontalAlignment.Stretch};System.Windows.Automation.AutomationProperties.SetName(list,title);
        ScrollViewer.SetHorizontalScrollBarVisibility(list,ScrollBarVisibility.Disabled);VirtualizingPanel.SetIsVirtualizing(list,true);VirtualizingPanel.SetScrollUnit(list,ScrollUnit.Pixel);
        // The tick box is the control; the row around it only passes its click on.
        var row=new Style(typeof(ListBoxItem),(Style)FindResource(typeof(ListBoxItem)));row.Setters.Add(new Setter(UIElement.FocusableProperty,false));row.Setters.Add(new EventSetter(UIElement.PreviewMouseLeftButtonUpEvent,new MouseButtonEventHandler((s,e)=>{if(Ancestor<CheckBox>(e.OriginalSource as DependencyObject)==null&&((ListBoxItem)s).DataContext is BulkRow item){item.Chosen=!item.Chosen;e.Handled=true;}})));list.ItemContainerStyle=row;
        p.Children.Add(list);List<BulkRow> shown=[];bool setting=false;Button? submit=null;
        void Count()
        {
            int chosen=rows.Count(r=>r.Chosen),free=shown.Count(r=>r.Free),ticked=shown.Count(r=>r.Chosen);count.Text=T($"المحدد: {chosen} من {rows.Count}",$"Selected: {chosen} of {rows.Count}");
            setting=true;all.IsEnabled=free>0;all.IsChecked=free>0&&ticked==free?true:ticked>0?null:false;setting=false;if(submit!=null)submit.IsEnabled=chosen>0;
        }
        void Filter(){string text=search.Text.Trim();shown=rows.Where(r=>(r.Name+" "+r.Detail).Contains(text,StringComparison.OrdinalIgnoreCase)).ToList();list.ItemsSource=shown;Count();}
        bool many=false;foreach(var item in rows)item.PropertyChanged+=(_,_)=>{if(!many)Count();};
        void ToggleAll(object s,RoutedEventArgs e){if(setting)return;bool select=shown.Any(r=>r.Free&&!r.Chosen);many=true;foreach(var item in shown)item.Chosen=select;many=false;Count();}
        // Checked and Unchecked, not Click, so a screen reader can use the box too.
        all.Checked+=ToggleAll;all.Unchecked+=ToggleAll;search.TextChanged+=(_,_)=>Filter();
        submit=Btn(action,()=>
        {
            var chosen=rows.Where(r=>r.Chosen).ToList();if(askReason&&string.IsNullOrWhiteSpace(reason.Text))throw new InvalidOperationException(T("اكتب سبب الإلغاء","Enter a cancellation reason"));
            string names=string.Join("\n",chosen.Take(8).Select(r=>r.Name))+(chosen.Count>8?T($"\nو{chosen.Count-8} غيرها",$"\nand {chosen.Count-8} more"):"");
            if(!Confirm(question+T($" ({chosen.Count})؟",$" ({chosen.Count})?")+"\n\n"+names))return;
            RemovalResult result;Mouse.OverrideCursor=Cursors.Wait;try{result=run(chosen.Select(r=>r.Id).ToList(),reason.Text);}finally{Mouse.OverrideCursor=null;}
            finish();Navigate(route);string summary=done+": "+result.Done+(result.Kept.Count>0?T(" · بقي: "," · Kept: ")+result.Kept.Count:"");vm.Status=summary;if(result.Kept.Count>0)KeptRecords(title,summary,result.Kept);
        },true);
        p.Children.Add(submit);Filter();w.ShowDialog();
    }
    DataTemplate BulkTemplate()
    {
        var words=new FrameworkElementFactory(typeof(StackPanel));
        foreach(var (path,size,brush) in new[]{("Name","Type.Body","Brush.Text"),("Detail","Type.Label","Brush.Secondary")}){var text=new FrameworkElementFactory(typeof(TextBlock));text.SetBinding(TextBlock.TextProperty,new Binding(path));text.SetResourceReference(TextBlock.FontSizeProperty,size);text.SetResourceReference(TextBlock.ForegroundProperty,brush);text.SetValue(TextBlock.TextWrappingProperty,TextWrapping.Wrap);words.AppendChild(text);}
        var check=new FrameworkElementFactory(typeof(CheckBox));check.SetBinding(ToggleButton.IsCheckedProperty,new Binding("Chosen"){Mode=BindingMode.TwoWay});check.SetBinding(UIElement.IsEnabledProperty,new Binding("Free"));check.SetBinding(System.Windows.Automation.AutomationProperties.NameProperty,new Binding("Name"));check.AppendChild(words);
        return new DataTemplate{VisualTree=check};
    }
    void KeptRecords(string title,string summary,IReadOnlyList<KeptRecord> kept)
    {
        var (w,p,_)=Dialog(title,760,false);p.Children.Add(Text(summary,22,true));p.Children.Add(Text(T("هذه السجلات بقيت كما هي:","These records were left as they are:"),18));
        foreach(var record in kept.Take(100)){p.Children.Add(Text(record.Name,18));var why=Text(OneLanguage(record.Reason),16);why.Foreground=muted;why.Margin=new(0,-6,0,12);p.Children.Add(why);}
        if(kept.Count>100)p.Children.Add(Text(T($"و{kept.Count-100} غيرها",$"and {kept.Count-100} more"),16));
        p.Children.Add(Btn(T("إغلاق","Close"),w.Close));w.ShowDialog();
    }
    void ResetSettings()
    {
        var panel=Section(T("إعادة ضبط قاعدة البيانات","Reset database"));
        panel.Children.Add(Text(T("يمسح كل الحسابات والأصناف والمستندات والإعدادات والمستخدمين ويبدأ دفترًا فارغًا. تُحفظ نسخة أمان من الدفتر الحالي أولًا.","Erases all accounts, items, documents, settings and users, and starts an empty ledger. A safety copy of the current ledger is saved first."),18));
        panel.Children.Add(Danger(Btn(T("إعادة ضبط قاعدة البيانات…","Reset database…"),ResetForm)));body.Children.Add(Card(panel));
    }
    void ResetForm()
    {
        S.Require("restore");string word=T("مسح","RESET");bool reset=false;string saved="";var (w,p,finish)=Dialog(T("إعادة ضبط قاعدة البيانات","Reset database"),700,false);
        p.Children.Add(Text(T("سيُمسح كل ما في هذا الدفتر ويعود البرنامج كأنه جديد. يمكنك الرجوع من «النسخ الاحتياطي» باستعادة ملف نسخة الأمان الذي يبدأ اسمه بـ before-reset.","Everything in this ledger will be erased and the app starts as new. To go back, open Backups and restore the safety copy whose name starts with before-reset."),18));
        var typed=Input();typed.Name="ResetWord";p.Children.Add(Field(T($"للتأكيد اكتب: {word}",$"To confirm, type: {word}"),typed));
        var go=Btn(T("مسح كل البيانات","Erase all data"),()=>{saved=S.ResetDatabase();reset=true;finish();},true);go.IsEnabled=false;typed.TextChanged+=(_,_)=>go.IsEnabled=typed.Text.Trim().Equals(word,StringComparison.OrdinalIgnoreCase);p.Children.Add(go);w.ShowDialog();
        if(!reset)return;
        lastAccountChange=null;selectedAccountId=null;leaveAccountEditor=null;collapsedAccountGroups.Clear();
        if(!SessionGate.Enter(S,this)){Close();return;}
        vm.Route="home";BuildShell();vm.Status=T("دفتر جديد فارغ. نسخة الأمان: ","New empty ledger. Safety copy: ")+System.IO.Path.GetFileName(saved);
    }
}
