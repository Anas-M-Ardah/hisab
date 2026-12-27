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

public enum LedgerTotal { None, Result, Final }

// Presentation-only attached properties that the templates in Theme.xaml read.
public static partial class Ledger
{
    // The open section tab or the open page.
    public static readonly DependencyProperty CurrentProperty=DependencyProperty.RegisterAttached("Current",typeof(bool),typeof(Ledger),new PropertyMetadata(false));
    public static void SetCurrent(DependencyObject target,bool value)=>target.SetValue(CurrentProperty,value);
    public static bool GetCurrent(DependencyObject target)=>(bool)target.GetValue(CurrentProperty);
    // The red rule in front of the first column of figures.
    public static readonly DependencyProperty MarginProperty=DependencyProperty.RegisterAttached("Margin",typeof(bool),typeof(Ledger),new PropertyMetadata(false));
    public static void SetMargin(DependencyObject target,bool value)=>target.SetValue(MarginProperty,value);
    public static bool GetMargin(DependencyObject target)=>(bool)target.GetValue(MarginProperty);
    // Page tables carry their own, more specific, empty message.
    public static readonly DependencyProperty ShowsEmptyProperty=DependencyProperty.RegisterAttached("ShowsEmpty",typeof(bool),typeof(Ledger),new PropertyMetadata(true));
    public static void SetShowsEmpty(DependencyObject target,bool value)=>target.SetValue(ShowsEmptyProperty,value);
    public static bool GetShowsEmpty(DependencyObject target)=>(bool)target.GetValue(ShowsEmptyProperty);
    // Single rule above a result, double rule beneath a final total.
    public static readonly DependencyProperty TotalProperty=DependencyProperty.RegisterAttached("Total",typeof(LedgerTotal),typeof(Ledger),new PropertyMetadata(LedgerTotal.None));
    public static void SetTotal(DependencyObject target,LedgerTotal value)=>target.SetValue(TotalProperty,value);
    public static LedgerTotal GetTotal(DependencyObject target)=>(LedgerTotal)target.GetValue(TotalProperty);

    // Shows text with its codes, dates and amounts as left-to-right runs. TextBlock.Text still returns the plain sentence, without hidden characters.
    public static readonly DependencyProperty TextProperty=DependencyProperty.RegisterAttached("Text",typeof(string),typeof(Ledger),new PropertyMetadata(null,(target,e)=>{if(target is TextBlock block)Show(block,(string?)e.NewValue??"");}));
    public static void SetText(DependencyObject target,string? value)=>target.SetValue(TextProperty,value);
    public static string? GetText(DependencyObject target)=>(string?)target.GetValue(TextProperty);

    [GeneratedRegex(@"[+\-−]?[A-Za-z0-9#][A-Za-z0-9#%./:,_+\-−–&""']*(?: (?:[→/] )?[A-Za-z0-9#][A-Za-z0-9#%./:,_+\-−–&""']*)*")] private static partial Regex LatinRun();
    [GeneratedRegex(@"[\u0600-\u06FF]")] private static partial Regex ArabicLetter();
    public static IEnumerable<Run> Runs(string text)
    {
        // Without Arabic letters the whole text reads left to right, even on an Arabic page: 75" DLED 4K.
        if(!ArabicLetter().IsMatch(text)){yield return new Run(text){FlowDirection=FlowDirection.LeftToRight};yield break;}
        // A purely Arabic name keeps its brackets on the right sides of an English page.
        if(!NeedsRuns().IsMatch(text)){yield return new Run(text){FlowDirection=FlowDirection.RightToLeft};yield break;}
        int from=0;
        foreach(Match match in LatinRun().Matches(text))
        {
            int length=match.Value.TrimEnd('.',',',':','-','–','−','/').Length;if(length<2)continue;
            if(match.Index>from)yield return new Run(text[from..match.Index]);
            yield return new Run(text.Substring(match.Index,length)){FlowDirection=FlowDirection.LeftToRight};from=match.Index+length;
        }
        if(from<text.Length)yield return new Run(text[from..]);
    }
    static void Show(TextBlock block,string text)
    {
        if(!NeedsRuns().IsMatch(text)&&text.IndexOfAny(['(',')','[',']'])<0){block.Text=text;return;}
        block.Inlines.Clear();foreach(var run in Runs(text))block.Inlines.Add(run);System.Windows.Automation.AutomationProperties.SetName(block,text);
    }
    [GeneratedRegex(@"[A-Za-z0-9]")] private static partial Regex NeedsRuns();
}

