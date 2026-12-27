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
    Border? modernRail;
    System.Windows.Controls.Primitives.UniformGrid? homeTasks,homeOverview;
    void ApplyResponsiveLayout(){double width=ActualWidth>0?ActualWidth:Width;if(modernRail!=null)modernRail.Width=RailWidth(modernRail,width);if(homeTasks!=null)homeTasks.Columns=width-modernRail!.Width<FontSize*46?2:4;if(homeOverview!=null)homeOverview.Columns=width<700||WidestChild(homeOverview)*3>width-modernRail!.Width-OverviewEdges?1:3;}
    // The page margins and the inside of the card around the balances.
    const double OverviewEdges=96;
    static double WidestChild(Panel panel)=>panel.Children.Cast<UIElement>().Select(child=>{child.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));return child.DesiredSize.Width;}).DefaultIfEmpty(0).Max();
    Path UiIcon(string key,double size=24)
    {
        string data=key switch{
            "home"=>"M 2 11 L 12 3 L 22 11 M 5 9 L 5 22 L 10 22 L 10 15 L 15 15 L 15 22 L 20 22 L 20 9",
            "quotes"=>"M 3 12 L 12 3 L 21 3 L 21 12 L 12 21 Z M 16.5 7.4 L 16.5 7.6",
            "purchasing"=>"M 2 3 L 5 3 L 8 15 L 19 15 L 21.5 7 L 6 7 M 9 20 L 9 20.2 M 18 20 L 18 20.2",
            "inventory"=>"M 3 21 L 3 9 L 12 3 L 21 9 L 21 21 M 7 21 L 7 13 L 17 13 L 17 21 M 7 17 L 17 17",
            "reservations"=>"M 6 3 L 18 3 L 18 21 L 12 16 L 6 21 Z",
            "warranties"=>"M 12 2 L 20 5 L 20 11 Q 20 18 12 22 Q 4 18 4 11 L 4 5 Z M 8.5 11.5 L 11 14 L 15.5 9",
            "opening-balances"=>"M 12 3 L 12 21 M 6 21 L 18 21 M 4 7 L 20 7 M 4 7 L 1 14 L 7 14 Z M 20 7 L 17 14 L 23 14 Z",
            "cheques"=>"M 2 6 L 22 6 L 22 18 L 2 18 Z M 5 10 L 10 10 M 5 14 L 12 14 M 16 14 L 19 14",
            "journal"=>"M 5 3 L 19 3 L 19 21 L 5 21 Z M 9 3 L 9 21 M 12 8 L 16 8 M 12 12 L 16 12",
            "periods"=>"M 3 5 L 21 5 L 21 21 L 3 21 Z M 3 10 L 21 10 M 8 2.5 L 8 7 M 16 2.5 L 16 7 M 9 15.5 L 11 17.5 L 15 13.5",
            "users"=>"M 12 8 A 3.5 3.5 0 1 1 5 8 A 3.5 3.5 0 1 1 12 8 M 2 20 Q 2 14 8.5 14 Q 15 14 15 20 M 16 4.7 A 3.5 3.5 0 0 1 16 11.3 M 18 14.4 Q 22 15.5 22 20",
            "invoices"=>"M 5 2 L 15 2 L 21 8 L 21 22 L 5 22 Z M 15 2 L 15 8 L 21 8 M 9 12 L 17 12 M 9 17 L 17 17",
            "accounts"=>"M 15 7 A 4 4 0 1 1 7 7 A 4 4 0 1 1 15 7 M 3 22 L 3 19 Q 3 13 11 13 Q 19 13 19 19 L 19 22",
            "items"=>"M 2 7 L 12 2 L 22 7 L 12 12 Z M 2 7 L 2 19 L 12 24 L 22 19 L 22 7 M 12 12 L 12 24",
            "reports"=>"M 3 2 L 3 22 L 23 22 M 8 18 L 8 12 M 14 18 L 14 8 M 20 18 L 20 3",
            "backup"=>"M 3 9 A 9 9 0 1 1 4 19 M 3 3 L 3 9 L 9 9 M 12 6 L 12 13 L 17 16",
            "settings"=>"M 12 8 A 4 4 0 1 1 12 16 A 4 4 0 1 1 12 8 M 12 2 L 12 5 M 12 19 L 12 22 M 2 12 L 5 12 M 19 12 L 22 12 M 5 5 L 7 7 M 17 17 L 19 19 M 19 5 L 17 7 M 7 17 L 5 19",
            "tools"=>"M 3 6 L 21 6 M 3 12 L 21 12 M 3 18 L 21 18 M 8 3 L 8 9 M 17 9 L 17 15 M 11 15 L 11 21",
            "lock"=>"M 5 11 L 19 11 L 19 21 L 5 21 Z M 8 11 L 8 7 A 4 4 0 0 1 16 7 L 16 11",
            "receive"=>"M 3 8 L 3 21 L 21 21 L 21 8 M 12 2 L 12 15 M 7 10 L 12 15 L 17 10",
            "pay"=>"M 3 8 L 3 21 L 21 21 L 21 8 M 12 15 L 12 2 M 7 7 L 12 2 L 17 7",
            _=>"M 12 2 A 10 10 0 1 1 12 22 A 10 10 0 1 1 12 2 M 12 16 L 12 19 M 8 8 Q 8 4 12 4 Q 17 4 17 9 Q 17 12 12 13 L 12 15"};
        var path=new Path{Data=Geometry.Parse(data),FlowDirection=FlowDirection.LeftToRight,StrokeThickness=1.6,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,StrokeLineJoin=PenLineJoin.Round,Width=size,Height=size,Stretch=Stretch.Uniform,IsHitTestVisible=false};path.SetBinding(Shape.StrokeProperty,new Binding("Foreground"){RelativeSource=new RelativeSource(RelativeSourceMode.FindAncestor,typeof(Button),1)});return path;
    }
    Button NavButton(string route,string label)
    {
        var button=Styled(Btn(label,()=>Navigate(route)),"NavButton");button.HorizontalAlignment=HorizontalAlignment.Stretch;button.Margin=new(0,0,0,2);
        var content=new DockPanel();var icon=UiIcon(route,20);icon.Margin=new(0,0,12,0);DockPanel.SetDock(icon,Dock.Left);content.Children.Add(icon);content.Children.Add(new TextBlock{Text=label,VerticalAlignment=VerticalAlignment.Center,TextWrapping=TextWrapping.Wrap});button.Content=content;navigation[route]=button;return button;
    }
    void BuildModernShell()
    {
        FontSize=double.TryParse(S.Setting("font","20"),NumberStyles.Number,CultureInfo.InvariantCulture,out double size)&&double.IsFinite(size)?Math.Clamp(size,14,28):20;FlowDirection=vm.Arabic?FlowDirection.RightToLeft:FlowDirection.LeftToRight; Language=System.Windows.Markup.XmlLanguage.GetLanguage(vm.Arabic?"ar-JO":"en-GB");
        UiTheme.ApplyScale(Resources,FontSize);shell=new DockPanel();System.Windows.Documents.TextElement.SetFontSize(shell,UiTheme.Size(Resources,"Type.Body"));Content=shell;navigation.Clear();var navRoot=new DockPanel{Margin=new(0)};var rail=new Border{Width=240,ClipToBounds=true,Background=UiTheme.Brush(Resources,"Brush.Nav"),Child=navRoot};modernRail=rail;DockPanel.SetDock(rail,Dock.Left);shell.Children.Add(rail);
        var brand=new StackPanel{Margin=new(26,16,24,16)};brand.Children.Add(new TextBlock{Text=T("حساب","Hisab"),FontSize=UiTheme.Size(Resources,"Type.Title"),FontWeight=FontWeights.SemiBold,Foreground=UiTheme.Brush(Resources,"Brush.NavText")});var tagline=new TextBlock{Text=T("دفتر الحسابات","Your everyday ledger"),TextWrapping=TextWrapping.Wrap,Foreground=UiTheme.Brush(Resources,"Brush.NavMuted")};tagline.SetResourceReference(TextBlock.FontSizeProperty,"Type.Caption");brand.Children.Add(tagline);DockPanel.SetDock(brand,Dock.Top);navRoot.Children.Add(brand);
        var bottom=new StackPanel{Margin=new(12,0,12,12)};bottom.Children.Add(NavRule());bottom.Children.Add(NavButton("settings",T("الإعدادات","Settings")));var help=Btn(T("المساعدة","Help"),Help);RailCommand(help,"help");bottom.Children.Add(help);if(S.Setting("auth_mode","") is "lock" or "login"){var signout=Btn(T(S.PersonalMode?"قفل الدفتر":"تبديل المستخدم",S.PersonalMode?"Lock ledger":"Switch user"),()=>{if(LoginWindow.Show(S,this)){vm.Route="home";BuildShell();}else Close();});RailCommand(signout,"lock");bottom.Children.Add(signout);}DockPanel.SetDock(bottom,Dock.Bottom);navRoot.Children.Add(bottom);
        var nav=new StackPanel{FlowDirection=FlowDirection,Margin=new(12,0,12,0)};foreach(var r in new[]{("home","الرئيسية","Home"),("invoices","الفواتير والمستندات","Documents"),("quotes","عروض الأسعار","Quotations"),("accounts","دليل الحسابات","Accounts"),("items","الأصناف والمخزون","Items & stock"),("inventory","إدارة المخزون","Inventory management"),("reservations","حجوزات المخزون","Reservations"),("warranties","الضمان والاستبدال","Warranties & exchanges"),("purchasing","المشتريات","Purchasing"),("reports","التقارير","Reports"),("backup","النسخ الاحتياطي","Backups"),("tools","أدوات إضافية","More tools")}){if(r.Item1 is "items" or "reports")nav.Children.Add(NavRule());nav.Children.Add(NavButton(r.Item1,T(r.Item2,r.Item3)));}var navScroll=new ScrollViewer{Style=(Style)Resources["PageScroll"],FlowDirection=FlowDirection.LeftToRight,Content=nav,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};navScroll.Resources[typeof(System.Windows.Controls.Primitives.ScrollBar)]=FindResource("NavigationScrollBar");navRoot.Children.Add(navScroll);WholeRows(navRoot,navScroll,nav);
        var workspace=new DockPanel();workspaceHost=workspace;shell.Children.Add(workspace);var bar=new DockPanel();var language=Btn(vm.Arabic?"English":"العربية",()=>{if(leaveAccountEditor!=null&&!leaveAccountEditor())return;leaveAccountEditor=null;S.Set("language",vm.Arabic?"en":"ar");BuildShell();});Styled(language,"QuietButton");language.Margin=new(16,0,-12,0);DockPanel.SetDock(language,Dock.Right);bar.Children.Add(language);var title=new WrapPanel{VerticalAlignment=VerticalAlignment.Center};title.Children.Add(new TextBlock{Text=S.Setting("company",T("دفتر الحسابات","My ledger")),FontWeight=FontWeights.SemiBold,Margin=new(0,0,16,0),TextWrapping=TextWrapping.Wrap});title.Children.Add(new TextBlock{Text=DateTime.Today.ToString(vm.Arabic?"dddd، d MMMM yyyy":"dddd, d MMMM yyyy",CultureInfo.GetCultureInfo(vm.Arabic?"ar-JO":"en-GB")),FontSize=UiTheme.Size(Resources,"Type.Label"),Foreground=muted,VerticalAlignment=VerticalAlignment.Center});bar.Children.Add(title);
        var top=new Border{Child=bar,Background=UiTheme.Brush(Resources,"Brush.Surface"),BorderBrush=UiTheme.Brush(Resources,"Brush.Divider"),BorderThickness=new(0,0,0,1),Padding=new(24,4,24,4)};DockPanel.SetDock(top,Dock.Top);workspace.Children.Add(top);
        var foot=new TextBlock{Language=vm.Arabic?BidiText.Language:Language,Foreground=UiTheme.Brush(Resources,"Brush.Success"),Background=UiTheme.Brush(Resources,"Brush.SuccessTint"),Padding=new(24,6,24,7),TextWrapping=TextWrapping.Wrap};foot.SetBinding(TextBlock.TextProperty,new Binding(nameof(vm.Status)));var statusStyle=new Style(typeof(TextBlock));var emptyStatus=new Trigger{Property=TextBlock.TextProperty,Value=""};emptyStatus.Setters.Add(new Setter(VisibilityProperty,Visibility.Collapsed));statusStyle.Triggers.Add(emptyStatus);foot.Style=statusStyle;DockPanel.SetDock(foot,Dock.Bottom);workspace.Children.Add(foot);
        body=new StackPanel{Margin=new(24,16,24,24)};contentViewport=new ScrollViewer{Style=(Style)Resources["PageScroll"],Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};workspaceViewport=new System.Windows.Controls.Grid();workspaceViewport.Children.Add(contentViewport);workspace.Children.Add(workspaceViewport);Navigate(vm.Route);ApplyResponsiveLayout();
    }
    Border NavRule()=>new(){Height=1,Background=UiTheme.Brush(Resources,"Brush.NavLine"),Margin=new(12,8,12,8)};
    // Rail commands that open something instead of navigating share the look of the entries above them.
    void RailCommand(Button command,string icon)
    {
        var content=new DockPanel();var mark=UiIcon(icon,20);mark.Margin=new(0,0,12,0);DockPanel.SetDock(mark,Dock.Left);content.Children.Add(mark);content.Children.Add(new TextBlock{Text=command.Content?.ToString(),VerticalAlignment=VerticalAlignment.Center,TextWrapping=TextWrapping.Wrap});
        command.Content=content;Styled(command,"NavButton");command.HorizontalAlignment=HorizontalAlignment.Stretch;command.Margin=new(0,0,0,2);
    }
    Button TaskButton(string title,string hint,string icon,Action action,bool primary=false)
    {
        var button=Btn(title,action);if(primary)Styled(button,"TonalButton").BorderBrush=accent;button.HorizontalContentAlignment=HorizontalAlignment.Stretch;button.HorizontalAlignment=HorizontalAlignment.Stretch;button.Padding=new(16,12,16,12);button.Margin=new(6,0,6,12);
        var panel=new DockPanel();var mark=UiIcon(icon,22);mark.Margin=new(0,2,14,0);mark.VerticalAlignment=VerticalAlignment.Top;DockPanel.SetDock(mark,Dock.Left);panel.Children.Add(mark);var words=new StackPanel();words.Children.Add(new TextBlock{Text=title,FontWeight=FontWeights.SemiBold,TextWrapping=TextWrapping.Wrap});var note=new TextBlock{Text=hint,FontSize=UiTheme.Size(Resources,"Type.Label"),FontWeight=FontWeights.Normal,TextWrapping=TextWrapping.Wrap,Margin=new(0,2,0,0)};if(!primary)note.Foreground=muted;words.Children.Add(note);panel.Children.Add(words);button.Content=panel;return button;
    }
    void ModernHome()
    {
        Heading(T("دفتر اليوم","Today’s ledger"),T("أرصدتك وعملياتك الأخيرة في مكان واحد.","Your balances and recent activity in one place."));
        var tasks=new System.Windows.Controls.Primitives.UniformGrid{Columns=4,Margin=new(-6,0,-6,4)};homeTasks=tasks;tasks.Children.Add(TaskButton(T("فاتورة بيع","Sell something"),T("سجّل ما بعته للعميل","Create a sales invoice"),"invoices",()=>InvoiceForm(true),true));tasks.Children.Add(TaskButton(T("استلام مبلغ","Receive money"),T("دفعة وصلتك من عميل","Record a collection"),"receive",()=>VoucherForm(true)));tasks.Children.Add(TaskButton(T("دفع مبلغ","Pay money"),T("مبلغ دفعته لمورد أو مصروف","Record a payment"),"pay",()=>VoucherForm(false)));tasks.Children.Add(TaskButton(T("فاتورة شراء","Buy something"),T("سجّل ما اشتريته من المورد","Create a purchase invoice"),"purchasing",()=>InvoiceForm(false)));body.Children.Add(tasks);
        var overview=new System.Windows.Controls.Primitives.UniformGrid{Columns=3};homeOverview=overview;foreach(var entry in new[]{("1101",T("الصندوق","Cash")),("1102",T("البنك","Bank")),("4101",T("رصيد حساب المبيعات","Sales account balance"))}){long balance=S.Balance(S.AccountId(entry.Item1));if(entry.Item1=="4101")balance=-balance;var stack=new StackPanel();var label=Text(entry.Item2,16);label.Foreground=muted;label.Margin=new(0,0,0,2);stack.Children.Add(label);var line=new StackPanel{Orientation=Orientation.Horizontal};line.Children.Add(Figure(Store.Money(balance),UiTheme.Size(Resources,"Type.Title"),warnNegative:true));var currency=Text(T("دينار أردني","JOD"),16);currency.Foreground=muted;currency.Margin=new(8,0,0,4);currency.VerticalAlignment=VerticalAlignment.Bottom;line.Children.Add(currency);stack.Children.Add(line);var cell=new Border{Child=stack,Padding=new(20,12,20,12),BorderBrush=UiTheme.Brush(Resources,"Brush.Divider"),BorderThickness=new(overview.Children.Count==0?0:1,0,0,0)};overview.Children.Add(cell);}StackCurrency(overview);var strip=CardChrome(overview);strip.Padding=new(0);body.Children.Insert(2,strip);body.Children.Insert(3,Text(T("تسجيل عملية","Record a transaction"),22,true));ApplyResponsiveLayout();
        if(Convert.ToInt64(S.Scalar("SELECT count(*) FROM accounts WHERE kind='Customer'"))==0){var setup=new StackPanel();setup.Children.Add(Text(T("قبل أول فاتورة: جهّز عميلًا وصنفًا","Before your first invoice: prepare a customer and an item"),22,true));setup.Children.Add(Text(T("الأسماء موجودة بالفعل. ابدأ بعميل واحد، وراجع سعر الصنف وكمّيته.","Your names are already here. Start with one customer, then check the item's price and quantity."),18));setup.Children.Add(Actions(Btn(T("1. اختر العميل","1. Choose customer"),()=>Navigate("accounts")),Btn(T("2. راجع الصنف","2. Review item"),()=>Navigate("items"))));body.Children.Add(Card(setup));}
        body.Children.Add(Text(T("آخر ما سجّلته","Recent activity"),22,true));var rows=DocumentTable("",8);if(rows.Rows.Count==0){var empty=new StackPanel();empty.Children.Add(Text(T("لا توجد عمليات حتى الآن","No transactions yet"),22,true));empty.Children.Add(Text(T("ستظهر فواتيرك ودفعاتك هنا بعد حفظها.","Your invoices and payments will appear here after saving."),18));body.Children.Add(Card(empty));}else{var grid=DocumentGrid(rows);grid.MaxHeight=(double)Resources["Row.Height"]*9+2;ForwardWheel(grid);AddTable(grid,Styled(Btn(T("فتح المستند المحدد","Open selected document"),()=>OpenSelected(grid)),"TonalButton"));grid.MouseDoubleClick+=(s,e)=>Guard(()=>OpenSelected(grid));}
    }
    void ToolsPage()
    {
        Heading(T("أدوات إضافية","More tools"),T("كل ما تحتاجه للتفاصيل المحاسبية، في مكان واحد.","Accounting tools in one place."));var tools=new WrapPanel();foreach(var tool in new[]{("opening-balances","الذمم الافتتاحية","Opening balances","تفاصيل الفواتير القديمة وأعمارها","Historical invoices and aging"),("cheques","الشيكات","Cheques","مواعيد الشيكات والتحصيل والارتجاع","Due dates, clearing and bouncing"),("journal","سند قيد","Journal entry","الأرصدة الافتتاحية والقيود المحاسبية","Opening balances and journal entries"),("periods","إقفال الفترة","Period closing","إقفال السنة وإعادة فتحها","Close and reopen a financial period"),("users","حسابات مشتركة","Shared accounts","اختياري عند استخدام أكثر من شخص","Optional, for more than one person")}){if(S.User.Role!="Admin"&&tool.Item1 is "periods" or "users")continue;var b=TaskButton(T(tool.Item2,tool.Item3),T(tool.Item4,tool.Item5),tool.Item1,()=>Navigate(tool.Item1));b.Margin=new(0,0,12,12);b.Width=Math.Max(320,FontSize*19);tools.Children.Add(b);}tools.SizeChanged+=(_,e)=>{if(e.WidthChanged)foreach(Button card in tools.Children)card.MaxWidth=Math.Max(0,e.NewSize.Width-card.Margin.Right);};body.Children.Add(tools);
    }
    void PersonalProtectionSettings()
    {
        if(S.User.Role!="Admin")return;var panel=new StackPanel();panel.Children.Add(Text(T("طريقة فتح الدفتر","Opening your ledger"),22,true));panel.Children.Add(Text(T("الفتح المباشر مناسب لجهازك الشخصي. اختر رمزًا فقط إذا أردت قفل الدفتر.","Direct opening suits your personal PC. Add a code only if you want to lock the ledger."),18));panel.Children.Add(Actions(Btn(T("فتح مباشر دون رمز","Open without a code"),()=>{S.EnablePersonalMode();BuildShell();vm.Status=T("سيفتح الدفتر مباشرة في المرة القادمة.","The ledger will open directly next time.");}),Btn(T("إضافة أو تغيير رمز الدخول","Add or change unlock code"),()=>{var (w,p,finish)=Dialog(T("رمز دخول اختياري","Optional unlock code"),700);var code=new PasswordBox();var again=new PasswordBox();p.Children.Add(Field(T("رمز من 4 أحرف أو أرقام على الأقل","Code, at least 4 characters or digits"),code));p.Children.Add(Field(T("أعد كتابة الرمز","Repeat the code"),again));p.Children.Add(Btn(T("احفظ رمز الدخول","Save unlock code"),()=>{if(code.Password!=again.Password)throw new InvalidOperationException(T("الرمزان غير متطابقين.","The codes do not match."));S.SetPersonalLock(code.Password);finish();BuildShell();},true));w.ShowDialog();})));body.Children.Add(Card(panel));
    }
}
