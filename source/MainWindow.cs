using System.Collections.ObjectModel;
using System.Data;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace Hisab;
public sealed partial class MainWindow : Window
{
    readonly MainViewModel vm;
    Store S=>vm.Store;
    AccountingService A=>vm.Accounting;
    string T(string ar,string en)=>vm.T(ar,en);
    readonly Brush ink,muted,accent;
    StackPanel body=null!;
    DockPanel shell=null!;
    readonly Dictionary<string,Button> navigation=[];
    string? previewDirectory;
    string? previewCaptureName;
    int previewDialog;
    public MainWindow(MainViewModel model)
    {
        vm=model; DataContext=vm; Title="Hisab · حساب"; Width=Math.Min(1320,SystemParameters.WorkArea.Width-24); Height=Math.Min(880,SystemParameters.WorkArea.Height-24); MinWidth=640; MinHeight=480; WindowStartupLocation=WindowStartupLocation.CenterScreen;
        Icon=BitmapFrame.Create(new Uri("pack://application:,,,/Hisab;component/Assets/Hisab.ico",UriKind.Absolute));
        UseLayoutRounding=true;SnapsToDevicePixels=true;
        Resources=UiTheme.Create(); FontFamily=(FontFamily)Resources["Font.Ui"]; ink=UiTheme.Brush(Resources,"Brush.Text"); muted=UiTheme.Brush(Resources,"Brush.Secondary"); accent=UiTheme.Brush(Resources,"Brush.Primary"); Background=UiTheme.Brush(Resources,"Brush.Window"); Foreground=ink;
        NumberSubstitution.SetSubstitution(this,NumberSubstitutionMethod.European);BuildShell();
        SizeChanged+=(s,e)=>ApplyResponsiveLayout();
        PreviewKeyDown+=(s,e)=>{if(e.Key==Key.F1){Help();e.Handled=true;} if(Keyboard.Modifiers==ModifierKeys.Control&&e.Key==Key.N){InvoiceForm(true);e.Handled=true;} if(Keyboard.Modifiers==ModifierKeys.Control&&e.Key==Key.B){Backup();e.Handled=true;}};
        Closing+=(s,e)=>{if(leaveAccountEditor!=null&&!leaveAccountEditor()){e.Cancel=true;return;} try{ var dir=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(S.Path)!,"backups");Directory.CreateDirectory(dir);S.Backup(System.IO.Path.Combine(dir,"automatic-"+DateTime.Now.ToString("yyyyMMdd")+(S.Encrypted?".hdb":".db")));}catch(Exception ex){File.AppendAllText(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(S.Path)!,"errors.log"),ex+Environment.NewLine);} };
    }
    // Callers still ask for the sizes they always did; each one lands on the nearest step of the type scale.
    TextBlock Text(string text,double size=0,bool bold=false)
    {
        string step=size switch{>=28=>"Title",>=23=>"Heading",>=20=>bold?"Section":"Body",16 or 17=>"Label",_=>"Body"};
        var block=new TextBlock{FontSize=TypeSize(step),FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,TextWrapping=TextWrapping.Wrap,Margin=bold&&size is >=21 and <28?new(0,8,0,6):new(0,0,0,8)};Ledger.SetText(block,text);return block;
    }
    Button Btn(string label,Action action,bool primary=false)
    {
        var b=new Button {Content=label,Command=new RelayCommand(()=>Guard(action)),HorizontalAlignment=HorizontalAlignment.Left};
        System.Windows.Automation.AutomationProperties.SetName(b,label);
        if(primary)b.Style=ButtonStyle("PrimaryButton"); return b;
    }
    readonly Dictionary<Window,TextBlock> formErrors=[];
    void Guard(Action action)
    {
        var active=OwnedWindows.Cast<Window>().LastOrDefault(w=>w.IsActive);
        if(active!=null&&formErrors.TryGetValue(active,out var oldError))oldError.Visibility=Visibility.Collapsed;
        try {action();} catch(Exception ex) {
            File.AppendAllText(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(S.Path)!,"errors.log"),DateTime.Now+" "+ex+Environment.NewLine);
            var msg=ex is InvalidOperationException||ex is OverflowException?ex.Message:T("تعذر حفظ العملية. تحقق من عدم تكرار الكود ومن صحة البيانات.","Could not save. Check for duplicate codes and invalid values.");
            if(active!=null&&active.IsVisible&&formErrors.TryGetValue(active,out var error)){error.Text=msg;error.Visibility=Visibility.Visible;}
            else MessageBox.Show(this,msg,T("تحقق من البيانات","Check the information"),MessageBoxButton.OK,MessageBoxImage.Information);
        }
    }
    void BuildShell(){vm.RefreshPreferences();BuildModernShell();}
    public void Navigate(string route)
    {
        if(leaveAccountEditor!=null&&!leaveAccountEditor())return;leaveAccountEditor=null;
        if(pageActionFooter!=null){workspaceHost.Children.Remove(pageActionFooter);pageActionFooter=null;}vm.Route=route;dataWorkspace=null;workspaceTable=null;workspaceFooter=null;body=new StackPanel{Margin=new(24,12,24,20)};contentViewport.Content=body;workspaceViewport.Children.Clear();workspaceViewport.Children.Add(contentViewport);
        homeTop=null;ShowCurrent(route);
        switch(route){case "home":Home();break;case "tools":ToolsPage();break;case "opening-balances":OpeningBalancesPage();break;case "invoices":Documents();break;case "quotes":QuotesPage();break;case "receipt":VoucherForm(true);break;case "payment":VoucherForm(false);break;case "journal":JournalForm();break;case "accounts":AccountsPage();break;case "organize-accounts":HierarchyAccountsPage(true);break;case "items":ItemsPage();break;case "inventory":InventoryPage();break;case "reservations":ReservationsPage();break;case "warranties":WarrantiesPage();break;case "item-history":ItemHistoryPage();break;case "excel-import":ItemImportPage();break;case "purchasing":PurchasingPage();break;case "reports":Reports();break;case "cheques":ChequesPage();break;case "periods":PeriodsPage();break;case "users":UsersPage();break;case "backup":BackupsPage();break;case "settings":Settings();break;}
        ArrangeDataWorkspace(route);if(route=="settings")ArrangeSettingsFooter();
        if(route is "receipt" or "payment" or "journal") {vm.Route="home";Navigate("home");}
    }
    void Heading(string title,string subtitle){var head=Text(title,28,true);head.Margin=new(0);body.Children.Add(head);var t=Text(subtitle,18);t.Foreground=muted;t.Margin=new(0,0,0,10);body.Children.Add(t);}
    Border Card(UIElement content)
    {
        // A heading that opens a card already has the card padding above it.
        if(content is Panel panel&&panel.Children.Count>0&&panel.Children[0] is TextBlock first&&first.Margin.Top==8)first.Margin=new(0,0,0,8);
        return CardChrome(content);
    }
    Border CardChrome(UIElement content)=>new(){Background=UiTheme.Brush(Resources,"Brush.Surface"),CornerRadius=(CornerRadius)Resources["Radius"],BorderBrush=UiTheme.Brush(Resources,"Brush.Divider"),BorderThickness=new(1),Padding=new(20,16,20,12),Margin=new(0,0,0,16),Child=content};
    WrapPanel Actions(params Button[] buttons){var p=new WrapPanel{Margin=new(0,0,0,4)};foreach(var b in buttons){b.Margin=new(0,0,8,8);p.Children.Add(b);}return p;}
    DataGrid Grid(DataTable table,params(string Field,string Label,double Width)[] columns)
    {
        var grid=new DataGrid{ItemsSource=table.DefaultView,MaxHeight=520,FontSize=TypeSize("Table"),MinColumnWidth=48,RowHeight=double.NaN,MinRowHeight=(double)Resources["Row.Height"],ColumnHeaderHeight=double.NaN,Margin=new(0,0,0,16)};double unit=grid.FontSize,small=TypeSize("Label");bool ruled=false;
        grid.Sorting+=(s,e)=>{string path=e.Column.SortMemberPath;if(path.EndsWith("_numeric")&&grid.ItemsSource is DataView view&&!view.Table!.Columns.Contains(path)){string field=path[..^8];view.Table.Columns.Add(path,typeof(decimal));foreach(DataRow row in view.Table.Rows)if(decimal.TryParse(row[field]?.ToString(),NumberStyles.Number,CultureInfo.InvariantCulture,out var value))row[path]=value;}};
        foreach(var c in columns) {
            string sort=c.Field;bool figure=FigureFields.Contains(c.Field),code=CodeFields.Contains(c.Field);
            if(c.Field is "balance" or "own" or "amount" or "price" or "qty" or "reserved" or "available" or "incoming" or "outgoing" or "amount_text" or "total" or "onorder" or "suggested")
            {
                sort=c.Field+"_numeric";if(!table.Columns.Contains(sort)){table.Columns.Add(sort,typeof(decimal));foreach(DataRow row in table.Rows)if(decimal.TryParse(row[c.Field]?.ToString(),NumberStyles.Number,CultureInfo.InvariantCulture,out var value))row[sort]=value;}
            }
            var style=new Style(typeof(TextBlock));style.Setters.Add(new Setter(TextBlock.TextTrimmingProperty,TextTrimming.CharacterEllipsis));style.Setters.Add(new Setter(TextBlock.ToolTipProperty,new Binding("["+c.Field+"]")));style.Setters.Add(new Setter(TextBlock.MarginProperty,new DynamicResourceExtension("Table.Cell")));style.Setters.Add(new Setter(TextBlock.VerticalAlignmentProperty,VerticalAlignment.Center));
            // A long name takes a second line; it is never cut.
            if(!figure)style.Setters.Add(new Setter(TextBlock.TextWrappingProperty,TextWrapping.Wrap));
            if(figure){style.Setters.Add(new Setter(TextBlock.FlowDirectionProperty,FlowDirection.LeftToRight));style.Setters.Add(new Setter(TextBlock.TextAlignmentProperty,TextAlignment.Right));style.Setters.Add(new Setter(Typography.NumeralAlignmentProperty,FontNumeralAlignment.Tabular));if(c.Field is "balance" or "amount" or "qty" or "amount_text" or "total")style.Setters.Add(new Setter(TextBlock.FontWeightProperty,FontWeights.Medium));}
            if(code){style.Setters.Add(new Setter(TextBlock.FlowDirectionProperty,FlowDirection.LeftToRight));style.Setters.Add(new Setter(TextBlock.TextAlignmentProperty,vm.Arabic?TextAlignment.Right:TextAlignment.Left));}
            var header=new Style(typeof(System.Windows.Controls.Primitives.DataGridColumnHeader),(Style)FindResource(typeof(System.Windows.Controls.Primitives.DataGridColumnHeader)));header.Setters.Add(new Setter(Control.FontSizeProperty,TableText()));if(figure)header.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty,FigureEdge));
            if(c.Field is "code" or "own"||DateFields.Contains(c.Field)){
                style.Setters.Add(new Setter(TextBlock.ForegroundProperty,muted));var selected=new DataTrigger{Binding=new Binding(nameof(DataGridRow.IsSelected)){RelativeSource=new RelativeSource(RelativeSourceMode.FindAncestor,typeof(DataGridRow),1)},Value=true};selected.Setters.Add(new Setter(TextBlock.ForegroundProperty,UiTheme.Brush(Resources,"Brush.SelectionText")));style.Triggers.Add(selected);
            }
            if(StatusFields.Contains(c.Field)){grid.Columns.Add(TableBadgeColumn(c.Field,c.Label,c.Width,header));continue;}
            DataGridTextColumn column=figure||code?new DataGridTextColumn():new LedgerTextColumn();column.Header=c.Label;column.HeaderStyle=header;column.Binding=new Binding("["+c.Field+"]");column.SortMemberPath=sort;column.ElementStyle=style;column.Width=new DataGridLength(c.Width,DataGridLengthUnitType.Star);
            column.MinWidth=Math.Max(HeaderWord(c.Label,small),c.Field switch{"number"=>unit*9.5,"code"=>unit*6,"party" or "name" or "customer" or "party_name"=>unit*10,"type"=>unit*7,"amount" or "balance" or "own" or "amount_text" or "total"=>unit*7,_=>DateFields.Contains(c.Field)?unit*7.8:0});
            if(figure&&!ruled){ruled=true;RuleBefore(column);}grid.Columns.Add(column);
        }
        FitColumns(grid);return grid;
    }
    void Home()=>ModernHome();
    string Kind(string kind)=>kind switch{"OC"=>T("ذمة عميل افتتاحية","Opening receivable"),"OS"=>T("ذمة مورد افتتاحية","Opening payable"),"GR"=>T("استلام بضاعة","Goods receipt"),"GU"=>T("إرجاع غير مفوتر","Unbilled goods return"),"IA"=>T("تسوية جرد","Stock count adjustment"),"IT"=>T("تحويل مخزون","Stock transfer"),"WX"=>T("استبدال ضمان","Warranty replacement"),"SN"=>T("تسجيل تسلسلي","Serial registration"),"LC"=>T("تكاليف شراء","Landed cost"),"SI"=>T("فاتورة مبيعات","Sales invoice"),"PI"=>T("فاتورة مشتريات","Purchase invoice"),"RC"=>T("سند قبض","Receipt"),"PV"=>T("سند صرف","Payment"),"JV"=>T("سند قيد","Journal"),"OB"=>T("مخزون افتتاحي","Opening stock"),"RV"=>T("قيد إلغاء","Reversal"),"SR"=>T("مرتجع مبيعات","Sales return"),"PR"=>T("مرتجع مشتريات","Purchase return"),"CR"=>T("شيك وارد","Incoming cheque"),"CP"=>T("شيك صادر","Outgoing cheque"),"CC"=>T("تسوية شيك","Cheque clearing"),"CL"=>T("إقفال مالي","Year closing"),"OT"=>T("تحويل طلبية للمخزون","Order transfer to stock"),"VA"=>T("تعديل تكلفة","Cost adjustment"),_=>kind};
    string AccountKind(string kind)=>kind switch{"OC"=>T("ذمة عميل افتتاحية","Opening receivable"),"OS"=>T("ذمة مورد افتتاحية","Opening payable"),"Customer"=>T("عميل","Customer"),"Supplier"=>T("مورد","Supplier"),"Cash"=>T("صندوق / بنك","Cash / bank"),"Asset"=>T("أصول","Asset"),"Liability"=>T("التزامات","Liability"),"Equity"=>T("حقوق ملكية","Equity"),"Income"=>T("إيرادات","Income"),"Expense"=>T("مصروفات","Expense"),_=>T("يحتاج تصنيف","Needs classification")};
    DataTable DocumentTable(string search,int limit=500)
    {
        var t=S.Table("SELECT d.id,d.number,d.kind,d.date,coalesce(a.name,'') party,d.total,d.reversed FROM documents d LEFT JOIN accounts a ON a.id=d.party WHERE d.number LIKE @p0 ESCAPE '\\' OR coalesce(a.name,'') LIKE @p0 ESCAPE '\\' OR d.note LIKE @p0 ESCAPE '\\' ORDER BY d.id DESC LIMIT @p1","%"+search.Replace("\\","\\\\").Replace("%","\\%").Replace("_","\\_")+"%",limit);
        t.Columns.Add("amount");t.Columns.Add("type");t.Columns.Add("state");foreach(DataRow r in t.Rows){r["amount"]=Store.Money((long)r["total"]);r["type"]=Kind((string)r["kind"]);r["state"]=(long)r["reversed"]==1?T("ملغى","Cancelled"):T("محفوظ","Posted");}return t;
    }
    DataGrid DocumentGrid(DataTable t)=>Grid(t,("number",T("الرقم","Number"),1.2),("date",T("التاريخ","Date"),1.1),("type",T("النوع","Type"),1.5),("party",T("الحساب","Account"),2),("amount",T("الإجمالي JOD","Total JOD"),1.2),("state",T("الحالة","Status"),1));
    long Selected(DataGrid grid)=>grid.SelectedItem is DataRowView r?(long)r["id"]:throw new InvalidOperationException(T("اختر سطرًا أولًا","Select a row first"));
    void OpenSelected(DataGrid grid)=>ShowDocument(Selected(grid));
    void Documents()
    {
        Heading(T("الفواتير والمستندات","Invoices & documents"),T("ابحث برقم المستند أو اسم الحساب، ثم افتحه أو اطبعه.","Search by document number or account name, then open or print it."));
        var search=Input();body.Children.Add(SearchActions(T("بحث برقم المستند أو الحساب","Search document number or account"),search,Btn(T("+ فاتورة مبيعات","+ Sales invoice"),()=>InvoiceForm(true),true),Btn(T("+ فاتورة مشتريات","+ Purchase invoice"),()=>InvoiceForm(false))));
        var grid=DocumentGrid(DocumentTable(""));grid.Tag=500;body.Children.Add(grid);search.TextChanged+=(s,e)=>grid.ItemsSource=DocumentTable(search.Text).DefaultView;
        grid.MouseDoubleClick+=(s,e)=>Guard(()=>OpenSelected(grid));
        body.Children.Add(Actions(Btn(T("تعديل المستند","Amend document"),()=>{long id=Selected(grid);var d=S.Table("SELECT kind FROM documents WHERE id=@p0",id).Rows[0];if(d["kind"].ToString() is "SI" or "PI")InvoiceForm(d["kind"].ToString()=="SI",id);else AmendOtherDocument(id);}),Btn(T("مرتجع","Return"),()=>ReturnForm(Selected(grid))),Btn(T("توزيع الدفعات","Payment allocations"),()=>Settlements(Selected(grid))),Btn(T("المرفقات","Attachments"),()=>Attachments(Selected(grid))),Btn(T("وصف باللغتين","Bilingual descriptions"),()=>DocumentTranslations(Selected(grid)))));
        body.Children.Add(Actions(Btn(T("فتح / طباعة","Open / print"),()=>OpenSelected(grid)),Danger(Btn(T("إلغاء المستند المحدد","Cancel selected document"),()=>{
            long id=Selected(grid); var (w,p,finish)=Dialog(T("إلغاء مستند","Cancel document"),620);p.Children.Add(Text(T("يبقى المستند في السجل، ويُحفظ قيد معاكس. لا يمكن حذف التاريخ المحاسبي.","The document stays in history and a reversing entry is posted."),18));var reason=new TextBox();p.Children.Add(Field(T("سبب الإلغاء","Cancellation reason"),reason));p.Children.Add(Btn(T("مراجعة الإلغاء","Review cancellation"),()=>{if(Confirm(T("هل تريد إلغاء هذا المستند؟","Cancel this document?")+"\n"+reason.Text)){long reversal=A.Reverse(id,reason.Text);finish();Navigate("invoices");ShowDocument(reversal);}},true));w.ShowDialog();
        }))));
    }
    FrameworkElement Field(string name,FrameworkElement control)
    {
        var p=new FieldRow{Unit=TypeSize("Body"),LineHeight=(double)Resources["Control.Height"],Margin=new(0,0,0,12)};var label=Text(name,16);label.FontWeight=FontWeights.Medium;label.Margin=new(0);p.Children.Add(label);p.Children.Add(control is ComboBox box && box.ItemsSource is IEnumerable<Account> ? AccountPicker(box) : control);System.Windows.Automation.AutomationProperties.SetName(control,name);System.Windows.Automation.AutomationProperties.SetLabeledBy(control,label);return p;
    }
    TextBox Input(string value="",bool numeric=false)=>new(){Text=value,FlowDirection=numeric?FlowDirection.LeftToRight:FlowDirection,HorizontalContentAlignment=!numeric?HorizontalAlignment.Stretch:vm.Arabic?HorizontalAlignment.Right:HorizontalAlignment.Left};
    ComboBox Choose<TItem>(IEnumerable<TItem> values)=>new(){ItemsSource=values.ToList(),IsEditable=false,IsTextSearchEnabled=true};
    DatePicker Date()=>new(){SelectedDate=DateTime.Today,DisplayDateEnd=DateTime.Today,SelectedDateFormat=DatePickerFormat.Short};
    DateTime GetDate(DatePicker date)=>date.SelectedDate??throw new InvalidOperationException(T("اختر التاريخ","Choose a date"));
    Account GetAccount(ComboBox box)=>box.SelectedItem as Account??throw new InvalidOperationException(T("اختر الحساب","Choose an account"));
    Item GetItem(ComboBox box)=>box.SelectedItem as Item??throw new InvalidOperationException(T("اختر الصنف","Choose an item"));
    (Window Window,StackPanel Panel,Action Finish) Dialog(string title,double width=850,bool draft=true)
    {
        var w=new Window{Owner=this,Title=title,Width=width,Height=760,MaxHeight=SystemParameters.WorkArea.Height-35,MinHeight=400,WindowStartupLocation=WindowStartupLocation.CenterOwner,FlowDirection=FlowDirection,FontSize=FontSize,FontFamily=FontFamily,Foreground=ink,Background=Background,Resources=Resources};
        NumberSubstitution.SetSubstitution(w,NumberSubstitutionMethod.European);var p=new StackPanel{Margin=new(24,16,24,16)};p.Children.Add(Text(title,28,true));w.Content=new ScrollViewer{Content=p,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};((ScrollViewer)w.Content).Resources[typeof(System.Windows.Controls.Primitives.ScrollBar)]=FindResource("FormScrollBar");bool done=false,dirty=false;
        p.AddHandler(TextBox.TextChangedEvent,new TextChangedEventHandler((s,e)=>dirty=true));p.AddHandler(SelectorSelectionChanged(),new SelectionChangedEventHandler((s,e)=>dirty=true));
        w.Closing+=(s,e)=>{if(draft&&dirty&&!done&&!Confirm(T("توجد بيانات لم تحفظ. هل تريد إغلاق الشاشة؟","You have unsaved information. Close this screen?")))e.Cancel=true;};
        w.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape){w.Close();e.Handled=true;}};
        void Finish(){done=true;w.Close();}
        w.Loaded+=(s,e)=>ArrangeDialog(w,p,title);
        if(previewDirectory!=null)w.Loaded+=(s,e)=>w.Dispatcher.BeginInvoke(()=>{w.Dispatcher.Invoke(()=>{},System.Windows.Threading.DispatcherPriority.ContextIdle);w.UpdateLayout();Capture(w,System.IO.Path.Combine(previewDirectory,(vm.Arabic?"ar":"en")+"-"+(previewCaptureName??("dialog-"+(++previewDialog)))+".png"));Finish();},System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        return(w,p,Finish);
    }
    // Details, lists and finished records: nothing is waiting to be saved, so their last button closes instead of cancelling.
    static void Reading(Window window)=>window.Tag="reading";
    (Window Window,StackPanel Panel,Action Finish) ReadingDialog(string title,double width){var dialog=Dialog(title,width,false);Reading(dialog.Window);return dialog;}
    static RoutedEvent SelectorSelectionChanged()=>System.Windows.Controls.Primitives.Selector.SelectionChangedEvent;
    bool Confirm(string text)=>MessageBox.Show(this,text,T("مراجعة قبل الحفظ","Review before saving"),MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes;
    void Saved(long id,Action finish){finish();vm.Status=T("تم الحفظ بنجاح. يمكنك فتح المستند وطباعته.","Saved successfully. Open the document to print it.");Navigate("home");ShowDocument(id);}
    public void VoucherForm(bool receipt)
    {
        var (w,p,finish)=Dialog(T(receipt?"سند قبض":"سند صرف",receipt?"Receive money":"Pay money"));
        var other=QuietLine(Btn(T("توزيع المبلغ على عدة حسابات…","Split amount across accounts…"),()=>{finish();SplitVoucherForm(receipt);}));p.Children.Add(other);
        if(receipt){var cheques=Quiet(Btn(T("قبض بشيكات متعددة…","Receive multiple cheques…"),()=>{w.Close();if(!w.IsVisible)ChequeReceiptForm();}));other.Children.Add(cheques);}
        p.Children.Add(Text(T("1. أدخل البيانات   2. راجع المبلغ   3. احفظ","1. Enter details   2. Review the amount   3. Save"),18));
        var date=Date();var party=Choose(UiAccounts().Where(a=>a.Kind!="Unclassified"));var cash=Choose(UiAccounts().Where(a=>a.Kind=="Cash"));cash.SelectedIndex=0;var amount=Input("",true);var note=Input();
        p.Children.Add(Field(T("التاريخ","Date"),date));p.Children.Add(Field(T(receipt?"المقبوض من / الحساب":"المصروف إلى / الحساب",receipt?"Received from / account":"Paid to / account"),party));p.Children.Add(Field(T(receipt?"أين استلمت المبلغ؟":"من أين دفعت المبلغ؟",receipt?"Where did you receive it?":"Where did you pay from?"),cash));p.Children.Add(Field(T("المبلغ بالدينار الأردني","Amount in Jordanian dinars"),amount));p.Children.Add(Field(T("البيان","Description"),note));
        var allocation=new ComboBox();void RefreshAllocations(){allocation.ItemsSource=new[]{new PositionChoice(null,T("دفعة على الحساب دون توزيع","Unallocated payment on account"))}.Concat(party.SelectedItem is Account a?A.Positions(DateTime.Today,a.Id,receipt?"SI":"PI").Where(i=>i.Outstanding>0).Select(i=>new PositionChoice(i.Invoice,i.Number+" · "+Store.Money(i.Outstanding)+" JOD")):Enumerable.Empty<PositionChoice>()).ToList();allocation.SelectedIndex=0;}party.SelectionChanged+=(s,e)=>RefreshAllocations();RefreshAllocations();p.Children.Add(Field(T("تخصيص لفاتورة (اختياري)","Allocate to invoice (optional)"),allocation));
        p.Children.Add(Btn(T("مراجعة وحفظ","Review & save"),()=>{var a=GetAccount(party);var c=GetAccount(cash);var value=Store.Parse(amount.Text);if(Confirm($"{w.Title}\n{a.Name}\n{Store.Money(Store.M(value))} JOD\n{c.Name}\n{GetDate(date):yyyy-MM-dd}"))Saved(SaveVoucherForm(receipt,GetDate(date),a.Id,c.Id,value,note.Text,(allocation.SelectedItem as PositionChoice)?.Id),finish);},true));w.ShowDialog();
    }
    public void InvoiceForm(bool sale,long? invoiceToEdit=null,bool quotation=false,long? quoteId=null,long? reservationId=null)
    {
        if(!quotation&&quoteId!=null)reservationId??=S.ActiveQuoteReservation(quoteId.Value);
        Reservation? reservation=reservationId==null?null:S.GetReservation(reservationId.Value);
        if(reservation?.Quote!=null)quoteId??=reservation.Quote;
        Quote? quote=quoteId==null?null:S.GetQuote(quoteId.Value);
        var (w,p,finish)=Dialog(quotation?T("عرض سعر","Quotation"):invoiceToEdit==null?T(sale?"فاتورة مبيعات جديدة":"فاتورة مشتريات جديدة",sale?"New sales invoice":"New purchase invoice"):T("تعديل الفاتورة","Amend invoice")+" · "+S.Scalar("SELECT number FROM documents WHERE id=@p0",invoiceToEdit),1080);
        var date=Date();var party=Choose(UiAccounts().Where(a=>a.Kind==(sale?"Customer":"Supplier")));var cash=Choose(UiAccounts().Where(a=>a.Kind=="Cash"));cash.SelectedIndex=0;
        if((quote!=null&&!quotation)||reservation!=null)party.IsEnabled=false;
        var headerRow=FormColumns();headerRow.Children.Add(Field(T("التاريخ","Date"),date));var partyField=Field(T(sale?"العميل":"المورد",sale?"Customer":"Supplier"),party);headerRow.Children.Add(partyField);p.Children.Add(headerRow);
        if(party.Items.Count==0)p.Children.Add(Text(T("صنّف حسابًا كعميل أو مورد من دليل الحسابات أولًا.","First classify an account as a customer or supplier in Accounts."),18));
        var lines=new ObservableCollection<InvoiceLine>();var list=new DataGrid{ItemsSource=lines,Height=190,MinHeight=150,FontSize=17};
        foreach(var col in new[]{("Description",T("الوصف","Description"),4.0),("Qty",T("الكمية","Qty"),1.0),("Price",T("السعر","Price"),1.1),("Discount",T("الخصم","Discount"),1.0)})list.Columns.Add(new DataGridTextColumn{Header=col.Item2,Binding=new Binding(col.Item1),Width=new DataGridLength(col.Item3,DataGridLengthUnitType.Star)});
        list.Columns.Add(new DataGridTextColumn{Header=T("إجمالي السطر","Line total"),Binding=new Binding("."){Converter=new LineTotalConverter()},SortMemberPath="LineTotal",Width=new DataGridLength(1.2,DataGridLengthUnitType.Star)});SortByLineTotal(list);
        var item=Choose(UiItems());var qty=Input("1",true);var price=Input("0",true);var discount=Input("0",true);var description=Input();description.AcceptsReturn=true;description.TextWrapping=TextWrapping.Wrap;description.MinHeight=70;
        if(quote!=null&&!quotation){item.IsEnabled=false;foreach(var field in new[]{qty,price,discount,description})field.IsReadOnly=true;}
        item.SelectionChanged+=(s,e)=>{if(item.SelectedItem is Item selected)description.Text=selected.Name;};
        var add=new StackPanel();add.Children.Add(Text(T("أضف الأصناف","Add items"),22,true));add.Children.Add(Field(T("الصنف","Item"),item));add.Children.Add(Field(T("الوصف على الفاتورة","Description printed on invoice"),description));
        BarcodeInput(add,item);var lineLocation=LocationPicker(quotation?new StackPanel():add);var lineSerials=SerialInput(add);var serialField=add.Children[add.Children.Count-1];void SerialVisibility(){serialField.Visibility=!quotation&&item.SelectedItem is Item selectedItem&&S.IsSerialized(selectedItem.Id)?Visibility.Visible:Visibility.Collapsed;}item.SelectionChanged+=(s,e)=>SerialVisibility();SerialVisibility();
        if(sale&&!quotation){var stockInfo=Text("",17);add.Children.Add(stockInfo);void Availability(){if(item.SelectedItem is Item selected&&selected.Stock){long loc=PickLocation(lineLocation);stockInfo.Text=T("فعلي / محجوز / متاح: ","On hand / reserved / available: ")+Store.D(S.LocationQuantity(selected.Id,loc))+" / "+Store.D(S.ReservedQuantity(selected.Id,loc))+" / "+Store.D(S.AvailableQuantity(selected.Id,loc));if(reservation!=null)stockInfo.Text+=T(" · من حجزك: "," · Your hold: ")+reservation.Lines.Where(l=>l.Item==selected.Id&&l.Location==loc).Sum(l=>l.Quantity);}else stockInfo.Text="";}item.SelectionChanged+=(_,_)=>Availability();lineLocation.SelectionChanged+=(_,_)=>Availability();Availability();}
        var row=new System.Windows.Controls.Primitives.UniformGrid{Columns=3};foreach(var pair in new[]{(T("الكمية","Quantity"),qty),(T("سعر الوحدة JOD","Unit price JOD"),price),(T("خصم السطر JOD","Line discount JOD"),discount)}){var field=Field(pair.Item1,pair.Item2);field.Margin=new(0,0,12,10);row.Children.Add(field);}add.Children.Add(row);
        var vat=Input(S.Setting("vat","16"),true);var inclusive=new CheckBox{Content=T("الأسعار تشمل الضريبة","Prices include tax"),VerticalAlignment=VerticalAlignment.Bottom,Margin=new(0,0,0,12)};var total=Text("",24,true);
        if(quote!=null&&!quotation){vat.IsReadOnly=true;inclusive.IsEnabled=false;}
        void Refresh(){var t=AccountingService.Calculate(lines,Store.Parse(vat.Text),inclusive.IsChecked==true);total.Text=T($"الصافي {Store.Money(t.Net)}  +  الضريبة {Store.Money(t.Tax)}  =  الإجمالي {Store.Money(t.Total)} JOD",$"Net {Store.Money(t.Net)}  +  Tax {Store.Money(t.Tax)}  =  Total {Store.Money(t.Total)} JOD");}
        Border? editorCard=null;InvoiceLine? editing=null;
        add.Children.Add(Btn(T("اعتماد السطر","Apply line"),()=>{var i=GetItem(item);var l=new InvoiceLine(i.Id,description.Text,Store.Parse(qty.Text),Store.Parse(price.Text),Store.Parse(discount.Text),PickLocation(lineLocation),lineSerials.Text);AccountingService.Calculate([l],Store.Parse(vat.Text),inclusive.IsChecked==true);if(editing!=null&&lines.Contains(editing))lines[lines.IndexOf(editing)]=l;else lines.Add(l);editing=null;Refresh();editorCard!.Visibility=Visibility.Collapsed;}));
        editorCard=Card(add);editorCard.Background=Background;editorCard.Margin=new(0,0,0,8);editorCard.Visibility=Visibility.Collapsed;var addLine=Btn(T("+ إضافة صنف","+ Add item"),()=>{if(quote!=null&&!quotation)throw new InvalidOperationException(T("عدّل أصناف عرض السعر أولًا.","Edit the quotation first to change its items."));editing=null;qty.Text="1";discount.Text="0";lineSerials.Clear();editorCard.Visibility=Visibility.Visible;});StyleEditorGrid(list,5);p.Children.Add(editorCard);
        p.Children.Add(CommandStrip(addLine,Btn(T("تعديل السطر المحدد","Edit selected line"),()=>{if(list.SelectedItem is not InvoiceLine l)throw new InvalidOperationException(T("اختر سطرًا أولًا","Select a line first"));editing=l;item.SelectedItem=item.Items.Cast<Item>().FirstOrDefault(i=>i.Id==l.Item)??throw new InvalidOperationException(T("هذا الصنف لم يعد متاحًا. أزل السطر وأضفه من جديد.","This item is no longer available. Remove the line and add it again."));description.Text=l.Description;qty.Text=l.Qty.ToString(CultureInfo.InvariantCulture);price.Text=l.Price.ToString(CultureInfo.InvariantCulture);discount.Text=l.Discount.ToString(CultureInfo.InvariantCulture);lineLocation.SelectedItem=lineLocation.Items.Cast<StockLocation>().FirstOrDefault(x=>x.Id==l.Location);lineSerials.Text=l.Serials;editorCard.Visibility=Visibility.Visible;}),Danger(Btn(T("إزالة السطر المحدد","Remove selected line"),()=>{if(quote!=null&&!quotation)throw new InvalidOperationException(T("عدّل أصناف عرض السعر أولًا.","Edit the quotation first to change its items."));if(list.SelectedItem is InvoiceLine l){lines.Remove(l);Refresh();}}))));p.Children.Add(list);var terms=FormColumns();p.Children.Add(terms);
        vat.TextChanged+=(s,e)=>{try{Refresh();}catch{total.Text=T("تحقق من نسبة الضريبة","Check the tax rate");}};inclusive.Checked+=(s,e)=>Guard(Refresh);inclusive.Unchecked+=(s,e)=>Guard(Refresh);
        terms.Children.Add(Field(T("نسبة الضريبة %","Tax rate %"),vat));terms.Children.Add(inclusive);
        var paid=Input("0",true);var note=Input();var amendmentReason=Input();var due=new DatePicker{SelectedDate=DateTime.Today.AddDays(int.Parse(S.Setting("due_days","30")))};if(!quotation){terms.Children.Add(Field(T("المدفوع الآن JOD (0 للآجل)","Paid now JOD (0 for credit)"),paid));p.Children.Add(Field(T("الصندوق / البنك للمدفوع الآن","Cash / bank for amount paid now"),cash));}p.Children.Add(Field(T("ملاحظات","Notes"),note));
        terms.Children.Add(Field(quotation?T("صالح حتى","Valid until"):T("تاريخ الاستحقاق","Due date"),due));if(invoiceToEdit!=null)p.Children.Add(Field(T("سبب التعديل","Amendment reason"),amendmentReason));
        p.Children.Add(Text(T("شروط الدفع والضمان وبيانات الشركة تؤخذ من الإعدادات وتُحفظ مع الفاتورة.","Payment terms, warranty and company details come from Settings and are saved with this invoice."),17));
        var footer=new LedgerFooter(new LedgerTotals(total),[]);footer.Add(Btn(quotation?T("حفظ عرض السعر","Save quotation"):T("مراجعة الفاتورة وحفظها","Review & save invoice"),()=>{Refresh();var a=GetAccount(party);decimal paidAmount=Store.Parse(paid.Text);var tt=AccountingService.Calculate(lines,Store.Parse(vat.Text),inclusive.IsChecked==true);var review=InvoiceReview(w.Title,a.Name,GetDate(date),lines.ToList(),tt,paidAmount,Store.Parse(vat.Text),inclusive.IsChecked==true,note.Text);if(quotation){long saved=A.SaveQuote(quoteId,quote?.Revision??0,a.Id,GetDate(date),GetDate(due),Store.Parse(vat.Text),inclusive.IsChecked==true,note.Text,lines.ToList());finish();Navigate("quotes");ShowQuote(saved);}
            else if(Review(review))Saved(reservation!=null?A.FulfillReservation(reservation.Id,GetDate(date),a.Id,paidAmount>0?GetAccount(cash).Id:null,paidAmount,Store.Parse(vat.Text),inclusive.IsChecked==true,note.Text,lines.ToList(),GetDate(due)):quote!=null?A.ConvertQuote(quote.Id,quote.Revision,GetDate(date),a.Id,paidAmount>0?GetAccount(cash).Id:null,paidAmount,Store.Parse(vat.Text),inclusive.IsChecked==true,note.Text,lines.ToList(),GetDate(due)):SaveInvoiceForm(invoiceToEdit,sale,GetDate(date),a.Id,paidAmount>0?GetAccount(cash).Id:null,paidAmount,Store.Parse(vat.Text),inclusive.IsChecked==true,note.Text,lines.ToList(),GetDate(due),amendmentReason.Text),finish);},true));
        var invoiceScroll=(ScrollViewer)w.Content;w.Content=null;var layout=new DockPanel();DockPanel.SetDock(footer,Dock.Bottom);layout.Children.Add(footer);layout.Children.Add(invoiceScroll);w.Content=layout;
        if(invoiceToEdit!=null){var existing=S.Table("SELECT * FROM documents WHERE id=@p0",invoiceToEdit).Rows[0];date.SelectedDate=DateTime.Parse((string)existing["date"]);party.SelectedItem=party.Items.Cast<Account>().Single(a=>a.Id==(long)existing["party"]);if(existing["cash"]!=DBNull.Value)cash.SelectedItem=cash.Items.Cast<Account>().Single(a=>a.Id==(long)existing["cash"]);paid.Text=Store.D((long)existing["paid"]).ToString(CultureInfo.InvariantCulture);vat.Text=(string)existing["vat"];inclusive.IsChecked=(long)existing["inclusive"]==1;note.Text=(string)existing["note"];due.SelectedDate=DateTime.Parse((string)existing["due_date"]);foreach(DataRow line in S.Table("SELECT * FROM invoice_lines WHERE doc=@p0 ORDER BY id",invoiceToEdit).Rows)lines.Add(new((long)line["item"],(string)line["description"],Store.D((long)line["qty"]),Store.D((long)line["price"]),Store.D((long)line["discount"]),(long)line["location"],string.Join("\n",S.Table("SELECT u.number FROM serial_events e JOIN serial_units u ON u.id=e.unit WHERE e.line=@p0 ORDER BY e.id",line["id"]).Rows.Cast<DataRow>().Select(r=>(string)r[0]))));}
        if(quote!=null){party.SelectedItem=party.Items.Cast<Account>().FirstOrDefault(a=>a.Id==quote.Customer);vat.Text=quote.Vat.ToString(CultureInfo.InvariantCulture);inclusive.IsChecked=quote.Inclusive;note.Text=quote.Note;foreach(var line in quote.Lines)lines.Add(line);if(quotation){date.SelectedDate=quote.Date;due.SelectedDate=quote.Expires;}else p.Children.Insert(1,Text(T("تحويل ","Converting ")+quote.Number+T(". راجع الموقع والأرقام التسلسلية قبل الحفظ.",". Review location and serial numbers before saving."),17));}
        if(reservation!=null){party.SelectedItem=party.Items.Cast<Account>().FirstOrDefault(a=>a.Id==reservation.Customer);p.Children.Insert(1,Text(reservation.Number+T(": بيع كامل الحجز، مع تحديد الأسعار وأرقام الأجهزة المتبقية.",": fulfill the complete hold; review prices and supply any remaining serial numbers."),17));
            if(quote==null)foreach(var held in reservation.Lines)lines.Add(new(held.Item,S.LocalName("items",held.Item,vm.Arabic),held.Quantity,0,0,held.Location,held.Serials));
            else{var queues=reservation.Lines.ToDictionary(l=>l.Item,l=>new Queue<string>(AccountingService.SerialList(l.Serials)));for(int index=0;index<lines.Count;index++){var line=lines[index];var held=reservation.Lines.FirstOrDefault(l=>l.Item==line.Item);if(held==null)continue;var fixedSerials=new List<string>();while(queues[line.Item].Count>0&&fixedSerials.Count<line.Qty)fixedSerials.Add(queues[line.Item].Dequeue());lines[index]=line with {Location=held.Location,Serials=string.Join("\n",fixedSerials)};}}
        }
        if(quotation)p.Children.Insert(1,Text(T("عرض سعر فقط. لا يحجز المخزون ولا يرحّل قيودًا.","Quotation only. No stock reservation or accounting entries."),17));
        Refresh();w.ShowDialog();
    }
    public void JournalForm(long? journalToEdit=null)
    {
        var (w,p,finish)=Dialog(T("سند قيد جديد","New journal entry"),1000);var date=Date();var note=Input();var head=FormColumns();p.Children.Add(head);head.Children.Add(Field(T("التاريخ","Date"),date));head.Children.Add(Field(T("البيان / سبب القيد","Description / reason"),note));
        var amendmentReason=Input();if(journalToEdit!=null)p.Children.Add(Field(T("سبب التعديل","Amendment reason"),amendmentReason));var lines=new ObservableCollection<JournalRow>();var account=Choose(UiAccounts().Where(a=>a.Kind!="Unclassified"));var debit=Input("0",true);var credit=Input("0",true);var lineNote=Input();var entry=new StackPanel();var entryFields=FormColumns();entry.Children.Add(Field(T("الحساب","Account"),account));entryFields.Children.Add(Field(T("مدين JOD","Debit JOD"),debit));entryFields.Children.Add(Field(T("دائن JOD","Credit JOD"),credit));entry.Children.Add(entryFields);entry.Children.Add(Field(T("بيان السطر","Line description"),lineNote));var entryCard=CardChrome(entry);entryCard.Background=Background;entryCard.Margin=new(0,0,0,8);p.Children.Add(entryCard);
        var grid=new DataGrid{ItemsSource=lines,Height=220};foreach(var c in new[]{("Name",T("الحساب","Account"),3.0),("Description",T("البيان","Description"),3.0),("DebitText",T("مدين","Debit"),1.0),("CreditText",T("دائن","Credit"),1.0)})grid.Columns.Add(new DataGridTextColumn{Header=c.Item2,Binding=new Binding(c.Item1),SortMemberPath=c.Item1.Replace("Text",""),Width=new DataGridLength(c.Item3,DataGridLengthUnitType.Star)});
        var summary=Text("",22,true);void Refresh(){summary.Text=T("مجموع المدين: ","Total debit: ")+Store.Money(lines.Sum(l=>l.Debit))+T("  |  مجموع الدائن: ","  |  Total credit: ")+Store.Money(lines.Sum(l=>l.Credit))+(lines.Count>0&&lines.Sum(l=>l.Debit)!=lines.Sum(l=>l.Credit)?T("  |  الفرق: ","  |  Difference: ")+Store.Money(Math.Abs(lines.Sum(l=>l.Debit)-lines.Sum(l=>l.Credit))):"");}
        entry.Children.Add(Btn(T("إضافة حساب للقيد","Add account to journal"),()=>{var a=GetAccount(account);long d=Store.M(Store.Parse(debit.Text)),c=Store.M(Store.Parse(credit.Text));if(d<0||c<0||(d>0)==(c>0))throw new InvalidOperationException(T("أدخل مبلغًا موجبًا في المدين أو الدائن فقط","Enter a positive amount in debit or credit only"));lines.Add(new(a.Id,a.Name,d,c,lineNote.Text));Refresh();}));StyleEditorGrid(grid,4);p.Children.Add(CommandStrip(Danger(Btn(T("إزالة السطر المحدد","Remove selected line"),()=>{if(grid.SelectedItem is JournalRow l)lines.Remove(l);Refresh();}))));p.Children.Add(grid);p.Children.Add(new LedgerTotals(summary));
        p.Children.Add(Btn(T("مراجعة وحفظ القيد","Review & save journal"),()=>{if(lines.Count<2||lines.Sum(l=>l.Debit)!=lines.Sum(l=>l.Credit))throw new InvalidOperationException(T("مجموع المدين يجب أن يساوي مجموع الدائن","Total debit must equal total credit"));if(Confirm(summary.Text+"\n"+string.Join("\n",lines.Select(l=>$"{l.Name}: {l.DebitText} / {l.CreditText}"))))Saved(journalToEdit==null?A.Manual(GetDate(date),note.Text,lines.Select(l=>new EntryLine(l.Account,l.Debit,l.Credit,l.Description)).ToList()):A.AmendSimple(journalToEdit.Value,GetDate(date),null,null,0,note.Text,lines.Select(l=>new EntryLine(l.Account,l.Debit,l.Credit,l.Description)).ToList(),amendmentReason.Text),finish);},true));if(journalToEdit!=null){var original=S.Table("SELECT * FROM documents WHERE id=@p0",journalToEdit).Rows[0];date.SelectedDate=DateTime.Parse((string)original["date"]);note.Text=(string)original["note"];foreach(DataRow line in S.Table("SELECT * FROM entries WHERE doc=@p0",journalToEdit).Rows)lines.Add(new((long)line["account"],S.LocalName("accounts",(long)line["account"],vm.Arabic),(long)line["debit"],(long)line["credit"],(string)line["description"]));Refresh();}w.ShowDialog();
    }
    public record JournalRow(long Account,string Name,long Debit,long Credit,string Description=""){public string DebitText=>Store.Money(Debit);public string CreditText=>Store.Money(Credit);}
    void AccountsPage()=>HierarchyAccountsPage();
    void AccountForm(Account? a,long? defaultParent=null,string returnRoute="accounts")
    {
        var all=UiAccounts();var byId=all.ToDictionary(x=>x.Id);
        string Path(long id){var names=new List<string>();for(long? next=id;next!=null&&byId.ContainsKey(next.Value);next=byId[next.Value].ParentId)names.Add(byId[next.Value].Name);names.Reverse();return string.Join(" / ",names);}
        var under=defaultParent==null?null:byId.GetValueOrDefault(defaultParent.Value);
        var (w,p,finish)=Dialog(a!=null?T("تعديل الحساب","Edit account"):under!=null?T("حساب فرعي جديد","New sub-account"):T("حساب جديد","New account"),700);
        var name=Input(a?.Name??"");var code=Input(a?.Code??"");var kinds=new[]{"Unclassified","Customer","Supplier","Cash","Asset","Liability","Equity","Income","Expense"};
        var type=new ComboBox{ItemsSource=kinds.Select(k=>new Choice(k,AccountKind(k))).ToList(),DisplayMemberPath="Label",SelectedValuePath="Key",SelectedValue=a?.Kind??under?.Kind??"Unclassified",IsEnabled=under==null||a!=null};
        var parent=new ComboBox{DisplayMemberPath="Label",SelectedValuePath="Id"};var excluded=a==null?new List<long>():S.AccountFamily(a.Id);
        void Parents(){string kind=type.SelectedValue?.ToString()??"Unclassified";parent.ItemsSource=new[]{new PositionChoice(null,T("المستوى الرئيسي","Top level")+": "+AccountKind(kind))}.Concat(all.Where(x=>!excluded.Contains(x.Id)&&x.Kind==kind).Select(x=>new PositionChoice(x.Id,Path(x.Id)))).ToList();parent.SelectedValue=a?.ParentId??defaultParent;if(parent.SelectedIndex<0)parent.SelectedIndex=0;}
        type.SelectionChanged+=(s,e)=>Parents();Parents();
        p.Children.Add(Field(T("اسم الحساب","Account name"),name));p.Children.Add(Field(T("نوع الحساب","Account type"),type));p.Children.Add(Field(T("أين يوضع الحساب؟","Where does it go?"),parent));p.Children.Add(Field(T("كود الحساب","Account code"),code));
        p.Children.Add(Text(T("مثال: المصروفات ← المياه، المواصلات. يجب أن يكون الأب والفروع من نفس النوع.","Example: Expenses → Water, Transportation. Parent and children must share the same type."),18));
        p.Children.Add(Btn(T("حفظ الحساب","Save account"),()=>{S.SaveAccount(a?.Id,code.Text,name.Text,type.SelectedValue?.ToString()??"Unclassified",(parent.SelectedItem as PositionChoice)?.Id);finish();Navigate(returnRoute);},true));w.ShowDialog();
    }
    public record Choice(string Key,string Label);
    void ItemsPage()
    {
        Heading(T("الأصناف والمخزون","Items & stock"),T("الكميات تبدأ بصفر. اختر مخزنيًا أو خدمة لكل صنف.","Quantities start at zero. Choose stock item or service for each item."));
        var search=Input();body.Children.Add(SearchActions(T("بحث بالاسم أو الكود","Search name or code"),search,Btn(T("+ صنف جديد","+ New item"),()=>ItemForm(null),true),Btn(T("تحويل طلبية إلى المخزون","Transfer order to stock"),OrderTransferForm),Btn(T("استيراد Excel","Import Excel"),StartItemImport),Btn(T("قالب Excel","Excel template"),SaveItemImportTemplate)));
        DataTable Rows(){var t=new DataTable();foreach(var c in new[]{"id","code","name","type","incoming","outgoing","qty"})t.Columns.Add(c,c=="id"?typeof(long):typeof(string));var flows=S.StockFlows();foreach(var i in UiItems().Where(i=>(i.Name+i.Code).Contains(search.Text,StringComparison.OrdinalIgnoreCase))){var f=flows.GetValueOrDefault(i.Id);t.Rows.Add(i.Id,i.Code,i.Name,i.Stock?T("مخزني","Stock"):T("خدمة","Service"),i.Stock?Store.D(f.In).ToString("0.###"):"-",i.Stock?Store.D(f.Out).ToString("0.###"):"-",i.Stock?Store.D(i.Qty).ToString("0.###"):"-");}return t;}
        var grid=Grid(Rows(),("code",T("الكود","Code"),1),("name",T("الصنف","Item"),3),("type",T("النوع","Type"),1),("incoming",T("الوارد","In"),1),("outgoing",T("الصادر","Out"),1),("qty",T("المتاح","Available"),1));search.TextChanged+=(s,e)=>grid.ItemsSource=Rows().DefaultView;
        var stockInfo=Text(T("الوارد والصادر: جميع الحركات منذ البداية، بما فيها الرصيد الافتتاحي والمرتجعات والإلغاءات. المتاح = الوارد − الصادر.","In and Out: all movements, including opening stock, returns and reversals. Available = In − Out."),16);
        body.Children.Add(CommandStrip(Btn(T("سجل الصنف","Item history"),()=>OpenItemHistory(Selected(grid))),Btn(T("تعديل المحدد","Edit selected"),()=>ItemForm(UiItems().Single(i=>i.Id==Selected(grid)))),Btn(T("رصيد مخزون افتتاحي","Opening stock"),()=>OpeningForm(UiItems().Single(i=>i.Id==Selected(grid)))),Btn(T("الأسماء باللغتين","Bilingual names"),()=>BilingualForm("items",Selected(grid))),Btn(T("تعديل تكلفة المخزون","Adjust stock cost"),()=>StockRevaluationForm(Selected(grid)))));body.Children.Add(grid);body.Children.Add(stockInfo);
        body.Children.Add(Text(T("الكميات تتحدث من الفواتير. يعاد احتساب التكلفة عند التعديل أو التأريخ السابق. يمكن تفعيل المخزون السالب من الإعدادات.","Invoices update stock. Costs recalculate for amendments and backdated documents. Negative stock can be enabled in Settings."),18));
    }
    void ItemForm(Item? i)
    {
        var (w,p,finish)=Dialog(T(i==null?"صنف جديد":"تعديل الصنف",i==null?"New item":"Edit item"),750);var code=Input(i?.Code??S.NextItemCode());var name=Input(i?.Name??"");var stock=new CheckBox{Content=T("صنف مخزني (له كمية وتكلفة)","Stock item (tracks quantity and cost)"),IsChecked=i?.Stock??true,Margin=new(0,12,0,22)};
        p.Children.Add(Field(T(i==null?"الكود (يُرقَّم تلقائيًا)":"الكود","Code"+(i==null?" (numbered automatically)":"")),code));p.Children.Add(Field(T("الاسم والوصف","Name and description"),name));p.Children.Add(stock);p.Children.Add(Text(T("ألغِ الخيار للخدمات. الأصناف المستوردة تحتاج مراجعة النوع، خصوصًا التركيب والتدريس.","Uncheck for services. Review imported item types, especially installation and teaching."),18));p.Children.Add(Btn(T("حفظ الصنف","Save item"),()=>{S.SaveItem(i?.Id,code.Text,name.Text,stock.IsChecked==true,Store.D(i?.Price??0));finish();Navigate("items");},true));w.ShowDialog();
    }
    void OpeningForm(Item i)
    {
        var (w,p,finish)=Dialog(T("مخزون افتتاحي","Opening stock"),700);p.Children.Add(Text(i.Name,22,true));var openingLocation=LocationPicker(p);var openingSerials=S.IsSerialized(i.Id)?SerialInput(p):Input();var date=Date();var qty=Input("",true);var cost=Input("",true);p.Children.Add(Field(T("التاريخ","Date"),date));p.Children.Add(Field(T("الكمية","Quantity"),qty));p.Children.Add(Field(T("تكلفة الوحدة JOD","Unit cost JOD"),cost));p.Children.Add(Btn(T("مراجعة وحفظ","Review & save"),()=>{var q=Store.Parse(qty.Text);var c=Store.Parse(cost.Text);if(Confirm(i.Name+"\n"+q+" × "+c+" = "+Store.Money(Store.M(q*c))+" JOD"))Saved(A.OpeningStock(i.Id,GetDate(date),q,c,PickLocation(openingLocation),openingSerials.Text),finish);},true));w.ShowDialog();
    }
    void Settings()
    {
        Heading(T("الإعدادات","Settings"),T("اختر اللغة وحجم الخط، وأكمل بيانات الشركة للطباعة.","Choose language and text size, and complete company details for printing."));
        var appearance=Section(T("العرض واللغة","Appearance & language"));var preferences=FormColumns();var lang=new ComboBox{ItemsSource=new[]{new Choice("ar","العربية"),new Choice("en","English")},DisplayMemberPath="Label",SelectedValuePath="Key",SelectedValue=S.Setting("language","ar")};
        var font=new ComboBox{ItemsSource=Enumerable.Range(14,15).Select(size=>new Choice(size.ToString(),size.ToString()+T(" نقطة"," pt"))).ToList(),DisplayMemberPath="Label",SelectedValuePath="Key",SelectedValue=S.Setting("font","20")};var languageField=Field(T("لغة الواجهة","Interface language"),lang);preferences.Children.Add(languageField);preferences.Children.Add(Field(T("حجم الخط (من 14 إلى 28)","Text size (14 to 28)"),font));appearance.Children.Add(preferences);
        var sample=new TextBlock{Text=T("معاينة: المياه والمواصلات، 125.500 دينار","Preview: Water and transportation, 125.500 JOD"),TextWrapping=TextWrapping.Wrap,Margin=new(0,0,0,18),FontSize=FontSize};font.SelectionChanged+=(s,e)=>{if(double.TryParse(font.SelectedValue?.ToString(),out var size))sample.FontSize=size;};appearance.Children.Add(sample);body.Children.Add(Card(appearance));
        if(S.User.Role!="Admin"){body.Children.Add(Btn(T("حفظ التفضيلات","Save preferences"),()=>{using var tx=S.BeginTransaction();S.Set("language",lang.SelectedValue?.ToString()??"ar");S.Set("font",font.SelectedValue?.ToString()??"20");tx.Commit();BuildShell();},true));return;}var company=Section(T("بيانات الشركة والطباعة","Company & printing"));var companyFields=FormColumns();company.Children.Add(companyFields);var fields=new Dictionary<string,TextBox>();foreach(var entry in new[]{("company",T("اسم الشركة","Company name")),("vat",T("نسبة الضريبة الافتراضية %","Default tax rate %")),("terms",T("شروط الدفع","Payment terms")),("warranty",T("الضمان","Warranty")),("shipping",T("الشحن والتركيب","Shipping and installation")),("bank",T("بيانات التحويل البنكي للطباعة","Bank payment details for printing"))}){var box=Input(S.Setting(entry.Item1),entry.Item1=="vat");if(entry.Item1!="vat"){box.AcceptsReturn=true;box.TextWrapping=TextWrapping.Wrap;box.MinHeight=entry.Item1=="company"?(double)Resources["Control.Height"]:65;}fields[entry.Item1]=box;var field=Field(entry.Item2,box);companyFields.Children.Add(field);}body.Children.Add(Card(company));
        body.Children.Add(Btn(T("حفظ الإعدادات","Save settings"),()=>{decimal vat=Store.Parse(fields["vat"].Text);if(vat<0||vat>100)throw new InvalidOperationException(T("الضريبة من 0 إلى 100","Tax must be 0–100"));using var tx=S.BeginTransaction();foreach(var f in fields)S.Set(f.Key,f.Value.Text);S.Set("language",lang.SelectedValue?.ToString()??"ar");S.Set("font",font.SelectedValue?.ToString()??"20");tx.Commit();vm.Status=T("تم حفظ الإعدادات","Settings saved");BuildShell();},true));
        if(S.User.Role=="Admin"){FoldSection(T("الدخول والحماية","Access & protection"),()=>{PersonalProtectionSettings();body.Children.Add(Btn(T("فحص الجهاز والطباعة","Machine & printer check"),MachineCheck));});FoldSection(T("هوية المستندات وخيارات إضافية","Document branding & advanced options"),()=>BrandingSettings(body));}
    }
    void BackupsPage()
    {
        Heading(T("النسخ الاحتياطي","Backups"),T("احتفظ بنسخة على USB أو قرص آخر لنقل بياناتك أو استعادتها.","Keep a copy on a USB drive or another disk to transfer or restore your data."));
        var p=new StackPanel();p.Children.Add(Text(T("نسخة من جميع الحسابات والمستندات","A copy of all accounts and documents"),22,true));p.Children.Add(Text(T("تُنشأ أيضًا نسخة يومية عند إغلاق البرنامج. النسخة على نفس الجهاز لا تحمي من تلف القرص.","A daily backup is also created when the app closes. A copy on the same PC cannot protect against disk failure."),18));p.Children.Add(Actions(Btn(T("حفظ نسخة احتياطية…","Save backup…"),Backup,true),Btn(T("استعادة نسخة…","Restore backup…"),()=>{PortableRestore();})));body.Children.Add(Card(p));
        body.Children.Add(Text(T("مكان حفظ البيانات","Data location"),22,true));var path=new TextBox{Text=S.Path,IsReadOnly=true,FlowDirection=FlowDirection.LeftToRight,TextWrapping=TextWrapping.Wrap};body.Children.Add(path);
    }
    void Backup()
    {
        S.Require("backup");var dialog=new SaveFileDialog{Filter="Encrypted Hisab backup (*.hisab)|*.hisab",FileName="Hisab-backup-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".hisab"};if(dialog.ShowDialog(this)==true){var password=PasswordPrompt(T("حماية النسخة الاحتياطية بكلمة مرور","Protect backup with password"),true);if(password==null)return;S.PortableBackup(dialog.FileName,password);vm.Status=T("تم حفظ النسخة المشفرة","Encrypted backup saved");}
    }
    void Help()
    {
        var (w,p,_)=Dialog(T("مساعدة سريعة","Quick help"),850,false);
        foreach(var pair in new[]{(T("1. جهّز الحسابات والأصناف","1. Prepare accounts and items"),T("صنّف الحسابات المستوردة وأدخل الأرصدة الافتتاحية. حدّد الأصناف المخزنية والخدمات.","Classify imported accounts and enter opening balances. Mark stock items and services.")),(T("2. سجّل عملية واحدة","2. Record one transaction"),T("استخدم فاتورة للبيع أو الشراء، وسند قبض للتحصيل وسند صرف للدفع. لا تعِد تسجيل قيد العملية يدويًا.","Use an invoice for a sale or purchase, a receipt for money received, and a payment for money paid. Do not manually post the same transaction again.")),(T("3. راجع قبل الحفظ","3. Review before saving"),T("تحقق من الاسم والتاريخ والمبلغ. يمكن فتح المستند المحفوظ من شاشة الفواتير والمستندات.","Check name, date and amount. Open saved documents from Invoices & documents.")),(T("4. صحّح واحتفظ بنسخة","4. Correct and back up"),T("للتصحيح اختر تعديل المستند واكتب السبب. احتفظ بنسخة احتياطية على قرص خارجي.","To correct, select Amend document and enter the reason. Keep a backup on an external drive."))}){p.Children.Add(Text(pair.Item1,22,true));p.Children.Add(Text(pair.Item2,19));}
        p.Children.Add(Text(T("اختصارات: F1 مساعدة · Ctrl+N فاتورة مبيعات · Ctrl+B نسخة احتياطية · Esc إغلاق الشاشة","Shortcuts: F1 help · Ctrl+N sales invoice · Ctrl+B backup · Esc close dialog"),18));p.Children.Add(Btn(T("إغلاق","Close"),()=>w.Close()));w.ShowDialog();
    }
    public void RenderPreviews(string path)
    {
        Directory.CreateDirectory(path);previewDirectory=path;
        WelcomeWindow.Show(S,this,System.IO.Path.Combine(path,"welcome.png"));LoginWindow.Show(S,this,System.IO.Path.Combine(path,"sign-in.png"),false);
        foreach(var lang in new[]{"ar","en"}) {
            S.Set("language",lang); BuildShell();previewDialog=0;
            foreach(var route in new[]{"home","accounts","organize-accounts","items","inventory","purchasing","reports","backup","settings","invoices","cheques","periods","users"}) {
                Navigate(route);Dispatcher.Invoke(()=>{},System.Windows.Threading.DispatcherPriority.ContextIdle);UpdateLayout();Capture(this,System.IO.Path.Combine(path,lang+"-"+route+".png"));
            }
            PreviewDialog("multiple-cheques",ChequeReceiptForm);VoucherForm(true);VoucherForm(false);InvoiceForm(true);JournalForm();AccountForm(null);ItemForm(null);ChequeForm(true);UserForm(null);Navigate("reports");Reports("aging");Dispatcher.Invoke(()=>{},System.Windows.Threading.DispatcherPriority.ContextIdle);UpdateLayout();Capture(this,System.IO.Path.Combine(path,lang+"-aging.png"));Reports("tax");Dispatcher.Invoke(()=>{},System.Windows.Threading.DispatcherPriority.ContextIdle);UpdateLayout();Capture(this,System.IO.Path.Combine(path,lang+"-tax.png"));ShowDocumentIfAvailable();if(Convert.ToInt64(S.Scalar("SELECT count(*) FROM documents WHERE kind=\u0027SI\u0027"))>0){long invoice=Convert.ToInt64(S.Scalar("SELECT max(id) FROM documents WHERE kind=\u0027SI\u0027"));Settlements(invoice);ReturnForm(invoice);Attachments(invoice);DocumentTranslations(invoice);InvoiceForm(true,invoice);}
            ExtraPreviews(path,lang);
        }
        previewDirectory=null;
    }
    void ShowDocumentIfAvailable(){if(Convert.ToInt64(S.Scalar("SELECT count(*) FROM documents"))>0)ShowDocument(Convert.ToInt64(S.Scalar("SELECT max(id) FROM documents WHERE kind='SI'")));}
    static void Capture(Window window,string path){var visual=window.Content as FrameworkElement??window;var bitmap=new RenderTargetBitmap((int)Math.Ceiling(visual.ActualWidth),(int)Math.Ceiling(visual.ActualHeight),96,96,PixelFormats.Pbgra32);bitmap.Render(window);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));using var f=File.Create(path);encoder.Save(f);}
}
