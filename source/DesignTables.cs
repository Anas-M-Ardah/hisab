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
    public static readonly DependencyProperty HeaderAlignmentProperty=DependencyProperty.RegisterAttached("HeaderAlignment",typeof(TextAlignment),typeof(TableUi),new PropertyMetadata(TextAlignment.Left));
    public static TextAlignment GetHeaderAlignment(DependencyObject target)=>(TextAlignment)target.GetValue(HeaderAlignmentProperty);
    public static void SetHeaderAlignment(DependencyObject target,TextAlignment value)=>target.SetValue(HeaderAlignmentProperty,value);
}

// Maps the status words the screens already show to a tone; an unknown word stays neutral.
public sealed class StatusTone(ResourceDictionary resources,bool tint):IValueConverter
{
    static readonly Dictionary<string,string> Tones=new()
    {
        ["ساري"]="Success",["Reversed"]="Danger",["محفوظ"]="Success",["Posted"]="Success",["مقبول"]="Success",["Accepted"]="Success",["نشط"]="Success",["Active"]="Success",["تم البيع"]="Success",["Fulfilled"]="Success",["محصل / مصروف"]="Success",["Cleared"]="Success",["جديد"]="Success",["New"]="Success",["Received"]="Success",["Completed"]="Success",
        ["قيد الانتظار"]="Warning",["Pending"]="Warning",["مفتوح"]="Warning",["Open"]="Warning",["لدى المورد"]="Warning",["At supplier"]="Warning",["Partial"]="Warning",
        ["ملغى"]="Danger",["Cancelled"]="Danger",["مرتجع"]="Danger",["Bounced"]="Danger",["مرفوض"]="Danger",["Declined"]="Danger",["منتهي الصلاحية"]="Danger",["منتهي"]="Danger",["Expired"]="Danger",["خطأ"]="Danger",["Error"]="Danger",
        ["مرسل"]="Info",["Sent"]="Info",["محول لفاتورة"]="Info",["Converted"]="Info",["رصيد افتتاحي"]="Info",["Opening stock"]="Info",["تم الاستبدال"]="Info",["Replaced"]="Info",["Issued"]="Info"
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

// Finds the rows of a report that hold a total or a result, from what the report table already says about itself.
public sealed class ReportTotal:IValueConverter
{
    public static bool IsTotal(string first)=>first.StartsWith("الإجمالي")||first.StartsWith("إجمالي")||first.StartsWith("مجموع")||first.StartsWith("Total");
    public object Convert(object value,Type targetType,object parameter,CultureInfo culture)
    {
        if(value is not System.Data.DataRowView{Row:var row})return false;int index=row.Table.Rows.IndexOf(row);
        // Totals close a report, so only its last rows can carry the emphasis; statements list their result rows.
        return row.Table.ExtendedProperties["statementAccounts"] is List<long?> accounts?index>=0&&index<accounts.Count&&accounts[index]==null:index>=row.Table.Rows.Count-3&&IsTotal(row[0]?.ToString()??"");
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
    double FigureEdge=>vm.Arabic?12:20;
    // One cell definition for every table, so a figure, its heading and the row above always share an edge.
    Style TableCell(string path,bool figure=false,bool code=false,bool quiet=false,bool strong=false)
    {
        var style=new Style(typeof(TextBlock));void Set(DependencyProperty property,object value)=>style.Setters.Add(new Setter(property,value));
        if(vm.Arabic)Set(LanguageProperty,BidiText.Language);Set(MarginProperty,new Thickness(12,0,figure?FigureEdge:12,0));Set(VerticalAlignmentProperty,VerticalAlignment.Center);Set(TextBlock.TextTrimmingProperty,TextTrimming.CharacterEllipsis);
        if(path!="")Set(ToolTipProperty,new Binding(path));
        if(figure||code){Set(FlowDirectionProperty,FlowDirection.LeftToRight);Set(Typography.NumeralAlignmentProperty,FontNumeralAlignment.Tabular);Set(TextBlock.TextAlignmentProperty,figure||vm.Arabic?TextAlignment.Right:TextAlignment.Left);}
        else if(vm.Arabic&&path!=""){Set(FlowDirectionProperty,new Binding(path){Converter=LatinDirection.Instance});Set(TextBlock.TextAlignmentProperty,new Binding(path){Converter=LatinDirection.Instance});}
        if(strong)Set(TextBlock.FontWeightProperty,FontWeights.SemiBold);
        if(quiet)Set(TextBlock.ForegroundProperty,muted);
        if(figure&&path!="")foreach(var zero in new[]{"0.000","0","-"}){var empty=new DataTrigger{Binding=new Binding(path),Value=zero};empty.Setters.Add(new Setter(TextBlock.ForegroundProperty,muted));empty.Setters.Add(new Setter(TextBlock.FontWeightProperty,FontWeights.Normal));style.Triggers.Add(empty);}
        if(quiet||figure){var selected=new DataTrigger{Binding=new Binding(nameof(DataGridRow.IsSelected)){RelativeSource=new RelativeSource(RelativeSourceMode.FindAncestor,typeof(DataGridRow),1)},Value=true};selected.Setters.Add(new Setter(TextBlock.ForegroundProperty,UiTheme.Brush(Resources,"Brush.SelectionText")));style.Triggers.Add(selected);}
        return style;
    }
    Style TableHeader(bool figure=false)
    {
        var style=new Style(typeof(DataGridColumnHeader),(Style)FindResource(typeof(DataGridColumnHeader)));
        if(vm.Arabic)style.Setters.Add(new Setter(LanguageProperty,BidiText.Language));
        // The Arabic header is mirrored, so its start edge is already the edge figures use.
        if(figure&&!vm.Arabic){style.Setters.Add(new Setter(Control.PaddingProperty,new Thickness(12,4,FigureEdge,4)));style.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty,HorizontalAlignment.Right));style.Setters.Add(new Setter(TableUi.HeaderAlignmentProperty,TextAlignment.Right));}
        return style;
    }
    double TableColumnFloor(string field)
    {
        double size=UiTheme.Size(Resources,"Type.Table");
        return field switch{"number"=>size*7.5,"date" or "due" or "due_date" or "expected" or "expires" or "received" or "created" or "start" or "end"=>size*7,"code"=>size*5.5,"party" or "customer" or "party_name"=>size*8.5,"type"=>size*7,"amount" or "balance" or "own" or "amount_text" or "total"=>size*7,_=>0};
    }
}
