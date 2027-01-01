using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;
namespace Hisab;

// Values the table templates in Theme.xaml read from their owner.
public static class TableUi
{
    public static readonly DependencyProperty CornerProperty=DependencyProperty.RegisterAttached("Corner",typeof(CornerRadius),typeof(TableUi),new PropertyMetadata(new CornerRadius(0)));
    public static CornerRadius GetCorner(DependencyObject target)=>(CornerRadius)target.GetValue(CornerProperty);
    public static void SetCorner(DependencyObject target,CornerRadius value)=>target.SetValue(CornerProperty,value);
    public static readonly DependencyProperty EmptyTextProperty=DependencyProperty.RegisterAttached("EmptyText",typeof(string),typeof(TableUi),new PropertyMetadata(""));
    public static string GetEmptyText(DependencyObject target)=>(string)target.GetValue(EmptyTextProperty);
    public static void SetEmptyText(DependencyObject target,string value)=>target.SetValue(EmptyTextProperty,value);
    // Set on a column and read by its cells: the space around the text, and whether a code wraps.
    public static readonly DependencyProperty EdgesProperty=DependencyProperty.RegisterAttached("Edges",typeof(Thickness),typeof(TableUi),new PropertyMetadata(new Thickness(12,4,12,4)));
    public static Thickness GetEdges(DependencyObject target)=>(Thickness)target.GetValue(EdgesProperty);
    public static void SetEdges(DependencyObject target,Thickness value)=>target.SetValue(EdgesProperty,value);
    public static readonly DependencyProperty WrappingProperty=DependencyProperty.RegisterAttached("Wrapping",typeof(TextWrapping),typeof(TableUi),new PropertyMetadata(TextWrapping.NoWrap));
    public static TextWrapping GetWrapping(DependencyObject target)=>(TextWrapping)target.GetValue(WrappingProperty);
    public static void SetWrapping(DependencyObject target,TextWrapping value)=>target.SetValue(WrappingProperty,value);
    // For a stacked record: the width of its second line, and the headings that stand on it.
    public static readonly DependencyProperty RecordWidthProperty=DependencyProperty.RegisterAttached("RecordWidth",typeof(double),typeof(TableUi),new PropertyMetadata(double.NaN));
    public static double GetRecordWidth(DependencyObject target)=>(double)target.GetValue(RecordWidthProperty);
    public static void SetRecordWidth(DependencyObject target,double value)=>target.SetValue(RecordWidthProperty,value);
    public static readonly DependencyProperty RecordHeaderProperty=DependencyProperty.RegisterAttached("RecordHeader",typeof(FrameworkElement),typeof(TableUi));
    public static FrameworkElement? GetRecordHeader(DependencyObject target)=>(FrameworkElement?)target.GetValue(RecordHeaderProperty);
    public static void SetRecordHeader(DependencyObject target,FrameworkElement? value)=>target.SetValue(RecordHeaderProperty,value);
}

// Maps the status words the screens already show to a tone; an unknown word stays neutral.
public sealed class StatusTone(ResourceDictionary resources,bool tint):IValueConverter
{
    static readonly Dictionary<string,string> Tones=new()
    {
        ["ساري"]="Success",["Reversed"]="Danger",["محفوظ"]="Success",["Posted"]="Success",["مقبول"]="Success",["Accepted"]="Success",["نشط"]="Success",["Active"]="Success",["تم البيع"]="Success",["Fulfilled"]="Success",["محصل / مصروف"]="Success",["Cleared"]="Success",["جديد"]="Success",["New"]="Success",["مستلم"]="Success",["Received"]="Success",["Completed"]="Success",
        ["قيد الانتظار"]="Warning",["Pending"]="Warning",["مفتوح"]="Warning",["Open"]="Warning",["لدى المورد"]="Warning",["At supplier"]="Warning",["مستلم جزئيًا"]="Warning",["Partly received"]="Warning",
        ["ملغى"]="Danger",["Cancelled"]="Danger",["ملغى بعد الحفظ"]="Danger",["مرتجع"]="Danger",["Bounced"]="Danger",["مرفوض"]="Danger",["Declined"]="Danger",["منتهي الصلاحية"]="Danger",["منتهي"]="Danger",["Expired"]="Danger",["خطأ"]="Danger",["Error"]="Danger",
        ["مرسل"]="Info",["Sent"]="Info",["محول لفاتورة"]="Info",["Converted"]="Info",["رصيد افتتاحي"]="Info",["Opening stock"]="Info",["تم الاستبدال"]="Info",["Replaced"]="Info",["معتمد"]="Info",["Issued"]="Info",["تحديد النوع"]="Info",["Set type"]="Info"
    };
    public static string For(string? word)=>word!=null&&Tones.TryGetValue(word,out var tone)?tone:"Neutral";
    public object Convert(object value,Type targetType,object parameter,CultureInfo culture)=>UiTheme.Brush(resources,"Brush."+For(value?.ToString())+(tint?"Tint":""));
    public object ConvertBack(object value,Type targetType,object parameter,CultureInfo culture)=>throw new NotSupportedException();
}

