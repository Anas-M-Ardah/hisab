using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Data;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
namespace Hisab;

// Readable words for values the database keeps in its own form. Only what is shown changes.
public sealed partial class MainWindow
{
    string OrderState(string state)=>state switch{"Draft"=>T("مسودة","Draft"),"Issued"=>T("معتمد","Issued"),"Partial"=>T("مستلم جزئيًا","Partly received"),"Received"=>T("مستلم","Received"),"Cancelled"=>T("ملغى","Cancelled"),_=>state};
    string CountState(string state)=>state switch{"Open"=>T("مفتوح","Open"),"Posted"=>T("محفوظ","Posted"),"Cancelled"=>T("ملغى","Cancelled"),"Reversed"=>T("ملغى بعد الحفظ","Reversed"),_=>state};
    string PostedState(object reversed)=>Convert.ToInt64(reversed)==1?T("ملغى","Cancelled"):T("محفوظ","Posted");
    string RoleName(string role)=>role switch{"Admin"=>T("مدير","Admin"),"Accountant"=>T("محاسب","Accountant"),"Viewer"=>T("اطّلاع فقط","View only"),_=>role};
    string LocationName(long id)=>S.Locations(false).FirstOrDefault(location=>location.Id==id)?.Name??id.ToString(CultureInfo.InvariantCulture);
    // A document line the way its reader knows it: the document number and what was bought or sold.
    string LineName(long line){var row=S.Table("SELECT d.number,l.description,l.item FROM invoice_lines l JOIN documents d ON d.id=l.doc WHERE l.id=@p0",line).Rows[0];return row["number"]+" · "+(row["description"].ToString() is {Length:>0} text?text:S.LocalName("items",(long)row["item"],vm.Arabic));}
    // Formatted figures are text; their column sorts by the number behind them.
    static void SortBy(DataGrid grid,params (string Shown,string Number)[] paths){foreach(var column in grid.Columns)foreach(var (shown,number) in paths)if(ColumnPath(column)==shown)column.SortMemberPath=number;}
    // Adds a column of words beside the stored one, so the row keeps its original value.
    static DataTable WithWords(DataTable table,string column,Func<DataRow,string> word){table.Columns.Add(column);foreach(DataRow row in table.Rows)row[column]=word(row);return table;}
    // The history stores its action first, then what the user wrote; only the action is translated.
    string WarrantyNote(string note)
    {
        foreach(var (stored,shown) in new[]{("Intake / استلام",T("استلام","Intake")),("Free replacement / استبدال مجاني",T("استبدال مجاني","Free replacement")),("Undo replacement / إلغاء الاستبدال",T("إلغاء الاستبدال","Undo replacement")),("Send",T("إرسال للمورد","Sent to supplier")),("Receive",T("استلام من المورد","Received from supplier")),("Close",T("إعادة للعميل وإغلاق","Returned to customer and closed")),("Dispose",T("إتلاف الجهاز التالف","Faulty device disposed"))})
            if(note==stored||note.StartsWith(stored+": "))return shown+note[stored.Length..];
        return note;
    }
    // How a printed document names its account: what the money or the goods did, not always "bill to".
    string PartyLabel(DataRow document)
    {
        string received=T("استلمنا من: ","Received from: "),paid=T("دفعنا إلى: ","Paid to: "),customer=T("العميل: ","Customer: "),supplier=T("المورد: ","Supplier: ");
        switch((string)document["kind"])
        {
            case "SI":return T("إلى: ","Bill to: ");
            case "RC" or "CR":return received;
            case "PV" or "CP":return paid;
            case "CC":return Convert.ToInt64(S.Scalar("SELECT coalesce(sum(debit),0) FROM entries WHERE doc=@p0 AND account=@p1",document["id"],document["cash"]))>0?received:paid;
            case "OC" or "SR" or "WX":return customer;
            case "OS" or "PI" or "PR" or "GR" or "GU" or "LC":return supplier;
            default:return S.Accounts().FirstOrDefault(account=>account.Id==(long)document["party"])?.Kind switch{"Customer"=>customer,"Supplier"=>supplier,_=>T("الحساب: ","Account: ")};
        }
    }
    // Typed and stored figures use 0-9, so shown ones do too, whatever the culture of the text around them.
    internal static void Digits(DependencyObject root)=>NumberSubstitution.SetSubstitution(root,NumberSubstitutionMethod.European);

    // What the closing command of a dialog says. Without a mark, a dialog with nothing to fill in is closed, not cancelled.
    static readonly object ViewOnly=new(),PendingSave=new();
    static bool IsViewOnly(Window window,DependencyObject fields)=>ReferenceEquals(window.Tag,ViewOnly)||!ReferenceEquals(window.Tag,PendingSave)&&!Descendants<Control>(fields).Any(control=>control.IsEnabled&&control is TextBox{IsReadOnly:false} or PasswordBox or ComboBox or DatePicker or CheckBox);

    // Quantity times price less discount, rounded as the invoice rounds each line: the lines add up to the net, or to the total when prices include tax.
    sealed class LineTotal:IValueConverter
    {
        public static long Of(InvoiceLine line)=>Store.M(line.Qty*line.Price-line.Discount);
        public object Convert(object value,Type targetType,object parameter,CultureInfo culture)=>value is InvoiceLine line?Store.Money(Of(line)):"";
        public object ConvertBack(object value,Type targetType,object parameter,CultureInfo culture)=>throw new NotSupportedException();
    }
    sealed class ByLineTotal(int direction):System.Collections.IComparer{public int Compare(object? first,object? second)=>direction*LineTotal.Of((InvoiceLine)first!).CompareTo(LineTotal.Of((InvoiceLine)second!));}
    void AddLineTotal(DataGrid grid)
    {
        var column=new DataGridTextColumn{Header=T("إجمالي السطر","Line total"),Binding=new Binding("."){Converter=new LineTotal(),Mode=BindingMode.OneWay},IsReadOnly=true,SortMemberPath="line_total_numeric",Width=new DataGridLength(1.2,DataGridLengthUnitType.Star)};grid.Columns.Add(column);
        // The record has no such property to sort by, so the view compares the amounts itself.
        grid.Sorting+=(_,e)=>
        {
            if(CollectionViewSource.GetDefaultView(grid.ItemsSource) is not ListCollectionView view)return;
            if(e.Column!=column){if(view.CustomSort!=null){view.CustomSort=null;column.SortDirection=null;}return;}
            e.Handled=true;var direction=column.SortDirection==ListSortDirection.Ascending?ListSortDirection.Descending:ListSortDirection.Ascending;foreach(var other in grid.Columns)other.SortDirection=null;
            view.CustomSort=new ByLineTotal(direction==ListSortDirection.Ascending?1:-1);column.SortDirection=direction;
        };
    }
}
