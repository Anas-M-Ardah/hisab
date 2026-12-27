using System.Data;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Threading;
namespace Hisab;

// A ledger table. When its columns do not fit, the less important ones fold into a second line of the same row.
public sealed class LedgerGrid:DataGrid
{
    public LedgerGrid(){SetResourceReference(StyleProperty,typeof(DataGrid));}
    public IReadOnlyList<DataGridColumn> Folded{get;set;}=[];
    // The same path a click on a column heading takes, for a column whose heading is folded away.
    public void SortBy(DataGridColumn column)=>OnSorting(new(column));
    // Copying a row gives every column, folded or not, in the order of the full table.
    protected override void OnCopyingRowClipboardContent(DataGridRowClipboardEventArgs e)
    {
        base.OnCopyingRowClipboardContent(e);
        if(Folded.Count>0){e.ClipboardRowContent.Clear();foreach(var column in Columns.OrderBy(c=>c.DisplayIndex))e.ClipboardRowContent.Add(new(e.Item,column,e.IsColumnHeadersRow?column.Header:column.OnCopyingCellClipboardContent(e.Item)));}
    }
    // What a cell shows, read from the row itself, so rows that are not on screen can be measured too.
    public static string CellText(DataGridColumn column,object item)
    {
        if(CellBinding(column) is not Binding{Path.Path:string path} binding)return "";
        object? value=item;
        if(item is DataRowView row){string field=path.Trim('[',']');value=row.Row.Table.Columns.Contains(field)?row[field]:null;}
        else if(path!=".")foreach(string part in path.Split('.'))value=value?.GetType().GetProperty(part)?.GetValue(value);
        if(binding.Converter!=null)value=binding.Converter.Convert(value,typeof(string),binding.ConverterParameter,CultureInfo.InvariantCulture);
        return binding.StringFormat is string format&&value is IFormattable number?number.ToString(format,CultureInfo.InvariantCulture):value?.ToString()??"";
    }
    public static BindingBase? CellBinding(DataGridColumn column)=>(column as DataGridBoundColumn)?.Binding??column.ClipboardContentBinding;
    public static string Field(DataGridColumn column)=>(CellBinding(column) as Binding)?.Path?.Path.Trim('[',']')??"";
}

// "Label: value" inside a folded row. The label is quiet, the value wraps in full, and an empty value takes no room.
public static partial class Ledger
{
    public static readonly DependencyProperty LabelProperty=DependencyProperty.RegisterAttached("Label",typeof(string),typeof(Ledger),new PropertyMetadata(null,Pair));
    public static void SetLabel(DependencyObject target,string? value)=>target.SetValue(LabelProperty,value);
    public static string? GetLabel(DependencyObject target)=>(string?)target.GetValue(LabelProperty);
    public static readonly DependencyProperty ValueProperty=DependencyProperty.RegisterAttached("Value",typeof(string),typeof(Ledger),new PropertyMetadata(null,Pair));
    public static void SetValue(DependencyObject target,string? value)=>target.SetValue(ValueProperty,value);
    public static string? GetValue(DependencyObject target)=>(string?)target.GetValue(ValueProperty);
    static void Pair(DependencyObject target,DependencyPropertyChangedEventArgs e)
    {
        if(target is not TextBlock block)return;string label=GetLabel(block)??"",value=GetValue(block)??"";block.Visibility=value.Trim().Length==0?Visibility.Collapsed:Visibility.Visible;block.Inlines.Clear();if(value.Trim().Length==0||label.Length==0)return;
        // The colon belongs to the page's own direction, so it stands between a label like "31-60 JOD" and its figure.
        foreach(var run in Runs(label))block.Inlines.Add(run);block.Inlines.Add(new Run(":\u00A0"));
        var words=new Span();words.SetBinding(TextElement.ForegroundProperty,new Binding("Foreground"){RelativeSource=new(RelativeSourceMode.FindAncestor,typeof(DataGridRow),1)});
        foreach(var run in Runs(value))words.Inlines.Add(run);block.Inlines.Add(words);System.Windows.Automation.AutomationProperties.SetName(block,label+": "+value);
    }
    // Marks the column that carries the red margin rule.
    public static readonly DependencyProperty RuledProperty=DependencyProperty.RegisterAttached("Ruled",typeof(bool),typeof(Ledger),new PropertyMetadata(false));
}

