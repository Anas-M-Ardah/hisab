using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Shapes;
using Path=System.Windows.Shapes.Path;
namespace Hisab;
public sealed partial class MainWindow
{
    void ApplyResponsiveLayout()
    {
        double width=(ActualWidth>0?ActualWidth:Width)/TypeSize("Body");
        if(ledgerName!=null)ledgerName.Visibility=width<74?Visibility.Collapsed:Visibility.Visible;
        foreach(var (tab,_,_) in sections)tab.Padding=new(width<62?8:16,4,width<62?8:16,4);
        if(homeTop!=null&&homeTop.Children.Count==2){bool narrow=width<62;homeTop.ColumnDefinitions[1].Width=narrow?new GridLength(0):new GridLength(2,GridUnitType.Star);var balances=(FrameworkElement)homeTop.Children[1];System.Windows.Controls.Grid.SetColumn(balances,narrow?0:1);System.Windows.Controls.Grid.SetRow(balances,narrow?1:0);balances.Margin=narrow?new(0,8,0,0):new(24,0,0,0);}
    }
    Path UiIcon(string key,double size=24)
    {
        string data=key switch{
            "home"=>"M 2 11 L 12 3 L 22 11 M 5 9 L 5 22 L 10 22 L 10 15 L 15 15 L 15 22 L 20 22 L 20 9",
            "invoices" or "purchasing" or "quotes"=>"M 5 2 L 15 2 L 21 8 L 21 22 L 5 22 Z M 15 2 L 15 8 L 21 8 M 9 12 L 17 12 M 9 17 L 17 17",
            "accounts"=>"M 15 7 A 4 4 0 1 1 7 7 A 4 4 0 1 1 15 7 M 3 22 L 3 19 Q 3 13 11 13 Q 19 13 19 19 L 19 22",
            "items" or "inventory" or "reservations"=>"M 2 7 L 12 2 L 22 7 L 12 12 Z M 2 7 L 2 19 L 12 24 L 22 19 L 22 7 M 12 12 L 12 24",
            "reports"=>"M 3 2 L 3 22 L 23 22 M 8 18 L 8 12 M 14 18 L 14 8 M 20 18 L 20 3",
            "backup"=>"M 3 9 A 9 9 0 1 1 4 19 M 3 3 L 3 9 L 9 9 M 12 6 L 12 13 L 17 16",
            "settings"=>"M 12 8 A 4 4 0 1 1 12 16 A 4 4 0 1 1 12 8 M 12 2 L 12 5 M 12 19 L 12 22 M 2 12 L 5 12 M 19 12 L 22 12 M 5 5 L 7 7 M 17 17 L 19 19 M 19 5 L 17 7 M 7 17 L 5 19",
            "tools"=>"M 3 6 L 21 6 M 3 12 L 21 12 M 3 18 L 21 18 M 8 3 L 8 9 M 17 9 L 17 15 M 11 15 L 11 21",
            "receive"=>"M 3 8 L 3 21 L 21 21 L 21 8 M 12 2 L 12 15 M 7 10 L 12 15 L 17 10",
            "pay"=>"M 3 8 L 3 21 L 21 21 L 21 8 M 12 15 L 12 2 M 7 7 L 12 2 L 17 7",
            _=>"M 12 2 A 10 10 0 1 1 12 22 A 10 10 0 1 1 12 2 M 12 16 L 12 19 M 8 8 Q 8 4 12 4 Q 17 4 17 9 Q 17 12 12 13 L 12 15"};
        var path=new Path{Data=Geometry.Parse(data),StrokeThickness=1.8,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,StrokeLineJoin=PenLineJoin.Round,Width=size,Height=size,Stretch=Stretch.Uniform,IsHitTestVisible=false};path.SetBinding(Shape.StrokeProperty,new Binding("Foreground"){RelativeSource=new RelativeSource(RelativeSourceMode.FindAncestor,typeof(Button),1)});return path;
    }
    Button NavButton(string route,string label)
    {
        var button=Btn(label,()=>Navigate(route));button.Style=ButtonStyle("NavTab");navigation[route]=button;return button;
    }
    void BuildModernShell()
    {
        FontSize=double.TryParse(S.Setting("font","20"),NumberStyles.Number,CultureInfo.InvariantCulture,out double size)&&double.IsFinite(size)?Math.Clamp(size,14,28):20;FlowDirection=vm.Arabic?FlowDirection.RightToLeft:FlowDirection.LeftToRight; Language=System.Windows.Markup.XmlLanguage.GetLanguage(vm.Arabic?"ar-JO":"en-GB");
        UiTheme.Scale(Resources,FontSize);shell=new DockPanel();System.Windows.Documents.TextElement.SetFontSize(shell,TypeSize("Body"));Content=shell;navigation.Clear();
        // The binding: product name, section tabs, settings. The open tab is cut from the same paper as the page beneath it.
        var tabLine=new DockPanel{Margin=new(24,0,24,0)};var binding=new Border{Background=UiTheme.Brush(Resources,"Brush.Nav"),Child=tabLine};DockPanel.SetDock(binding,Dock.Top);shell.Children.Add(binding);
        var brand=new TextBlock{Text=T("حساب","Hisab"),ToolTip=T("دفتر الحسابات","Your everyday ledger"),FontSize=TypeSize("Heading"),FontWeight=FontWeights.Bold,Foreground=UiTheme.Brush(Resources,"Brush.NavText"),VerticalAlignment=VerticalAlignment.Center,Margin=new(0,6,24,6)};DockPanel.SetDock(brand,Dock.Left);tabLine.Children.Add(brand);
        var settings=NavButton("settings",T("الإعدادات","Settings"));settings.VerticalAlignment=VerticalAlignment.Bottom;DockPanel.SetDock(settings,Dock.Right);tabLine.Children.Add(settings);
        var tabs=new WrapPanel{Margin=new(0,8,0,0),VerticalAlignment=VerticalAlignment.Bottom};tabLine.Children.Add(tabs);
        // The paper line: pages of the open section, then whose ledger this is and the commands that belong to the app rather than to a page.
        var pageLine=new DockPanel{Margin=new(10,0,10,0)};var paper=new Border{BorderBrush=UiTheme.Brush(Resources,"Brush.Divider"),BorderThickness=new(0,0,0,1),Child=pageLine};DockPanel.SetDock(paper,Dock.Top);shell.Children.Add(paper);
        var bottom=new WrapPanel{HorizontalAlignment=HorizontalAlignment.Right};DockPanel.SetDock(bottom,Dock.Right);pageLine.Children.Add(bottom);var pages=new System.Windows.Controls.Grid{HorizontalAlignment=HorizontalAlignment.Left};pageLine.Children.Add(pages);BuildSections(tabs,pages);
        ledgerName=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center,Margin=new(0,0,14,0)};bottom.Children.Add(ledgerName);
        var help=Btn(T("كيف أستخدم الدفتر؟","How do I use this?"),Help);help.Style=ButtonStyle("NavPage");bottom.Children.Add(help);if(S.Setting("auth_mode","") is "lock" or "login"){var signout=Btn(T(S.PersonalMode?"قفل الدفتر":"تبديل المستخدم",S.PersonalMode?"Lock ledger":"Switch user"),()=>{if(LoginWindow.Show(S,this)){vm.Route="home";BuildShell();}else Close();});signout.Style=ButtonStyle("NavPage");bottom.Children.Add(signout);}
        var workspace=new DockPanel();workspaceHost=workspace;shell.Children.Add(workspace);var language=Btn(vm.Arabic?"English":"العربية",()=>{if(leaveAccountEditor!=null&&!leaveAccountEditor())return;leaveAccountEditor=null;S.Set("language",vm.Arabic?"en":"ar");BuildShell();});language.Style=ButtonStyle("NavPage");bottom.Children.Add(language);var company=new TextBlock{Text=S.Setting("company",T("دفتر الحسابات","My ledger")),FontSize=TypeSize("Label"),FontWeight=FontWeights.SemiBold,MaxWidth=TypeSize("Body")*18,TextTrimming=TextTrimming.CharacterEllipsis};company.ToolTip=company.Text;ledgerName.Children.Add(company);ledgerName.Children.Add(new TextBlock{Text=DateTime.Today.ToString("dddd، d MMMM yyyy",CultureInfo.GetCultureInfo(vm.Arabic?"ar-JO":"en-GB")),FontSize=TypeSize("Label"),Foreground=muted,Margin=new(16,0,0,0)});
        var foot=new TextBlock{Foreground=UiTheme.Brush(Resources,"Brush.Success"),Background=UiTheme.Brush(Resources,"Brush.Success.Tint"),FontWeight=FontWeights.Medium,Padding=new(24,6,24,6),TextWrapping=TextWrapping.Wrap};foot.SetBinding(TextBlock.TextProperty,new Binding(nameof(vm.Status)));var statusStyle=new Style(typeof(TextBlock));var emptyStatus=new Trigger{Property=TextBlock.TextProperty,Value=""};emptyStatus.Setters.Add(new Setter(VisibilityProperty,Visibility.Collapsed));statusStyle.Triggers.Add(emptyStatus);foot.Style=statusStyle;DockPanel.SetDock(foot,Dock.Bottom);workspace.Children.Add(foot);
        body=new StackPanel{Margin=new(24,12,24,20)};contentViewport=new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};workspaceViewport=new System.Windows.Controls.Grid();workspaceViewport.Children.Add(contentViewport);workspace.Children.Add(workspaceViewport);Navigate(vm.Route);ApplyResponsiveLayout();
    }
    Button TaskButton(string title,string hint,string icon,Action action,bool primary=false)
    {
        var button=Btn(title,action,primary);button.HorizontalContentAlignment=HorizontalAlignment.Stretch;button.HorizontalAlignment=HorizontalAlignment.Stretch;button.Padding=new(16,8,16,8);button.Margin=new(0,0,8,8);
        var panel=new DockPanel();var mark=UiIcon(icon,22);mark.Margin=new(0,0,16,0);DockPanel.SetDock(mark,Dock.Left);panel.Children.Add(mark);var words=new StackPanel{VerticalAlignment=VerticalAlignment.Center};words.Children.Add(new TextBlock{Text=title,FontWeight=FontWeights.SemiBold,TextWrapping=TextWrapping.Wrap});var use=new TextBlock{Text=hint,FontSize=TypeSize("Label"),FontWeight=FontWeights.Normal,TextWrapping=TextWrapping.Wrap};if(!primary)use.Foreground=muted;words.Children.Add(use);panel.Children.Add(words);button.Content=panel;return button;
    }
    void ModernHome()
    {
        Heading(T("دفتر اليوم","Today’s ledger"),T("أرصدتك وعملياتك الأخيرة في مكان واحد.","Your balances and recent activity in one place."));
        var tasks=new System.Windows.Controls.Primitives.UniformGrid{Columns=2,Margin=new(0,0,-8,0)};tasks.Children.Add(TaskButton(T("فاتورة بيع","Sell something"),T("سجّل ما بعته للعميل","Create a sales invoice"),"invoices",()=>InvoiceForm(true),true));tasks.Children.Add(TaskButton(T("استلام مبلغ","Receive money"),T("دفعة وصلتك من عميل","Record a collection"),"receive",()=>VoucherForm(true)));tasks.Children.Add(TaskButton(T("دفع مبلغ","Pay money"),T("مبلغ دفعته لمورد أو مصروف","Record a payment"),"pay",()=>VoucherForm(false)));tasks.Children.Add(TaskButton(T("فاتورة شراء","Buy something"),T("سجّل ما اشتريته من المورد","Create a purchase invoice"),"items",()=>InvoiceForm(false)));
        var overview=StatementSheet(T("الحساب","Account"),T("دينار أردني","JOD"));foreach(var entry in new[]{("1101",T("الصندوق","Cash")),("1102",T("البنك","Bank")),("4101",T("رصيد حساب المبيعات","Sales account balance"))}){long balance=S.Balance(S.AccountId(entry.Item1));if(entry.Item1=="4101")balance=-balance;StatementRow(overview,entry.Item2,Store.Money(balance));}
        var record=new StackPanel();record.Children.Add(Text(T("تسجيل عملية","Record a transaction"),22,true));record.Children.Add(tasks);var statement=CardChrome(overview);statement.Padding=new(0);statement.VerticalAlignment=VerticalAlignment.Bottom;
        homeTop=new System.Windows.Controls.Grid{Margin=new(0,0,0,8)};homeTop.ColumnDefinitions.Add(new(){Width=new GridLength(3,GridUnitType.Star)});homeTop.ColumnDefinitions.Add(new(){Width=new GridLength(2,GridUnitType.Star)});homeTop.RowDefinitions.Add(new(){Height=GridLength.Auto});homeTop.RowDefinitions.Add(new(){Height=GridLength.Auto});homeTop.Children.Add(record);homeTop.Children.Add(statement);body.Children.Add(homeTop);ApplyResponsiveLayout();
        if(Convert.ToInt64(S.Scalar("SELECT count(*) FROM accounts WHERE kind='Customer'"))==0){var setup=new StackPanel();setup.Children.Add(Text(T("قبل أول فاتورة: جهّز عميلًا وصنفًا","Before your first invoice: prepare a customer and an item"),22,true));setup.Children.Add(Text(T("الأسماء موجودة بالفعل. ابدأ بعميل واحد، وراجع سعر الصنف وكمّيته.","Your names are already here. Start with one customer, then check the item's price and quantity."),18));setup.Children.Add(Actions(Btn(T("١. اختر العميل","1. Choose customer"),()=>Navigate("accounts")),Btn(T("٢. راجع الصنف","2. Review item"),()=>Navigate("items"))));body.Children.Add(Card(setup));}
        body.Children.Add(Text(T("آخر ما سجّلته","Recent activity"),22,true));var rows=DocumentTable("",8);if(rows.Rows.Count==0){var empty=new StackPanel();empty.Children.Add(Text(T("لا توجد عمليات حتى الآن","No transactions yet"),22,true));empty.Children.Add(Text(T("ستظهر فواتيرك ودفعاتك هنا بعد حفظها.","Your invoices and payments will appear here after saving."),18));body.Children.Add(Card(empty));}else{var grid=DocumentGrid(rows);grid.MaxHeight=(double)Resources["Row.Height"]*9.5;ForwardWheel(grid);var strip=CommandStrip(Btn(T("فتح المستند المحدد","Open selected document"),()=>OpenSelected(grid)));strip.Margin=new(0);body.Children.Add(strip);body.Children.Add(grid);grid.MouseDoubleClick+=(s,e)=>Guard(()=>OpenSelected(grid));}
    }
    void ToolsPage()
    {
        Heading(T("أدوات إضافية","More tools"),T("كل ما تحتاجه للتفاصيل المحاسبية، في مكان واحد.","Accounting tools in one place."));var tools=new StackPanel();foreach(var tool in new[]{("opening-balances","الذمم الافتتاحية","Opening balances","تفاصيل الفواتير القديمة وأعمارها","Historical invoices and aging"),("cheques","الشيكات","Cheques","مواعيد الشيكات والتحصيل والارتجاع","Due dates, clearing and bouncing"),("journal","سند قيد","Journal entry","الأرصدة الافتتاحية والقيود المحاسبية","Opening balances and journal entries"),("periods","إقفال الفترة","Period closing","إقفال السنة وإعادة فتحها","Close and reopen a financial period"),("users","حسابات مشتركة","Shared accounts","اختياري عند استخدام أكثر من شخص","Optional, for more than one person")}){if(S.User.Role!="Admin"&&tool.Item1 is "periods" or "users")continue;tools.Children.Add(IndexRow(T(tool.Item2,tool.Item3),T(tool.Item4,tool.Item5),()=>Navigate(tool.Item1)));}var index=CardChrome(tools);index.Padding=new(0);body.Children.Add(index);
    }
    void PersonalProtectionSettings()
    {
        if(S.User.Role!="Admin")return;var panel=new StackPanel();panel.Children.Add(Text(T("طريقة فتح الدفتر","Opening your ledger"),22,true));panel.Children.Add(Text(T("الفتح المباشر مناسب لجهازك الشخصي. اختر رمزًا فقط إذا أردت قفل الدفتر.","Direct opening suits your personal PC. Add a code only if you want to lock the ledger."),18));panel.Children.Add(Actions(Btn(T("فتح مباشر دون رمز","Open without a code"),()=>{S.EnablePersonalMode();BuildShell();vm.Status=T("سيفتح الدفتر مباشرة في المرة القادمة.","The ledger will open directly next time.");}),Btn(T("إضافة أو تغيير رمز الدخول","Add or change unlock code"),()=>{var (w,p,finish)=Dialog(T("رمز دخول اختياري","Optional unlock code"),700);var code=new PasswordBox();var again=new PasswordBox();p.Children.Add(Field(T("رمز من ٤ أحرف أو أرقام على الأقل","Code, at least 4 characters or digits"),code));p.Children.Add(Field(T("أعد كتابة الرمز","Repeat the code"),again));p.Children.Add(Btn(T("احفظ رمز الدخول","Save unlock code"),()=>{if(code.Password!=again.Password)throw new InvalidOperationException(T("الرمزان غير متطابقين.","The codes do not match."));S.SetPersonalLock(code.Password);finish();BuildShell();},true));w.ShowDialog();})));body.Children.Add(Card(panel));
    }
}