// Maps the logical edge of a header to the same edge of its wrapped text.
public sealed class InlineEdgeConverter:IValueConverter
{
    public object Convert(object value,Type targetType,object parameter,CultureInfo culture)=>value switch{HorizontalAlignment.Right=>TextAlignment.Right,HorizontalAlignment.Center=>TextAlignment.Center,_=>TextAlignment.Left};
    public object ConvertBack(object value,Type targetType,object parameter,CultureInfo culture)=>throw new NotSupportedException();
}

// The word decides the tone; the word itself is always shown.
public sealed class StatusToneConverter:IValueConverter
{
    static readonly Dictionary<string,string> tones=new(StringComparer.Ordinal)
    {
        ["محصل / مصروف"]="Success",["محصل"]="Success",["Cleared"]="Success",["مقبول"]="Success",["Accepted"]="Success",["محول لفاتورة"]="Success",["Converted"]="Success",["تم البيع"]="Success",["Fulfilled"]="Success",["تم الاستبدال"]="Success",["Replaced"]="Success",["Completed"]="Success",["جديد"]="Success",["New"]="Success",["مستلم"]="Success",["Received"]="Success",
        ["قيد الانتظار"]="Warning",["Pending"]="Warning",["منتهي الصلاحية"]="Warning",["منتهي"]="Warning",["Expired"]="Warning",["مفتوح"]="Warning",["Open"]="Warning",["مستلم جزئيًا"]="Warning",["Partly received"]="Warning",
        ["ملغى"]="Danger",["ملغى بعد الحفظ"]="Danger",["Cancelled"]="Danger",["Reversed"]="Danger",["مرتجع"]="Danger",["Bounced"]="Danger",["مرفوض"]="Danger",["Declined"]="Danger",["خطأ"]="Danger",["Error"]="Danger",
        ["معتمد"]="Info",["Issued"]="Info",["مرسل"]="Info",["Sent"]="Info",["نشط"]="Info",["ساري"]="Info",["Active"]="Info",["لدى المورد"]="Info",["At supplier"]="Info",["رصيد افتتاحي"]="Info",["Opening stock"]="Info"
    };
    public object Convert(object value,Type targetType,object parameter,CultureInfo culture)=>tones.GetValueOrDefault(value?.ToString()??"","Neutral");
    public object ConvertBack(object value,Type targetType,object parameter,CultureInfo culture)=>throw new NotSupportedException();
}

// Quantity x price - discount, rounded exactly as AccountingService.Calculate rounds a line before it adds the lines up.
public sealed class LineTotalConverter:IValueConverter
{
    public static long Total(InvoiceLine line)=>Store.M(line.Qty*line.Price-line.Discount);
    public object Convert(object value,Type targetType,object parameter,CultureInfo culture)=>value is InvoiceLine line?Store.Money(Total(line)):"";
    public object ConvertBack(object value,Type targetType,object parameter,CultureInfo culture)=>throw new NotSupportedException();
}