public sealed partial class MainWindow
{
    static readonly HashSet<string> NameFields=["name","party","party_name","customer","supplier","item","account","username","Name","Item"];
    static readonly HashSet<string> MainFigures=["balance","amount","amount_text","total","available","qty","suggested","Amount","AmountText","Quantity","DebitText","CreditText","."];
    // Widths at the chosen text size: Roomy keeps dates beside their document numbers, Tight lets them wrap.
    sealed record ColumnNeed(double Roomy,double Tight,double Chrome,int Rank,bool Figure);
    // Reports name their columns in words; the first one says what the row is, and a balance or a total matters more than its parts.
    static int FoldRank(string field,string heading,int index,bool figure)
    {
        if(field!=heading&&NameFields.Contains(field)||index==0&&(field==heading||field=="Description"))return 0;
        if(field is "number" or "code" or "serial" or "Number")return 2;
        if(figure)return MainFigures.Contains(field)||new[]{"الرصيد","الإجمالي","صافي","Balance","Total","Net"}.Any(heading.StartsWith)?1:3;
        return StatusFields.Contains(field)?4:DateFields.Contains(field)||field is "Due"?5:6;
    }
    [GeneratedRegex("^رصيد (مدين|دائن)|^(Debit|Credit) balance")] private static partial Regex BalancePair();
    // The credit column that belongs to a debit column, or the other way round.
    static DataGridColumn? Twin(List<DataGridColumn> columns,DataGridColumn column)
    {
        string heading=column.Header?.ToString()??"",other=heading.Contains("مدين")?heading.Replace("مدين","دائن"):heading.Contains("دائن")?heading.Replace("دائن","مدين"):heading.Contains("Debit")?heading.Replace("Debit","Credit"):heading.Replace("Credit","Debit");
        return other==heading?null:columns.FirstOrDefault(c=>c.Header?.ToString()==other);
    }
    // Every column keeps room for its longest figure, code or word. The text may ease down by a tenth; when that is not enough, the row becomes a record.
    void FitColumns(LedgerGrid grid)
    {
        double natural=grid.FontSize,basis=0,fitted=-1,window=0;int passes=0;bool waiting=false;Dictionary<DataGridColumn,ColumnNeed>? needs=null;var trimmed=new Dictionary<DataGridColumn,double>();var styles=new Dictionary<DataGridColumn,(Style?,Style?)>();
        // Below this the letters stop easing. 14 is the smallest text the app shows in a table.
        double least=Math.Min(natural,Math.Max(14,Math.Ceiling(natural*1.8)/2));
        // A tall row can be read to its end. The account outline moves a whole account at a time until its rows become records.
        ScrollUnit Unit()=>grid.Folded.Count==0&&grid.Columns.Any(c=>string.IsNullOrEmpty(c.SortMemberPath))?ScrollUnit.Item:ScrollUnit.Pixel;
        double Wide(IEnumerable<string> texts,FontWeight weight)
        {
            var typeface=new Typeface(FontFamily,FontStyles.Normal,weight,FontStretches.Normal);double dpi=VisualTreeHelper.GetDpi(this).PixelsPerDip;
            double Exact(string t)=>new FormattedText(t,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,typeface,natural,Brushes.Black,dpi).Width;
            // The sum of the letters ranks every text cheaply; joined Arabic is narrower than its letters, so the best few are measured for real.
            var letters=new Dictionary<char,double>();double Rough(string t){double sum=0;foreach(char c in t){if(!letters.TryGetValue(c,out double width))letters[c]=width=Exact(c.ToString());sum+=width;}return sum;}
            return texts.Distinct().OrderByDescending(Rough).Take(24).Select(Exact).DefaultIfEmpty(0).Max();
        }
        static IEnumerable<string> Words(IEnumerable<string> texts)=>texts.SelectMany(t=>t.Replace(" / ","_/ ").Split(' ',StringSplitOptions.RemoveEmptyEntries));
        Dictionary<DataGridColumn,ColumnNeed> Measure()
        {
            var found=new Dictionary<DataGridColumn,ColumnNeed>();var rows=grid.Items.Cast<object>().Where(r=>r!=CollectionView.NewItemPlaceholder).ToList();var total=new TotalRowConverter();
            var weight=rows.OfType<DataRowView>().Any(r=>total.Convert(r[0],typeof(LedgerTotal),"",CultureInfo.InvariantCulture) is not LedgerTotal.None)?FontWeights.SemiBold:FontWeights.Medium;
            foreach(var column in grid.Columns)
            {
                string field=LedgerGrid.Field(column),heading=column.Header?.ToString()??"";
                // The account outline draws its own first column and knows how much room it needs.
                if(string.IsNullOrEmpty(column.SortMemberPath)){found[column]=new(0,0,column.MinWidth,0,false);continue;}
                var values=rows.Select(r=>LedgerGrid.CellText(column,r)).Where(t=>t.Length>0).ToList();bool status=StatusFields.Contains(field);
                bool figure=column.SortMemberPath.EndsWith("_numeric")||FigureFields.Contains(field)||NumericPaths.Contains(field)||values.Count>0&&!CodeFields.Contains(field)&&values.All(v=>decimal.TryParse(v,NumberStyles.Number,CultureInfo.InvariantCulture,out _));
                bool coded=values.Count>0&&values.All(t=>t.Length<=24)&&values.Count(t=>t.Any(char.IsAsciiDigit))*2>values.Count,whole=figure||status||CodeFields.Contains(field)&&values.All(t=>t.Length<=16);
                int rank=FoldRank(field,heading,column.DisplayIndex,figure);double chrome=status?42:26;
                double One(bool roomy)=>Math.Max(Wide(whole||roomy&&coded?values:Words(values),weight),Wide(HeadParts(heading,roomy),FontWeights.Medium));
                // A name is not squeezed to one word a line while there is another way to make room.
                double longest=rank==0&&!whole?Wide(values,weight):0,roomyWidth=One(true),tight=One(false);
                found[column]=new(Math.Max(roomyWidth,Math.Min(longest,natural*8)),Math.Max(tight,Math.Min(longest,natural*8)),chrome,rank,figure);
            }
            return found;
        }
        void Fit()
        {
            waiting=false;if(!grid.IsLoaded||grid.ActualWidth<100||grid.Columns.Count==0)return;
            // The page's own scrollbar comes and goes with the height of the table. Only a change wider than that may bring columns back, so the two never chase each other.
            double frame=Window.GetWindow(grid)?.ActualWidth??0;if(needs==null||frame!=window){passes=0;window=frame;}
            if(grid.ActualWidth<basis||grid.ActualWidth>=basis+32)basis=grid.ActualWidth;
            // Sharing the width anew changes the height for a moment, which can call the scrollbar back. A few passes settle it; after that columns only give way.
            if(++passes>4&&grid.ActualWidth>=fitted&&fitted==basis){Trim(grid.Columns.Where(c=>c.Visibility==Visibility.Visible).ToList());return;}
            needs??=Measure();var columns=grid.Columns.OrderBy(c=>c.DisplayIndex).ToList();var all=columns.Select(c=>needs[c]).ToList();
            double room=basis-26,chrome=all.Sum(n=>n.Chrome);double Share(Func<ColumnNeed,double> width)=>(room-chrome)/Math.Max(1,all.Sum(width));
            bool roomy=Share(n=>n.Roomy)>=1;double share=roomy?1:Share(n=>n.Tight),size=share>=1?natural:Math.Floor(natural*share*2)/2;Func<ColumnNeed,double> text=roomy?n=>n.Roomy:n=>n.Tight;
            // The cells give up a little side padding before the layout changes.
            static double Give(ColumnNeed n)=>n.Tight>0&&n.Chrome<40?8:0;
            bool narrow=size<least&&all.Sum(n=>n.Tight)*least/natural+chrome-all.Sum(Give)<=room;if(narrow)size=least;
            var fold=new List<DataGridColumn>();double cap=room*.55;
            if(size<least)
            {
                // The most important columns stay, up to the first that has no room; so a pair of figures is not split by a lucky narrow one.
                size=natural;double taken=0;var done=new HashSet<DataGridColumn>();
                double Need(DataGridColumn c){var n=needs[c];return n.Rank==0&&n.Roomy>0?Math.Min(n.Roomy+n.Chrome,cap):n.Roomy+n.Chrome;}
                // With no single balance in the table, the debit and credit balances are what the row is about.
                bool single=needs.Values.Any(n=>n.Rank==1);int Order(DataGridColumn c)=>!single&&Twin(columns,c)!=null&&BalancePair().IsMatch(c.Header.ToString()!)?1:needs[c].Rank;
                foreach(var column in columns.OrderBy(Order).ThenBy(c=>c.DisplayIndex))
                {
                    // A debit figure without its credit figure misleads, so the two stay together or move together.
                    if(done.Contains(column))continue;DataGridColumn[] unit=Twin(columns,column) is {} twin?[column,twin]:[column];double need=unit.Sum(Need);done.UnionWith(unit);
                    if(fold.Count>0||taken>0&&taken+need>room)fold.AddRange(unit);else{taken+=need;foreach(var part in unit)part.MinWidth=Math.Ceiling(Need(part));}
                }
                fold=columns.Where(fold.Contains).ToList();
            }
            else foreach(var column in columns){var n=needs[column];column.MinWidth=Math.Ceiling(text(n)*size/natural+n.Chrome-(narrow?Give(n):0));}
            if(narrow){grid.Resources["Table.Cell"]=new Thickness(8,5,8,5);grid.Resources["Table.Head"]=new Thickness(8,7,8,7);}else{grid.Resources.Remove("Table.Cell");grid.Resources.Remove("Table.Head");}
            if(grid.FontSize!=size)grid.FontSize=size;if(!fold.SequenceEqual(grid.Folded)){Fold(columns,fold);fitted=-1;}
            var shown=columns.Where(c=>c.Visibility==Visibility.Visible).ToList();
            // WPF keeps the old shares when a minimum changes; setting each share again makes it divide the width afresh.
            foreach(var (column,part) in trimmed)column.Width=new DataGridLength(part,DataGridLengthUnitType.Star);trimmed.Clear();
            var stars=shown.Where(c=>c.Width.IsStar).Select(c=>(Column:c,Part:c.Width.Value)).ToList();foreach(var (column,_) in stars)column.Width=new DataGridLength(column.MinWidth);
            foreach(var (column,part) in stars)column.Width=new DataGridLength(part,DataGridLengthUnitType.Star);
            grid.Dispatcher.BeginInvoke(()=>Trim(shown),DispatcherPriority.Background);
            // Fixed columns take their measured width once for each window width, so a column the user drags stays where it is.
            if(fitted==basis)return;fitted=basis;foreach(var column in shown.Where(c=>c.Width.IsAbsolute))column.Width=new DataGridLength(column.MinWidth+Math.Clamp(basis*.02,0,24));
        }
        // A scrollbar that appears late can leave the shares a little too wide; the columns with room to spare give that back.
        void Trim(List<DataGridColumn> columns)
        {
            if(!grid.IsLoaded||Descendants<ScrollViewer>(grid).FirstOrDefault() is not {ViewportWidth:>0} view)return;
            double over=columns.Sum(c=>c.ActualWidth)-view.ViewportWidth;if(over<.1)return;
            // All shares become fixed together: WPF hands the width given up by one column to those that still share.
            var widths=columns.Select(c=>(Column:c,Width:c.ActualWidth)).OrderByDescending(c=>c.Width-c.Column.MinWidth).ToList();
            foreach(var (column,width) in widths){double give=Math.Clamp(width-column.MinWidth,0,over);over-=give;if(column.Width.IsStar)trimmed[column]=column.Width.Value;else if(give==0)continue;column.Width=new DataGridLength(width-give);}
        }
        // Moves columns between the row and its second line. The heading row gets a second line with the same names, which sort like headings.
        void Fold(List<DataGridColumn> columns,List<DataGridColumn> fold)
        {
            grid.Folded=fold;foreach(var column in columns)column.Visibility=fold.Contains(column)?Visibility.Collapsed:Visibility.Visible;
            foreach(var (column,(cell,head)) in styles){column.CellStyle=cell;column.HeaderStyle=head;}styles.Clear();
            var first=columns.FirstOrDefault(c=>needs![c].Figure&&!fold.Contains(c));
            if(first!=null&&columns.IndexOf(first)>0&&!(bool)first.GetValue(Ledger.RuledProperty)&&columns.Any(c=>(bool)c.GetValue(Ledger.RuledProperty)&&fold.Contains(c))){styles[first]=(first.CellStyle,first.HeaderStyle);RuleBefore(first);first.ClearValue(Ledger.RuledProperty);}
            // The line between rows moves below the second line.
            grid.RowDetailsTemplate=fold.Count==0?null:RecordLine(fold);grid.RowDetailsVisibilityMode=fold.Count==0?DataGridRowDetailsVisibilityMode.Collapsed:DataGridRowDetailsVisibilityMode.Visible;
            VirtualizingPanel.SetScrollUnit(grid,Unit());
            grid.GridLinesVisibility=fold.Count==0?DataGridGridLinesVisibility.Horizontal:DataGridGridLinesVisibility.None;grid.HorizontalScrollBarVisibility=fold.Count==0?ScrollBarVisibility.Auto:ScrollBarVisibility.Disabled;
            if(grid.CurrentCell.Column is DataGridColumn current&&fold.Contains(current)&&grid.CurrentCell.Item is {} item&&item!=DependencyProperty.UnsetValue)grid.CurrentCell=new(item,columns.First(c=>!fold.Contains(c)));
            grid.ApplyTemplate();if(grid.Template.FindName("DG_ScrollViewer",grid) is not ScrollViewer view)return;view.ApplyTemplate();if(view.Template.FindName("folded",view) is not Panel more)return;
            more.Children.Clear();more.Visibility=fold.Count==0?Visibility.Collapsed:Visibility.Visible;
            foreach(var column in fold)
            {
                var words=new TextBlock{TextWrapping=TextWrapping.Wrap};Ledger.SetText(words,column.Header?.ToString());
                var button=new Button{Content=words,Style=ButtonStyle("FoldedHead"),IsEnabled=grid.CanUserSortColumns&&column.CanUserSort,Command=new RelayCommand(()=>grid.SortBy(column))};
                button.SetBinding(TagProperty,new Binding(nameof(DataGridColumn.SortDirection)){Source=column});button.SetBinding(FontSizeProperty,TableText());System.Windows.Automation.AutomationProperties.SetName(button,T("ترتيب حسب ","Sort by ")+column.Header);more.Children.Add(button);
            }
        }
        void Later(){if(waiting)return;waiting=true;grid.Dispatcher.BeginInvoke(Fit,DispatcherPriority.Loaded);}
        grid.Loaded+=(_,_)=>{VirtualizingPanel.SetScrollUnit(grid,Unit());Fit();};grid.SizeChanged+=(_,e)=>{if(e.WidthChanged)Later();};((System.Collections.Specialized.INotifyCollectionChanged)grid.Items).CollectionChanged+=(_,_)=>{needs=null;Later();};
    }
    DataTemplate RecordLine(List<DataGridColumn> fold)
    {
        var line=new FrameworkElementFactory(typeof(Border));line.SetValue(Border.BorderThicknessProperty,new Thickness(0,0,0,1));line.SetResourceReference(Border.BorderBrushProperty,"Brush.Divider");
        var pairs=new FrameworkElementFactory(typeof(WrapPanel));pairs.SetValue(MarginProperty,new Thickness(12,0,0,2));line.AppendChild(pairs);
        var quiet=new Style(typeof(TextBlock));quiet.Setters.Add(new Setter(TextBlock.ForegroundProperty,new DynamicResourceExtension("Brush.Secondary")));
        var chosen=new DataTrigger{Binding=new Binding(nameof(DataGridRow.IsSelected)){RelativeSource=new(RelativeSourceMode.FindAncestor,typeof(DataGridRow),1)},Value=true};chosen.Setters.Add(new Setter(TextBlock.ForegroundProperty,new DynamicResourceExtension("Brush.SelectionText")));quiet.Triggers.Add(chosen);
        foreach(var column in fold)
        {
            var pair=new FrameworkElementFactory(typeof(TextBlock));pair.SetValue(StyleProperty,quiet);pair.SetValue(TextBlock.TextWrappingProperty,TextWrapping.Wrap);pair.SetValue(MarginProperty,new Thickness(0,0,24,6));pair.SetValue(Typography.NumeralAlignmentProperty,FontNumeralAlignment.Tabular);
            pair.SetValue(Ledger.LabelProperty,column.Header?.ToString());pair.SetBinding(Ledger.ValueProperty,LedgerGrid.CellBinding(column)!);pairs.AppendChild(pair);
        }
        return new(){VisualTree=line};
    }
}
