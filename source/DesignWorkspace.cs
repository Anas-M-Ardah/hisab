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
    // The line total is worked out for display and is not a field of the line, so sorting by it needs its own comparison.
    static void SortByLineTotal(DataGrid grid)
    {
        grid.Sorting+=(_,e)=>
        {
            if(CollectionViewSource.GetDefaultView(grid.ItemsSource) is not ListCollectionView view)return;
            if(e.Column.SortMemberPath!="LineTotal"){view.CustomSort=null;return;}
            e.Handled=true;bool down=e.Column.SortDirection==System.ComponentModel.ListSortDirection.Ascending;foreach(var column in grid.Columns)column.SortDirection=null;
            e.Column.SortDirection=down?System.ComponentModel.ListSortDirection.Descending:System.ComponentModel.ListSortDirection.Ascending;
            view.CustomSort=Comparer<InvoiceLine>.Create((a,b)=>LineTotalConverter.Total(a).CompareTo(LineTotalConverter.Total(b))*(down?-1:1));
        };
    }
    // The red margin rule stands once per table, in front of the first figures.
    void RuleBefore(DataGridColumn column)
    {
        var cell=new Style(typeof(DataGridCell),column.CellStyle??(Style)FindResource(typeof(DataGridCell)));cell.Setters.Add(new Setter(Ledger.MarginProperty,true));column.CellStyle=cell;
        var header=new Style(typeof(DataGridColumnHeader),column.HeaderStyle??(Style)FindResource(typeof(DataGridColumnHeader)));header.Setters.Add(new Setter(Ledger.MarginProperty,true));column.HeaderStyle=header;
    }
    // Statements mark their computed lines with these words in the second column. Where every line is computed, none of them needs to stand out.
    static readonly string[] subtotalMarks=["إجمالي / نتيجة","Total / result"];
    static bool HasSubtotals(IEnumerable<string> marks){var all=marks.Where(m=>m.Length>0).ToList();return all.Any(subtotalMarks.Contains)&&!all.All(subtotalMarks.Contains);}
    void RuleTotals(DataGrid grid,DataTable table)
    {
        if(table.Columns.Count<2)return;var tone=new TotalRowConverter();Binding Label()=>new("["+table.Columns[0].ColumnName+"]"){Converter=tone};
        var row=new Style(typeof(DataGridRow),(Style)FindResource(typeof(DataGridRow)));
        // A subtotal stands out from its accounts, but less than a ruled result.
        if(HasSubtotals(table.Rows.Cast<DataRow>().Select(r=>r[1]?.ToString()??"")))foreach(string mark in subtotalMarks){var middle=new DataTrigger{Binding=new Binding("["+table.Columns[1].ColumnName+"]"),Value=mark};middle.Setters.Add(new Setter(FontWeightProperty,FontWeights.Medium));row.Triggers.Add(middle);}
        foreach(var kind in new[]{LedgerTotal.Result,LedgerTotal.Final}){var strong=new DataTrigger{Binding=Label(),Value=kind};strong.Setters.Add(new Setter(FontWeightProperty,FontWeights.SemiBold));row.Triggers.Add(strong);}grid.RowStyle=row;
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
            double longest=table.Rows.Cast<DataRow>().Select(r=>r[i]?.ToString()?.Length??0).DefaultIfEmpty(0).Max();grid.Columns[i].Width=new DataGridLength(Math.Clamp(longest/9,i==0?2:1,3),DataGridLengthUnitType.Star);
        }
    }
    // A saved report names its columns in words, so a column counts as figures when everything written in it is a number.
    static void FigureColumn(DataGridColumn column,Style text,DataTable table,bool arabic)
    {
        var values=table.Rows.Cast<DataRow>().Select(r=>r[column.SortMemberPath]?.ToString()??"").Where(v=>v.Length>0).ToList();
        if(values.Count==0||!values.All(v=>decimal.TryParse(v,System.Globalization.NumberStyles.Number,System.Globalization.CultureInfo.InvariantCulture,out _)))return;
        text.Setters.Add(new Setter(FrameworkElement.FlowDirectionProperty,FlowDirection.LeftToRight));text.Setters.Add(new Setter(TextBlock.TextAlignmentProperty,TextAlignment.Right));
        var header=new Style(typeof(DataGridColumnHeader),column.HeaderStyle);header.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty,arabic?HorizontalAlignment.Left:HorizontalAlignment.Right));column.HeaderStyle=header;
    }
    // A heading that names a period breaks once, after the arrow, wherever there is room for that.
    static string[] HeadParts(string heading,bool roomy)
    {
        int arrow=roomy?heading.IndexOf('→'):-1;return arrow<0?heading.Replace(" →","_→").Split(' ',StringSplitOptions.RemoveEmptyEntries).DefaultIfEmpty("").ToArray():[heading[..(arrow+1)].Trim(),heading[(arrow+1)..].Trim()];
    }
    // Headings and status words follow the text size of the table they stand in.
    static Binding TableText()=>new("FontSize"){RelativeSource=new RelativeSource(RelativeSourceMode.FindAncestor,typeof(DataGrid),1)};
    // Every column keeps room for its longest figure, code or word. When a large text size leaves too little, this table's text eases down, never below 14.
    void FitColumns(DataGrid grid)
    {
        double natural=grid.FontSize,fitted=-1;bool waiting=false;var trimmed=new Dictionary<DataGridColumn,double>();
        double Wide(IEnumerable<string> texts,FontWeight weight)
        {
            var typeface=new System.Windows.Media.Typeface(FontFamily,FontStyles.Normal,weight,FontStretches.Normal);double dpi=System.Windows.Media.VisualTreeHelper.GetDpi(this).PixelsPerDip;
            double Exact(string t)=>new System.Windows.Media.FormattedText(t,System.Globalization.CultureInfo.InvariantCulture,FlowDirection.LeftToRight,typeface,natural,System.Windows.Media.Brushes.Black,dpi).Width;
            // The sum of the letters ranks every text cheaply; joined Arabic is narrower than its letters, so the best few are measured for real.
            var letters=new Dictionary<char,double>();double Rough(string t){double sum=0;foreach(char c in t){if(!letters.TryGetValue(c,out double width))letters[c]=width=Exact(c.ToString());sum+=width;}return sum;}
            return texts.Distinct().OrderByDescending(Rough).Take(24).Select(Exact).DefaultIfEmpty(0).Max();
        }
        static IEnumerable<string> Words(IEnumerable<string> texts)=>texts.SelectMany(t=>t.Replace(" / ","_/ ").Split(' ',StringSplitOptions.RemoveEmptyEntries));
        void Fit()
        {
            waiting=false;if(!grid.IsLoaded||grid.ActualWidth<100)return;
            var columns=grid.Columns.Where(c=>c.Visibility==Visibility.Visible).ToList();
            var rows=grid.Items.OfType<DataRowView>().ToList();var texts=new double[columns.Count];var chrome=new double[columns.Count];
            var total=new TotalRowConverter();var weight=rows.Any(r=>total.Convert(r[0],typeof(LedgerTotal),"",System.Globalization.CultureInfo.InvariantCulture) is not LedgerTotal.None)?FontWeights.SemiBold:FontWeights.Medium;
            // First with dates beside their document numbers and periods on two lines; when that does not fit, those may wrap as well.
            void Measure(bool roomy){for(int i=0;i<columns.Count;i++)
            {
                // The account outline draws its own first column and knows how much room it needs.
                string path=columns[i].SortMemberPath;if(string.IsNullOrEmpty(path)){chrome[i]=columns[i].MinWidth;continue;}bool numeric=path.EndsWith("_numeric");string field=numeric?path[..^8]:path;
                var values=rows.Count>0&&rows[0].Row.Table.Columns.Contains(field)?rows.Select(r=>r[field]?.ToString()??"").Where(t=>t.Length>0).ToList():[];
                bool whole=numeric||FigureFields.Contains(field)||StatusFields.Contains(field)||CodeFields.Contains(field)&&values.All(t=>t.Length<=16)||roomy&&values.Count>0&&values.All(t=>t.Length<=24)&&values.Count(t=>t.Any(char.IsAsciiDigit))*2>values.Count;
                texts[i]=Math.Max(Wide(whole?values:Words(values),weight),Wide(HeadParts(columns[i].Header?.ToString()??"",roomy),FontWeights.Medium));chrome[i]=StatusFields.Contains(field)?42:26;
            }}
            double Share()=>(grid.ActualWidth-26-chrome.Sum())/Math.Max(1,texts.Sum());
            Measure(true);if(Share()<1)Measure(false);double share=Share(),size=share>=1?natural:Math.Max(Math.Min(14,natural),Math.Floor(natural*share*2)/2);
            // At the smallest text the cells give up a little side padding before the table scrolls sideways.
            if(texts.Sum()*size/natural+chrome.Sum()>grid.ActualWidth-26){grid.Resources["Table.Cell"]=new Thickness(8,5,8,5);grid.Resources["Table.Head"]=new Thickness(8,7,8,7);for(int i=0;i<columns.Count;i++)if(!string.IsNullOrEmpty(columns[i].SortMemberPath))chrome[i]-=8;}
            else{grid.Resources.Remove("Table.Cell");grid.Resources.Remove("Table.Head");}
            if(grid.FontSize!=size)grid.FontSize=size;for(int i=0;i<columns.Count;i++)columns[i].MinWidth=Math.Ceiling(texts[i]*size/natural+chrome[i]);
            // WPF keeps the old shares when a minimum changes; setting each share again makes it divide the width afresh.
            foreach(var (column,part) in trimmed)column.Width=new DataGridLength(part,DataGridLengthUnitType.Star);trimmed.Clear();
            var stars=columns.Where(c=>c.Width.IsStar).Select(c=>(Column:c,Part:c.Width.Value)).ToList();foreach(var (column,_) in stars)column.Width=new DataGridLength(column.MinWidth);
            foreach(var (column,part) in stars)column.Width=new DataGridLength(part,DataGridLengthUnitType.Star);
            grid.Dispatcher.BeginInvoke(()=>Trim(columns),System.Windows.Threading.DispatcherPriority.Background);
            // Fixed columns take their measured width once for each window width, so a column the user drags stays where it is.
            if(fitted==grid.ActualWidth)return;fitted=grid.ActualWidth;foreach(var column in columns.Where(c=>c.Width.IsAbsolute))column.Width=new DataGridLength(column.MinWidth+Math.Clamp(grid.ActualWidth*.02,0,24));
        }
        // A scrollbar that appears late can leave the shares a little too wide; the columns with room to spare give that back.
        void Trim(List<DataGridColumn> columns)
        {
            if(!grid.IsLoaded||Descendants<ScrollViewer>(grid).FirstOrDefault() is not {ViewportWidth:>0} view)return;
            // Minimum widths beyond the table's edge need the sideways scrollbar, whatever was decided before they were known.
            if(grid.HorizontalScrollBarVisibility==ScrollBarVisibility.Disabled&&columns.Sum(c=>c.MinWidth)>view.ViewportWidth+1){grid.HorizontalScrollBarVisibility=ScrollBarVisibility.Auto;grid.MaxHeight+=14;return;}
            double over=columns.Sum(c=>c.ActualWidth)-view.ViewportWidth;if(over<1)return;
            // All shares become fixed together: WPF hands the width given up by one column to those that still share.
            var widths=columns.Select(c=>(Column:c,Width:c.ActualWidth)).OrderByDescending(c=>c.Width-c.Column.MinWidth).ToList();
            foreach(var (column,width) in widths){double give=Math.Clamp(width-column.MinWidth,0,over);over-=give;if(column.Width.IsStar)trimmed[column]=column.Width.Value;else if(give==0)continue;column.Width=new DataGridLength(width-give);}
        }
        void Later(){if(waiting)return;waiting=true;grid.Dispatcher.BeginInvoke(Fit,System.Windows.Threading.DispatcherPriority.Loaded);}
        grid.Loaded+=(_,_)=>Fit();grid.SizeChanged+=(_,e)=>{if(e.WidthChanged)Later();};((System.Collections.Specialized.INotifyCollectionChanged)grid.Items).CollectionChanged+=(_,_)=>Later();
    }
    // A report uses the window down to its last whole row, and scrolls sideways only when its columns really do not fit.
    void FitRows(DataGrid grid)
    {
        bool fitting=false;
        void Fit()
        {
            if(fitting||!grid.IsLoaded||!contentViewport.IsAncestorOf(grid)||grid.Items.Count==0)return;fitting=true;
            try
            {
                grid.HorizontalScrollBarVisibility=grid.Columns.Sum(c=>c.MinWidth)+16<grid.ActualWidth?ScrollBarVisibility.Disabled:ScrollBarVisibility.Auto;
                // Only the page margin stays free beneath the last row.
                grid.Margin=new(0);double line=(double)Resources["Row.Height"],top=grid.TranslatePoint(new(0,0),contentViewport).Y+contentViewport.VerticalOffset,room=Math.Max(line*5,contentViewport.ViewportHeight-top-body.Margin.Bottom);
                // When only a few rows would be left over, all of them are shown and the page itself scrolls.
                if(grid.Items.Count<=30){grid.MaxHeight=double.PositiveInfinity;grid.UpdateLayout();if(grid.ActualHeight<=room+line*3.5)return;}
                grid.MaxHeight=room;grid.UpdateLayout();if(grid.ItemContainerGenerator.ContainerFromIndex(0) is not DataGridRow first)return;
                double used=first.TranslatePoint(new(0,0),grid).Y;int row=0;
                for(;row<grid.Items.Count&&grid.ItemContainerGenerator.ContainerFromIndex(row) is DataGridRow next&&used+next.ActualHeight+1<=room;row++)used+=next.ActualHeight;
                if(row>0&&grid.HorizontalScrollBarVisibility==ScrollBarVisibility.Disabled)grid.MaxHeight=used+1;
            }
            finally{fitting=false;}
        }
        // Headings can still wrap once the columns have their final widths, so the rows are counted after that.
        void Settle(){Fit();grid.Dispatcher.BeginInvoke(Fit,System.Windows.Threading.DispatcherPriority.Background);}
        void Resized(object sender,SizeChangedEventArgs e)=>Settle();
        grid.Loaded+=(_,_)=>{Settle();workspaceViewport.SizeChanged-=Resized;workspaceViewport.SizeChanged+=Resized;};grid.Unloaded+=(_,_)=>workspaceViewport.SizeChanged-=Resized;
    }
    // Section tabs on the binding; the pages of the open section on the paper line beneath it.
    readonly List<(Button Tab,WrapPanel Pages,string[] Routes)> sections=[];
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
        run.VerticalAlignment=VerticalAlignment.Bottom;run.Margin=new(0,0,0,12);filters.Children.Add(run);
        // The report list gives up some width before the button would fall to a line of its own.
        var list=(FrameworkElement)filters.Children[0];double full=list.Width,least=TypeSize("Body")*15;
        filters.SizeChanged+=(_,e)=>{if(!e.WidthChanged)return;run.Measure(new(double.PositiveInfinity,double.PositiveInfinity));double left=e.NewSize.Width-((FrameworkElement)filters.Children[1]).Width-run.DesiredSize.Width-list.Margin.Right-2;list.Width=left>=least?Math.Min(full,left):full;};
        return QuietLine(commands);
    }
    // Secondary commands of a page on one line; the words, not the padding, start at the page edge.
    WrapPanel QuietLine(params Button[] commands)
    {
        var line=Actions(commands);line.Margin=new(-10,0,0,8);foreach(var command in commands){Quiet(command);command.Margin=new(0);command.Padding=new(10,4,10,4);}return line;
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