// Report rows arrive as text, so a total is recognised by the label the report itself gives it.
public sealed class TotalRowConverter:IValueConverter
{
    static readonly string[] finals=["الإجمالي (الأرصدة","Total (balances",/* the older wording, still inside saved snapshots */"الإجمالي — الأرصدة","Total — balances","الإجمالي الحالي","Current total","إجمالي تقييم المخزون","Total stock valuation","إجمالي الاستلامات","Total unbilled","صافي الربح","Net profit","إجمالي الأصول","Total assets","إجمالي الالتزامات وحقوق","Total liabilities and equity","النقدية آخر الفترة","Closing cash","صافي المخرجات","Net output"];
    static readonly string[] results=["الإجمالي","إجمالي","Total","Jordan worksheet totals","مجمل","Gross","الربح التشغيلي","Operating profit","صافي","Net "];
    public object Convert(object value,Type targetType,object parameter,CultureInfo culture)
    {
        string label=value?.ToString()??"";
        return finals.Any(f=>label.StartsWith(f,StringComparison.Ordinal))?LedgerTotal.Final:results.Any(r=>label.StartsWith(r,StringComparison.Ordinal))?LedgerTotal.Result:LedgerTotal.None;
    }
    public object ConvertBack(object value,Type targetType,object parameter,CultureInfo culture)=>throw new NotSupportedException();
}

// A read-only text column whose cells keep codes and dates in order inside Arabic text.
public sealed class LedgerTextColumn:DataGridTextColumn
{
    protected override FrameworkElement GenerateElement(DataGridCell cell,object dataItem)
    {
        var text=new TextBlock();if(ElementStyle!=null)text.Style=ElementStyle;if(Binding!=null)BindingOperations.SetBinding(text,Ledger.TextProperty,Binding);return text;
    }
}

// Shows the chosen date as yyyy-MM-dd. Typing, parsing and the stored value stay with the DatePicker.
public static class IsoDates
{
    public static readonly DependencyProperty EnabledProperty=DependencyProperty.RegisterAttached("Enabled",typeof(bool),typeof(IsoDates),new PropertyMetadata(false,Changed));
    public static void SetEnabled(DependencyObject target,bool value)=>target.SetValue(EnabledProperty,value);
    public static bool GetEnabled(DependencyObject target)=>(bool)target.GetValue(EnabledProperty);
    static void Changed(DependencyObject target,DependencyPropertyChangedEventArgs e){if(target is DatePicker picker&&(bool)e.NewValue){picker.Loaded+=(_,_)=>Attach(picker);picker.SizeChanged+=(_,_)=>Attach(picker);}}
    static void Attach(DatePicker picker)
    {
        picker.ApplyTemplate();if(picker.Template.FindName("PART_TextBox",picker) is not DatePickerTextBox box||box.Tag!=null)return;box.Tag=true;bool writing=false;
        // A date always reads year first; it still starts at the reading edge of the field.
        bool rtl=picker.FlowDirection==FlowDirection.RightToLeft;box.FlowDirection=FlowDirection.LeftToRight;box.TextAlignment=rtl?TextAlignment.Right:TextAlignment.Left;
        void Show(){if(picker.SelectedDate is not DateTime date)return;string text=date.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture);if(box.Text==text)return;writing=true;try{box.Text=text;}finally{writing=false;}}
        // Only the wording of the same date changes, so forms must not treat it as an edit.
        picker.AddHandler(TextBoxBase.TextChangedEvent,new TextChangedEventHandler((_,e)=>{if(writing)e.Handled=true;}));
        box.TextChanged+=(_,_)=>{if(!writing&&!box.IsKeyboardFocused)Show();};
        box.LostKeyboardFocus+=(_,_)=>picker.Dispatcher.BeginInvoke(Show,DispatcherPriority.DataBind);
        picker.SelectedDateChanged+=(_,_)=>picker.Dispatcher.BeginInvoke(Show,DispatcherPriority.DataBind);
        Show();
    }
}

// Asks for a little more height than the text and hands all of it on, so letters that reach past their line are not clipped.
public sealed class InkRoom:Decorator
{
    protected override Size MeasureOverride(Size available)
    {
        if(Child==null)return default;
        Child.Measure(available);return new(Child.DesiredSize.Width,Math.Min(available.Height,Math.Ceiling(Child.DesiredSize.Height+System.Windows.Documents.TextElement.GetFontSize(this)*.75)));
    }
}

