using System.ComponentModel;
using System.Data;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;
namespace Hisab;

// The second line of a stacked record. Its fields are made once per row and follow the row through their bindings.
public sealed class RecordLine:WrapPanel
{
    public static readonly DependencyProperty FieldsProperty=DependencyProperty.Register("Fields",typeof(Func<IEnumerable<UIElement>>),typeof(RecordLine),new PropertyMetadata(null,(line,change)=>
    {
        var fields=((RecordLine)line).Children;fields.Clear();if(change.NewValue is Func<IEnumerable<UIElement>> make)foreach(var field in make())fields.Add(field);
    }));
}

public sealed partial class MainWindow
{
    sealed class HiddenWhenEmpty:IValueConverter
    {
        public object Convert(object value,Type targetType,object parameter,CultureInfo culture)=>string.IsNullOrWhiteSpace(value as string)?Visibility.Collapsed:Visibility.Visible;
        public object ConvertBack(object value,Type targetType,object parameter,CultureInfo culture)=>throw new NotSupportedException();
    }
    static readonly HashSet<string> MainFigures=["الرصيد JOD","Balance JOD","الحركة JOD","Movement JOD","رصيد الأستاذ JOD","Ledger balance JOD"];
    // The figure a report is read for: its balance or movement, the current period of a comparison, or else its last figure.
    static DataGridColumn MainFigure(DataGrid grid)
    {
        var figures=grid.Columns.Where(one=>one.SortMemberPath.EndsWith("_numeric")).ToList();string Name(DataGridColumn one)=>one.Header?.ToString()??"";
        return figures.FirstOrDefault(one=>MainFigures.Contains(Name(one)))??(Name(figures[^1]) is "الفرق JOD" or "Change JOD"?figures[0]:figures[^1]);
    }
    // Columns leave the row in this order, the lowest first. The highest one always stays.
    static int ColumnRank(DataGrid grid,DataGridColumn column,bool report)
    {
        int at=grid.Columns.IndexOf(column);bool figure=column.SortMemberPath.EndsWith("_numeric");
        if(report)return at==0?100:!figure?40-at:column==MainFigure(grid)?90:70-at;
        string path=ColumnPath(column).ToLowerInvariant();if(at==0)return path=="code"?85:100;
        return path switch
        {
            "name" or "item" or "account" or "description"=>95,
            "balance" or "amount" or "total" or "amount_text" or "amounttext" or "qty" or "quantity" or "." or "debittext" or "credittext" or "suggested"=>90-at,
            "customer" or "supplier" or "party" or "party_name" or "serial"=>75,
            "state" or "state_text" or "status"=>70,
            "available" or "date" or "due" or "due_date" or "expires" or "expected"=>60-at,
            _=>40-at
        };
    }
    DataTemplate RecordTemplate(IReadOnlyList<DataGridColumn> columns,double edge)
    {
        var line=new FrameworkElementFactory(typeof(RecordLine));line.SetValue(RecordLine.FieldsProperty,(Func<IEnumerable<UIElement>>)(()=>columns.Select(RecordField)));
        var frame=new FrameworkElementFactory(typeof(Border));frame.SetValue(Border.PaddingProperty,new Thickness(edge,0,16,4));frame.SetValue(Border.BorderThicknessProperty,new Thickness(0,0,0,1));frame.SetResourceReference(Border.BorderBrushProperty,"Brush.Divider");
        // Rows are measured without a limit, so the line is told how wide its table is.
        frame.SetBinding(WidthProperty,new Binding{Path=new PropertyPath(TableUi.RecordWidthProperty),RelativeSource=new RelativeSource(RelativeSourceMode.FindAncestor,typeof(DataGrid),1)});
        frame.AppendChild(line);return new DataTemplate{VisualTree=frame};
    }
    UIElement RecordField(DataGridColumn column)
    {
        var field=new WrapPanel{Margin=new Thickness(0,0,24,4)};
        var label=new TextBlock{Style=TableCell("",quiet:true),Margin=new Thickness(0,0,6,0)};label.Inlines.AddRange(HeadingRuns(column.Header?.ToString()??""));label.Inlines.Add(new Run(":"));field.Children.Add(label);
        if(column is DataGridBoundColumn bound)
        {
            // The style of the column brings direction, colour and weight along.
            var value=new TextBlock{Style=bound.ElementStyle,Margin=new Thickness(0),TextWrapping=TextWrapping.Wrap};value.SetBinding(TextBlock.TextProperty,bound.Binding);
            field.SetBinding(VisibilityProperty,new Binding(nameof(TextBlock.Text)){Source=value,Converter=new HiddenWhenEmpty()});field.Children.Add(value);
        }
        else if(column is DataGridTemplateColumn template){var value=new ContentPresenter{ContentTemplate=template.CellTemplate,Margin=new Thickness(-12,0,-12,0)};value.SetBinding(ContentPresenter.ContentProperty,new Binding());field.Children.Add(value);}
        return field;
    }
    // A heading without an Arabic letter, as "1–30 JOD", is one left-to-right piece.
    static IEnumerable<Run> HeadingRuns(string name)=>LatinDirection.IsLatin(name)?[new Run(name){FlowDirection=FlowDirection.LeftToRight}]:BidiText.Runs(name);
    // Names what stands on the second line, and sorts by it as a click on its heading would.
    FrameworkElement RecordHeader(DataGrid grid,IReadOnlyList<DataGridColumn> columns,double edge)
    {
        var text=new TextBlock{Foreground=muted,FontWeight=FontWeights.SemiBold,FontSize=UiTheme.Size(Resources,"Type.Label"),TextWrapping=TextWrapping.Wrap,Margin=new Thickness(edge,0,16,6)};if(TableArabic)text.Language=BidiText.Language;
        var arrows=new List<(DataGridColumn Column,Run Arrow)>();void Mark(){foreach(var (column,arrow) in arrows)arrow.Text=column.SortDirection switch{ListSortDirection.Ascending=>" ↑",ListSortDirection.Descending=>" ↓",_=>""};}
        foreach(var column in columns)
        {
            if(text.Inlines.Count>0)text.Inlines.Add(new Run(" · "));string name=column.Header?.ToString()??"";if(!grid.CanUserSortColumns){text.Inlines.AddRange(HeadingRuns(name));continue;}
            var link=new Hyperlink{Foreground=text.Foreground,TextDecorations=null};link.Inlines.AddRange(HeadingRuns(name));link.Click+=(_,_)=>{SortByColumn(grid,column);Mark();};text.Inlines.Add(link);
            var arrow=new Run();text.Inlines.Add(arrow);arrows.Add((column,arrow));
        }
        Mark();
        // A click on an ordinary heading takes the order over once the table has sorted.
        DataGridSortingEventHandler sorted=(_,_)=>grid.Dispatcher.BeginInvoke(Mark);text.Loaded+=(_,_)=>{grid.Sorting-=sorted;grid.Sorting+=sorted;Mark();};text.Unloaded+=(_,_)=>grid.Sorting-=sorted;
        return text;
    }
    static void SortByColumn(DataGrid grid,DataGridColumn column)
    {
        var direction=column.SortDirection==ListSortDirection.Ascending?ListSortDirection.Descending:ListSortDirection.Ascending;NumberColumn(grid,column.SortMemberPath);
        if(CollectionViewSource.GetDefaultView(grid.ItemsSource) is ListCollectionView{CustomSort:not null} view)view.CustomSort=null;
        foreach(var one in grid.Columns)one.SortDirection=null;grid.Items.SortDescriptions.Clear();grid.Items.SortDescriptions.Add(new SortDescription(column.SortMemberPath,direction));grid.Items.Refresh();column.SortDirection=direction;
    }
    // Figures arrive as text. The number behind them is added to the table the first time it is sorted by.
    static void NumberColumn(DataGrid grid,string path)
    {
        if(!path.EndsWith("_numeric")||grid.ItemsSource is not DataView{Table:{} table}||table.Columns.Contains(path))return;
        string field=path[..^8];table.Columns.Add(path,typeof(decimal));foreach(DataRow row in table.Rows)if(decimal.TryParse(row[field]?.ToString(),NumberStyles.Number,CultureInfo.InvariantCulture,out var value))row[path]=value;
    }
    // Hidden columns are left out of a copied row by default; a stacked record copies whole.
    static void CopyWholeRecord(object? sender,DataGridRowClipboardEventArgs e)
    {
        e.ClipboardRowContent.Clear();foreach(var column in ((DataGrid)sender!).Columns.OrderBy(column=>column.DisplayIndex))e.ClipboardRowContent.Add(new DataGridClipboardCellContent(e.Item,column,e.IsColumnHeadersRow?column.Header:column.OnCopyingCellClipboardContent(e.Item)));
    }
}