// Text without an Arabic letter reads and trims left to right, even inside the Arabic interface.
public sealed class LatinDirection:IValueConverter
{
    public static readonly LatinDirection Instance=new();
    public static bool IsLatin(string? text)=>!string.IsNullOrEmpty(text)&&!text.Any(c=>c is >='\u0590' and <='\u08FF');
    public object Convert(object value,Type targetType,object parameter,CultureInfo culture)
    {
        bool latin=IsLatin(value?.ToString());
        return targetType==typeof(TextAlignment)?latin?TextAlignment.Right:TextAlignment.Left:latin?FlowDirection.LeftToRight:FlowDirection.RightToLeft;
    }
    public object ConvertBack(object value,Type targetType,object parameter,CultureInfo culture)=>throw new NotSupportedException();
}

// Finds the rows of a report that hold a total, from what its rows already say. Screen and paper share this rule.
public sealed class ReportTotal:IValueConverter
{
    static bool IsTotal(string first)=>first.StartsWith("الإجمالي")||first.StartsWith("إجمالي")||first.StartsWith("مجموع")||first.StartsWith("Total");
    static bool IsResult(string section)=>section is "إجمالي / نتيجة" or "Total / result";
    static bool IsNet(string first)=>IsTotal(first)||first.StartsWith("صافي")||first.StartsWith("Net ")||first is "النقدية آخر الفترة" or "Closing cash";
    public static HashSet<int> Rows(IReadOnlyList<List<string>> rows)
    {
        string Cell(int row,int column)=>column<rows[row].Count?rows[row][column]:"";var all=Enumerable.Range(0,rows.Count).ToList();
        // Totals close an ordinary report, so only its last rows can carry the emphasis. A statement marks its result rows itself,
        // and where every row is a result (cash flow) only the net and closing lines stand out. A row without a section is its warning.
        if(!all.Any(row=>IsResult(Cell(row,1))))return all.Where(row=>row>=rows.Count-3&&IsTotal(Cell(row,0))).ToHashSet();
        bool everyRow=all.All(row=>IsResult(Cell(row,1))||Cell(row,1)=="");
        return all.Where(row=>Cell(row,1)==""||IsResult(Cell(row,1))&&(!everyRow||IsNet(Cell(row,0)))).ToHashSet();
    }
    readonly System.Runtime.CompilerServices.ConditionalWeakTable<System.Data.DataTable,HashSet<int>> known=[];
    public object Convert(object value,Type targetType,object parameter,CultureInfo culture)
    {
        if(value is not System.Data.DataRowView{Row:var row})return false;
        return known.GetValue(row.Table,table=>Rows(table.Rows.Cast<System.Data.DataRow>().Select(line=>line.ItemArray.Take(2).Select(cell=>cell?.ToString()??"").ToList()).ToList())).Contains(row.Table.Rows.IndexOf(row));
    }
    public object ConvertBack(object value,Type targetType,object parameter,CultureInfo culture)=>throw new NotSupportedException();
}

public sealed partial class MainWindow
{
    void MarkTotals(DataGrid grid)
    {
        var style=new Style(typeof(DataGridRow),(Style)FindResource(typeof(DataGridRow)));var total=new DataTrigger{Binding=new Binding{Converter=new ReportTotal()},Value=true};
        total.Setters.Add(new Setter(Control.FontWeightProperty,FontWeights.SemiBold));style.Triggers.Add(total);grid.RowStyle=style;
    }
    static readonly HashSet<string> FigureFields=["balance","own","amount","price","qty","reserved","available","incoming","outgoing","amount_text","total","size","cost","value","original","onorder","suggested"];
    static readonly HashSet<string> CodeFields=new(StringComparer.OrdinalIgnoreCase){"code","number","date","due","due_date","expected","expires","supplier_warranty","customer_warranty","received","created","start","end","quote","invoice","serial","voucher","reference"};
    static readonly HashSet<string> StatusFields=["state","state_text","status","holding"];