// The line under the section tabs: pages, whose ledger this is, the date, then the app's own commands. The name is always shown; the date gives way first.
public sealed class PageLine:Panel
{
    const double Gap=16;
    bool stacked,dated;double name;
    UIElement Pages=>InternalChildren[0];UIElement Company=>InternalChildren[1];UIElement Today=>InternalChildren[2];UIElement Commands=>InternalChildren[3];
    protected override Size MeasureOverride(Size available)
    {
        var free=new Size(double.PositiveInfinity,double.PositiveInfinity);foreach(UIElement child in InternalChildren)child.Measure(free);
        double natural=Math.Ceiling(Company.DesiredSize.Width)+2,today=Today.DesiredSize.Width+Gap,room=available.Width-Pages.DesiredSize.Width-Commands.DesiredSize.Width-Gap*2;
        // A name that does not fit whole takes a line of its own; only one longer than the window is shortened.
        stacked=room<natural;if(stacked)room=available.Width-Gap*2;
        dated=natural+today<=room;name=Math.Min(natural,Math.Max(0,room));Company.Measure(new(name,double.PositiveInfinity));Today.Visibility=dated?Visibility.Visible:Visibility.Hidden;if(!dated)Today.Measure(default);
        double line=Math.Max(Company.DesiredSize.Height,Today.DesiredSize.Height);
        if(!stacked)return new(available.Width,Math.Max(line,Math.Max(Pages.DesiredSize.Height,Commands.DesiredSize.Height)));
        Pages.Measure(new(Math.Max(0,available.Width-Commands.DesiredSize.Width),double.PositiveInfinity));return new(available.Width,line+6+Math.Max(Pages.DesiredSize.Height,Commands.DesiredSize.Height));
    }
    protected override Size ArrangeOverride(Size final)
    {
        double line=Math.Max(Company.DesiredSize.Height,Today.DesiredSize.Height),top=stacked?line+6:0,height=final.Height-top,commands=Commands.DesiredSize.Width;
        Pages.Arrange(new(0,top,Math.Max(0,final.Width-commands),height));Commands.Arrange(new(Math.Max(0,final.Width-commands),top,commands,height));
        double end=stacked?final.Width-Gap:final.Width-commands-Gap,today=dated?Today.DesiredSize.Width:0,y=stacked?6:(final.Height-line)/2;
        Today.Arrange(new(end-today,y,today,dated?line:0));Company.Arrange(new(end-today-(dated?Gap:0)-name,y,name,line));return final;
    }
}

