using System.Data;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
namespace Hisab;

// Layout helpers for the Daftar design. Nothing here reads or writes the ledger.
public sealed partial class MainWindow
{
    double TypeSize(string key)=>(double)Resources["Type."+key];
    Style ButtonStyle(string key)=>(Style)FindResource(key);
    bool IsPrimary(Button button)=>button.Style==ButtonStyle("PrimaryButton");
    // Cancelling, removing and reversing are the only commands shown in red.
    Button Danger(Button button){button.Style=ButtonStyle("DangerButton");return button;}
    Button Quiet(Button button){button.Style=ButtonStyle(button.Style==ButtonStyle("DangerButton")?"QuietDangerButton":"QuietButton");return button;}
    // Commands for the selected row, joined to the top of the table they act on.
    Border CommandStrip(params Button[] buttons)
    {
        var row=new WrapPanel();foreach(var button in buttons){button.Margin=new(0);row.Children.Add(Quiet(button));}
        var strip=new Border{Tag="commands",BorderThickness=new(1,1,1,0),Margin=new(0,8,0,0),Child=row};strip.SetResourceReference(Border.BackgroundProperty,"Brush.Surface");strip.SetResourceReference(Border.BorderBrushProperty,"Brush.Divider");return strip;
    }
    static bool IsCommandStrip(Border border)=>border.Tag is "commands";
    // Figures share the physical right edge in both languages; headers follow them.
    HorizontalAlignment FigureEdge=>vm.Arabic?HorizontalAlignment.Left:HorizontalAlignment.Right;
    static readonly HashSet<string> CodeFields=["code","number","date","due_date","expires","created","start","end","expected","quote","invoice","reference","original","due","serial","document","barcode","received","voucher","supplier_warranty","customer_warranty"];
    static readonly HashSet<string> DateFields=["date","due_date","expires","start","end","expected","original","due","received"];
    static readonly HashSet<string> FigureFields=["balance","own","amount","price","qty","reserved","available","incoming","outgoing","amount_text","total","size","onorder","suggested","expected_qty"];
    static readonly HashSet<string> StatusFields=["state","state_text","status"];
    // The red margin rule stands once per table, in front of the first figures.
    void RuleBefore(DataGridColumn column)
    {
        var cell=new Style(typeof(DataGridCell),column.CellStyle??(Style)FindResource(typeof(DataGridCell)));cell.Setters.Add(new Setter(Ledger.MarginProperty,true));column.CellStyle=cell;
        var header=new Style(typeof(DataGridColumnHeader),column.HeaderStyle??(Style)FindResource(typeof(DataGridColumnHeader)));header.Setters.Add(new Setter(Ledger.MarginProperty,true));column.HeaderStyle=header;
    }
    void RuleTotals(DataGrid grid,DataTable table)
    {
        if(table.Columns.Count<2)return;var tone=new TotalRowConverter();Binding Label()=>new("["+table.Columns[0].ColumnName+"]"){Converter=tone};
        var row=new Style(typeof(DataGridRow),(Style)FindResource(typeof(DataGridRow)));foreach(var kind in new[]{LedgerTotal.Result,LedgerTotal.Final}){var strong=new DataTrigger{Binding=Label(),Value=kind};strong.Setters.Add(new Setter(FontWeightProperty,FontWeights.SemiBold));row.Triggers.Add(strong);}grid.RowStyle=row;
        foreach(var column in grid.Columns.Where(c=>c.SortMemberPath.EndsWith("_numeric")))
        {
            var cell=new Style(typeof(DataGridCell),column.CellStyle??(Style)FindResource(typeof(DataGridCell)));
            foreach(var kind in new[]{LedgerTotal.Result,LedgerTotal.Final}){var rule=new DataTrigger{Binding=Label(),Value=kind};rule.Setters.Add(new Setter(Ledger.TotalProperty,kind));cell.Triggers.Add(rule);}
            // A total row can leave a column empty; no figure, no rule.
            var blank=new DataTrigger{Binding=new Binding("["+column.SortMemberPath[..^8]+"]"),Value=""};blank.Setters.Add(new Setter(Ledger.TotalProperty,LedgerTotal.None));cell.Triggers.Add(blank);
            column.CellStyle=cell;
        }
    }
    // Report columns share the width by how long their words are; figures need one share each.
    static void FitWords(DataGrid grid,DataTable table)
    {
        for(int i=0;i<grid.Columns.Count&&i<table.Columns.Count;i++)
        {
            if(grid.Columns[i].SortMemberPath.EndsWith("_numeric"))continue;
            double longest=table.Rows.Cast<DataRow>().Take(200).Select(r=>r[i]?.ToString()?.Length??0).DefaultIfEmpty(0).Max();grid.Columns[i].Width=new DataGridLength(Math.Clamp(longest/9,i==0?2:1,4),DataGridLengthUnitType.Star);
        }
    }
    // Section tabs on the binding; the pages of the open section on the paper line beneath it.
    readonly List<(Button Tab,WrapPanel Pages,string[] Routes)> sections=[];
    StackPanel? ledgerName;
    System.Windows.Controls.Grid? homeTop;
    void BuildSections(Panel tabs,Panel pages)
    {
        sections.Clear();
        foreach(var (ar,en,routes) in new (string,string,(string Route,string Ar,string En)[])[]
        {
            ("","",[("home","الرئيسية","Home")]),
            ("","",[("invoices","الفواتير والمستندات","Documents")]),
            ("المبيعات","Sales",[("quotes","عروض الأسعار","Quotations"),("reservations","حجوزات المخزون","Reservations"),("warranties","الضمان والاستبدال","Warranties & exchanges")]),
            ("المشتريات والمخزون","Purchasing & stock",[("purchasing","المشتريات","Purchasing"),("items","الأصناف والمخزون","Items & stock"),("inventory","إدارة المخزون","Inventory management")]),
            ("الحسابات","Accounts",[("accounts","دليل الحسابات","Accounts"),("cheques","الشيكات","Cheques")]),
            ("","",[("reports","التقارير","Reports")]),
            ("أدوات إضافية","More tools",[("tools","أدوات إضافية","More tools"),("backup","النسخ الاحتياطي","Backups")]),
        })
        {
            var row=new WrapPanel{Visibility=Visibility.Collapsed};Button tab;
            if(routes.Length==1)tab=NavButton(routes[0].Route,T(routes[0].Ar,routes[0].En));
            else{tab=Btn(T(ar,en),()=>Navigate(routes[0].Route));foreach(var page in routes){var button=NavButton(page.Route,T(page.Ar,page.En));button.Style=ButtonStyle("NavPage");row.Children.Add(button);}}
            tab.Style=ButtonStyle("NavTab");tabs.Children.Add(tab);pages.Children.Add(row);sections.Add((tab,row,routes.Select(r=>r.Route).ToArray()));
        }
    }
    void ShowCurrent(string route)
    {
        string page=route switch{"organize-accounts"=>"accounts","item-history" or "excel-import"=>"items","opening-balances" or "journal" or "periods" or "users"=>"tools",_=>route};
        foreach(var entry in navigation)Ledger.SetCurrent(entry.Value,entry.Key==page);
        foreach(var (tab,pages,routes) in sections){bool open=routes.Contains(page);Ledger.SetCurrent(tab,open);pages.Visibility=open&&routes.Length>1?Visibility.Visible:Visibility.Collapsed;}
    }
    // A small ruled statement: words, the red rule, then figures.
    System.Windows.Controls.Grid StatementSheet(string words,string figures)
    {
        var sheet=new System.Windows.Controls.Grid();sheet.ColumnDefinitions.Add(new());sheet.ColumnDefinitions.Add(new(){Width=GridLength.Auto});StatementRow(sheet,words,figures,true);return sheet;
    }
    void StatementRow(System.Windows.Controls.Grid sheet,string words,string figures,bool head=false)
    {
        int row=sheet.RowDefinitions.Count;sheet.RowDefinitions.Add(new(){Height=GridLength.Auto});
        var label=new TextBlock{Text=words,TextWrapping=TextWrapping.Wrap,VerticalAlignment=VerticalAlignment.Center};
        var figure=new TextBlock{Text=figures,TextAlignment=TextAlignment.Right,MinWidth=TypeSize("Body")*8,VerticalAlignment=VerticalAlignment.Center,FontWeight=FontWeights.SemiBold,FlowDirection=FlowDirection.LeftToRight};
        if(head){label.FontSize=figure.FontSize=TypeSize("Label");label.FontWeight=FontWeights.SemiBold;label.Foreground=figure.Foreground=muted;}else figure.FontSize=TypeSize("Section");
        foreach(var (text,column) in new[]{(label,0),(figure,1)})
        {
            var cell=new Border{Child=text,Padding=new(14,head?5:8,14,head?5:8),BorderThickness=new(0,0,0,1),BorderBrush=UiTheme.Brush(Resources,"Brush.Divider"),Background=UiTheme.Brush(Resources,head?"Brush.Head":"Brush.Surface")};
            System.Windows.Controls.Grid.SetRow(cell,row);System.Windows.Controls.Grid.SetColumn(cell,column);sheet.Children.Add(cell);
        }
        var rule=new Border{Width=1,HorizontalAlignment=HorizontalAlignment.Left,Background=UiTheme.Brush(Resources,"Brush.Rule")};System.Windows.Controls.Grid.SetRow(rule,row);System.Windows.Controls.Grid.SetColumn(rule,1);sheet.Children.Add(rule);
    }
    // One line of an index: the name, what it is for, and an arrow that points in reading direction.
    Button IndexRow(string title,string hint,Action action)
    {
        var button=Btn(title,action);button.HorizontalAlignment=HorizontalAlignment.Stretch;button.HorizontalContentAlignment=HorizontalAlignment.Stretch;button.BorderThickness=new(0,0,0,1);button.BorderBrush=UiTheme.Brush(Resources,"Brush.Divider");button.Padding=new(16,10,16,10);button.FocusVisualStyle=ButtonFocusInside;
        var line=new DockPanel();var arrow=new System.Windows.Shapes.Path{Data=System.Windows.Media.Geometry.Parse("M 0 0 L 6 6 L 0 12"),Stroke=accent,StrokeThickness=2,Width=8,Height=12,Stretch=System.Windows.Media.Stretch.Uniform,VerticalAlignment=VerticalAlignment.Center};DockPanel.SetDock(arrow,Dock.Right);line.Children.Add(arrow);
        line.Children.Add(new TextBlock{Text=title,FontWeight=FontWeights.SemiBold,Foreground=accent,Width=TypeSize("Body")*14,TextWrapping=TextWrapping.Wrap,VerticalAlignment=VerticalAlignment.Center});line.Children.Add(new TextBlock{Text=hint,Foreground=muted,TextWrapping=TextWrapping.Wrap,Margin=new(0,0,16,0),VerticalAlignment=VerticalAlignment.Center});button.Content=line;return button;
    }
    Style ButtonFocusInside=>(Style)FindResource("FocusRingInside");
    // The report is run beside its filters; everything that acts on the finished report sits on one quiet line.
    WrapPanel ReportCommands(Panel filters,Button run,params Button[] commands)
    {
        run.VerticalAlignment=VerticalAlignment.Bottom;run.Margin=new(0,0,0,12);filters.Children.Add(run);return QuietLine(commands);
    }
    // Secondary commands of a page on one line; the words, not the padding, start at the page edge.
    WrapPanel QuietLine(params Button[] commands)
    {
        var line=Actions(commands);line.Margin=new(-14,0,0,8);foreach(var command in commands){Quiet(command);command.Margin=new(0);}return line;
    }
    // Gathers the commands that close a form, so every form ends the same way: cancel, other commands, then the primary outermost.
    LedgerFooter? FormFooter(StackPanel fields)
    {
        var found=new List<Button>();
        while(fields.Children.Count>0)
        {
            var last=fields.Children[^1];
            if(last is Button button){fields.Children.Remove(button);found.Insert(0,button);}
            else if(last is WrapPanel row&&row.Children.Count>0&&row.Children.Cast<UIElement>().All(c=>c is Button)){var group=row.Children.OfType<Button>().ToList();row.Children.Clear();fields.Children.Remove(row);found.InsertRange(0,group);}
            else break;
        }
        if(found.Count==0&&fields.Children.OfType<Button>().LastOrDefault() is Button submit){fields.Children.Remove(submit);found.Add(submit);}
        string close=T("إغلاق","Close");
        LedgerTotals? totals=null;if(fields.Children.Count>0&&fields.Children[^1] is LedgerTotals block){totals=block;fields.Children.Remove(totals);}
        return new LedgerFooter(totals,found.OrderBy(b=>IsPrimary(b)?2:b.Content?.ToString()==close?0:1));
    }
}