    // In English the scrollbar lies beside the last figure, so figures stop a little earlier.
    double FigureEdge=>TableArabic?12:20;
    // A saved report is shown in its own language, whatever language the app is in now.
    bool? tableArabic;
    bool TableArabic=>tableArabic??vm.Arabic;
    // One cell definition for every table, so a figure, its heading and the row above always share an edge.
    Style TableCell(string path,bool figure=false,bool code=false,bool quiet=false,bool strong=false)
    {
        var style=new Style(typeof(TextBlock));void Set(DependencyProperty property,object value)=>style.Setters.Add(new Setter(property,value));
        if(TableArabic)Set(LanguageProperty,BidiText.Language);Set(MarginProperty,new Thickness(12,4,figure?FigureEdge:12,4));Set(VerticalAlignmentProperty,VerticalAlignment.Center);
        // Text wraps as far as it needs. Figures and codes always get their full width (DesignFit.cs); the dots only show if that ever fails.
        if(figure||code)Set(TextBlock.TextTrimmingProperty,TextTrimming.CharacterEllipsis);else Set(TextBlock.TextWrappingProperty,TextWrapping.Wrap);
        if(path!="")Set(ToolTipProperty,new Binding(path));
        if(figure||code){Set(FlowDirectionProperty,FlowDirection.LeftToRight);Set(Typography.NumeralAlignmentProperty,FontNumeralAlignment.Tabular);Set(TextBlock.TextAlignmentProperty,figure||TableArabic?TextAlignment.Right:TextAlignment.Left);}
        else if(TableArabic&&path!=""){Set(FlowDirectionProperty,new Binding(path){Converter=LatinDirection.Instance});Set(TextBlock.TextAlignmentProperty,new Binding(path){Converter=LatinDirection.Instance});}
        if(strong)Set(TextBlock.FontWeightProperty,FontWeights.SemiBold);
        if(quiet)Set(TextBlock.ForegroundProperty,muted);
        if(figure&&path!="")foreach(var zero in new[]{"0.000","0","-"}){var empty=new DataTrigger{Binding=new Binding(path),Value=zero};empty.Setters.Add(new Setter(TextBlock.ForegroundProperty,muted));empty.Setters.Add(new Setter(TextBlock.FontWeightProperty,FontWeights.Normal));style.Triggers.Add(empty);}
        if(quiet||figure){var selected=new DataTrigger{Binding=new Binding(nameof(DataGridRow.IsSelected)){RelativeSource=new RelativeSource(RelativeSourceMode.FindAncestor,typeof(DataGridRow),1)},Value=true};selected.Setters.Add(new Setter(TextBlock.ForegroundProperty,UiTheme.Brush(Resources,"Brush.SelectionText")));style.Triggers.Add(selected);}
        return style;
    }
    Style TableHeader(bool figure,string label)
    {
        var style=new Style(typeof(DataGridColumnHeader),(Style)FindResource(typeof(DataGridColumnHeader)));
        if(TableArabic)style.Setters.Add(new Setter(LanguageProperty,BidiText.Language));
        // The Arabic header is mirrored, so its start edge is already the edge figures use.
        if(figure&&!TableArabic){style.Setters.Add(new Setter(Control.PaddingProperty,new Thickness(12,4,FigureEdge,4)));style.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty,HorizontalAlignment.Right));}
        // The lines of a wrapped heading end on the edge of the figures, or in Arabic start on the edge of the text.
        if(TableArabic?LatinDirection.IsLatin(label):figure)style.Setters.Add(new Setter(TextBlock.TextAlignmentProperty,TextAlignment.Right));
        return style;
    }
    double TableColumnFloor(string field)
    {
        double size=UiTheme.Size(Resources,"Type.Table");
        return field switch{"number"=>size*7.5,"date" or "due" or "due_date" or "expected" or "expires" or "received" or "created" or "start" or "end"=>size*7,"code"=>size*5.5,"party" or "customer" or "party_name"=>size*8.5,"type"=>size*7,"amount" or "balance" or "own" or "amount_text" or "total"=>size*7,_=>0};
    }
}