// Label and field share a line when there is room for both; otherwise the label sits above.
public sealed class FieldRow:Panel
{
    public double Unit{get;init;}=16;
    public double LineHeight{get;init;}=40;
    bool beside;double labelWidth;
    // Rows that share a form with two-column rows change sides together with them, so every field keeps one edge.
    double Least()
    {
        for(DependencyObject? at=System.Windows.Media.VisualTreeHelper.GetParent(this);at!=null;at=System.Windows.Media.VisualTreeHelper.GetParent(at))
        {
            if(at is FormGrid grid)return grid.Paired?Unit*26:double.PositiveInfinity;
            if(at is Panel panel&&panel.Children.OfType<FormGrid>().Any())return Unit*52+FormGrid.Gutter;
        }
        return Unit*34;
    }
    protected override Size MeasureOverride(Size available)
    {
        if(InternalChildren.Count<2)return default;
        var label=InternalChildren[0];var field=InternalChildren[1];
        beside=double.IsFinite(available.Width)&&available.Width>=Least();
        // A full-width row measures its label like the two-column rows around it, so every field starts on the same edge.
        double column=available.Width>=Unit*52+FormGrid.Gutter?(available.Width-FormGrid.Gutter)/2:available.Width;labelWidth=beside?Math.Min(Unit*12.5,column*.32):available.Width;
        label.Measure(new(beside?Math.Max(0,labelWidth-Unit):labelWidth,double.PositiveInfinity));
        field.Measure(new(beside?available.Width-labelWidth:available.Width,double.PositiveInfinity));
        return beside?new(labelWidth+field.DesiredSize.Width,Math.Max(label.DesiredSize.Height,field.DesiredSize.Height)):new(Math.Max(label.DesiredSize.Width,field.DesiredSize.Width),label.DesiredSize.Height+4+field.DesiredSize.Height);
    }
    protected override Size ArrangeOverride(Size final)
    {
        if(InternalChildren.Count<2)return final;
        var label=InternalChildren[0];var field=InternalChildren[1];
        if(beside)
        {
            double line=Math.Min(final.Height,Math.Max(LineHeight,label.DesiredSize.Height));label.Arrange(new(0,Math.Max(0,(line-label.DesiredSize.Height)/2),Math.Max(0,labelWidth-Unit),label.DesiredSize.Height));
            // The field keeps its own height and starts at the top of the row, so neighbouring fields line up whatever their labels do.
            field.Arrange(new(labelWidth,0,Math.Max(0,final.Width-labelWidth),Math.Min(final.Height,field.DesiredSize.Height)));
        }
        else{label.Arrange(new(0,0,final.Width,label.DesiredSize.Height));double top=label.DesiredSize.Height+4;field.Arrange(new(0,top,final.Width,Math.Min(Math.Max(0,final.Height-top),field.DesiredSize.Height)));}
        return final;
    }
}

// The main-account filter and the account itself on one line when both fit.
public sealed class PickerStack:StackPanel
{
    const double Gap=8;
    public double Unit{get;init;}=16;
    bool Beside(double width)=>double.IsFinite(width)&&width>=Unit*30&&InternalChildren.Count==2;
    protected override Size MeasureOverride(Size available)
    {
        double first=available.Width*.42,width=0,height=0;
        if(Beside(available.Width)){InternalChildren[0].Measure(new(first,double.PositiveInfinity));InternalChildren[1].Measure(new(available.Width-first-Gap,double.PositiveInfinity));return new(available.Width,Math.Max(InternalChildren[0].DesiredSize.Height,InternalChildren[1].DesiredSize.Height));}
        foreach(UIElement child in InternalChildren){child.Measure(new(available.Width,double.PositiveInfinity));width=Math.Max(width,child.DesiredSize.Width);height+=child.DesiredSize.Height+(height>0?Gap:0);}return new(width,height);
    }
    protected override Size ArrangeOverride(Size final)
    {
        double first=final.Width*.42,top=0;
        if(Beside(final.Width)){InternalChildren[0].Arrange(new(0,0,first,final.Height));InternalChildren[1].Arrange(new(first+Gap,0,final.Width-first-Gap,final.Height));return final;}
        foreach(UIElement child in InternalChildren){child.Arrange(new(0,top,final.Width,child.DesiredSize.Height));top+=child.DesiredSize.Height+Gap;}return final;
    }
}

// Two equal columns of fields with a clear gutter, one column in a narrow window. Hidden fields leave no hole.
public sealed class FormGrid:Panel
{
    public const double Gutter=32;
    public double Unit{get;init;}=16;
    public bool Paired{get;private set;}
    int Columns(double width)=>double.IsFinite(width)&&width<Unit*38?1:2;
    IEnumerable<UIElement[]> Rows(int columns)=>InternalChildren.Cast<UIElement>().Where(c=>c.Visibility!=Visibility.Collapsed).Chunk(columns);
    protected override Size MeasureOverride(Size available)
    {
        int columns=Columns(available.Width);Paired=columns==2;double width=columns==1?available.Width:(available.Width-Gutter)/2,height=0;
        foreach(UIElement child in InternalChildren)child.Measure(new(width,double.PositiveInfinity));
        foreach(var row in Rows(columns))height+=row.Max(c=>c.DesiredSize.Height);
        return new(double.IsFinite(available.Width)?available.Width:InternalChildren.Cast<UIElement>().Select(c=>c.DesiredSize.Width).DefaultIfEmpty(0).Max()*2+Gutter,height);
    }
    protected override Size ArrangeOverride(Size final)
    {
        int columns=Columns(final.Width);double width=columns==1?final.Width:(final.Width-Gutter)/2,top=0;
        foreach(var row in Rows(columns)){double height=row.Max(c=>c.DesiredSize.Height);for(int i=0;i<row.Length;i++)row[i].Arrange(new(i*(width+Gutter),top,width,height));top+=height;}
        return final;
    }
}

// Shows the sentence a form already builds ("net + tax = total") as aligned figures. The sentence itself is untouched, because confirmations quote it.
public sealed partial class LedgerTotals:System.Windows.Controls.Grid
{
    public static readonly DependencyProperty SentenceProperty=DependencyProperty.Register(nameof(Sentence),typeof(string),typeof(LedgerTotals),new PropertyMetadata("",(target,_)=>((LedgerTotals)target).Build()));
    public string Sentence{get=>(string)GetValue(SentenceProperty);set=>SetValue(SentenceProperty,value);}
    [GeneratedRegex(@"\s{2,}([+=|])\s{2,}")] private static partial Regex Operator();
    [GeneratedRegex(@"^\s*(?<label>.*?)[:\s]*(?<figure>-?[\d,]+\.\d+)\s*(?<unit>JOD)?\s*$")] private static partial Regex Part();
    public LedgerTotals(TextBlock source)
    {
        HorizontalAlignment=HorizontalAlignment.Left;VerticalAlignment=VerticalAlignment.Center;for(int i=0;i<3;i++)ColumnDefinitions.Add(new(){Width=GridLength.Auto});
        SetResourceReference(TextElement.FontSizeProperty,"Type.Body");SetBinding(SentenceProperty,new Binding(nameof(TextBlock.Text)){Source=source});
    }
    void Build()
    {
        Children.Clear();RowDefinitions.Clear();if(string.IsNullOrWhiteSpace(Sentence))return;
        var pieces=Operator().Split(Sentence);var parts=new List<(char Mark,Match Match)>();for(int i=0;i<pieces.Length;i+=2)parts.Add((i==0?' ':pieces[i-1][0],Part().Match(pieces[i])));
        if(parts.Any(p=>!p.Match.Success)){var message=Cell(new TextBlock{TextWrapping=TextWrapping.Wrap,FontWeight=FontWeights.SemiBold},0,0);SetColumnSpan(message,3);Ledger.SetText(message,Sentence);RowDefinitions.Add(new(){Height=GridLength.Auto});return;}
        for(int row=0;row<parts.Count;row++)
        {
            var (mark,match)=parts[row];bool final=mark=='='||parts.Count==1,difference=mark=='|'&&row==2&&match.Groups["figure"].Value.Any(c=>c is >='1' and <='9');RowDefinitions.Add(new(){Height=GridLength.Auto});
            var label=Cell(new TextBlock{Text=match.Groups["label"].Value,Margin=new(0,1,24,1),VerticalAlignment=VerticalAlignment.Center},row,0);
            var figure=new TextBlock{Text=match.Groups["figure"].Value,FlowDirection=FlowDirection.LeftToRight,TextAlignment=TextAlignment.Right,MinWidth=110,Margin=new(8,1,8,1)};
            var unit=Cell(new TextBlock{Text=match.Groups["unit"].Value,Margin=new(8,1,0,1),VerticalAlignment=VerticalAlignment.Center},row,2);unit.SetResourceReference(TextBlock.ForegroundProperty,"Brush.Secondary");unit.SetResourceReference(TextBlock.FontSizeProperty,"Type.Label");
            var box=new Border{Child=figure};SetRow(box,row);SetColumn(box,1);Children.Add(box);
            if(!final&&!difference){label.SetResourceReference(TextBlock.ForegroundProperty,"Brush.Secondary");continue;}
            label.FontWeight=figure.FontWeight=FontWeights.SemiBold;
            if(difference){label.SetResourceReference(TextBlock.ForegroundProperty,"Brush.Danger");figure.SetResourceReference(TextBlock.ForegroundProperty,"Brush.Danger");continue;}
            label.SetResourceReference(TextBlock.FontSizeProperty,"Type.Section");figure.SetResourceReference(TextBlock.FontSizeProperty,"Type.Section");
            box.Child=null;box.Child=Ruled(figure,parts.Count>1);
        }
    }
    // The bookkeeping mark for a final total: one rule above the figure, two beneath it.
    public static Border Ruled(TextBlock figure,bool above=true)
    {
        var beneath=new Border{Height=4,BorderThickness=new(0,1,0,1)};beneath.SetResourceReference(Border.BorderBrushProperty,"Brush.Text");
        var box=new Border{BorderThickness=new(0,above?1:0,0,0),VerticalAlignment=VerticalAlignment.Top,Child=new StackPanel{Children={figure,beneath}}};box.SetResourceReference(Border.BorderBrushProperty,"Brush.Text");return box;
    }
    T Cell<T>(T element,int row,int column) where T:UIElement{SetRow(element,row);SetColumn(element,column);Children.Add(element);return element;}
}

// The band at the foot of a form: totals at the start, commands at the end, the primary always outermost.
public sealed class LedgerFooter:Border
{
    readonly WrapPanel commands=new(){HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Center};
    public LedgerFooter(UIElement? totals,IEnumerable<Button> buttons)
    {
        BorderThickness=new(0,1,0,0);Padding=new(24,8,24,8);SetResourceReference(BackgroundProperty,"Brush.Head");SetResourceReference(BorderBrushProperty,"Brush.Divider");
        Child=new Band(totals??new Border(),commands);
        foreach(var button in buttons)Add(button);
    }
    public IEnumerable<Button> Buttons=>commands.Children.OfType<Button>();
    public void Add(Button button,bool first=false)
    {
        button.Margin=new(8,4,0,4);button.HorizontalAlignment=HorizontalAlignment.Stretch;if(first)commands.Children.Insert(0,button);else commands.Children.Add(button);
    }
    // One line while both fit; otherwise the totals stand above the commands, so no figure is cut.
    sealed class Band:Panel
    {
        public Band(UIElement totals,UIElement commands){Children.Add(totals);Children.Add(commands);}
        protected override Size MeasureOverride(Size room)
        {
            foreach(UIElement child in Children){child.Measure(new(double.PositiveInfinity,double.PositiveInfinity));if(child.DesiredSize.Width>room.Width)child.Measure(new(room.Width,double.PositiveInfinity));}
            Size a=Children[0].DesiredSize,b=Children[1].DesiredSize;return a.Width+b.Width<=room.Width?new(a.Width+b.Width,Math.Max(a.Height,b.Height)):new(Math.Max(a.Width,b.Width),a.Height+b.Height);
        }
        protected override Size ArrangeOverride(Size room)
        {
            Size a=Children[0].DesiredSize,b=Children[1].DesiredSize;
            if(a.Width+b.Width<=room.Width){Children[0].Arrange(new(0,0,room.Width-b.Width,room.Height));Children[1].Arrange(new(room.Width-b.Width,0,b.Width,room.Height));}
            else{Children[0].Arrange(new(0,0,room.Width,a.Height));Children[1].Arrange(new(0,a.Height,room.Width,Math.Max(0,room.Height-a.Height)));}
            return room;
        }
    }
}
