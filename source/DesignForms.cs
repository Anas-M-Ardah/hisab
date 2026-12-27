using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;
namespace Hisab;

// Lays fields out in equal columns while there is room; a wide field takes a full row. Reading and tab order stay the order of the children.
public sealed class FieldGrid:Panel
{
    public static readonly DependencyProperty WideProperty=DependencyProperty.RegisterAttached("Wide",typeof(bool),typeof(FieldGrid),new FrameworkPropertyMetadata(false,FrameworkPropertyMetadataOptions.AffectsParentMeasure));
    public static bool GetWide(DependencyObject target)=>(bool)target.GetValue(WideProperty);
    public static void SetWide(DependencyObject target,bool value)=>target.SetValue(WideProperty,value);
    public int MaxColumns{get;set;}=2;
    public double MinColumnWidth{get;set;}=260;
    const double Gap=16;
    int Columns(double width)=>double.IsInfinity(width)?MaxColumns:Math.Clamp((int)((width+Gap)/(MinColumnWidth+Gap)),1,MaxColumns);
    IEnumerable<List<UIElement>> Rows(int columns)
    {
        var row=new List<UIElement>();
        foreach(UIElement child in InternalChildren)
        {
            if(child.Visibility==Visibility.Collapsed)continue;
            if(GetWide(child)){if(row.Count>0)yield return row;yield return [child];row=[];continue;}
            row.Add(child);if(row.Count==columns){yield return row;row=[];}
        }
        if(row.Count>0)yield return row;
    }
    static double Share(List<UIElement> row,int columns,double width)=>GetWide(row[0])?width:(width-Gap*(columns-1))/columns;
    protected override Size MeasureOverride(Size available)
    {
        int columns=Columns(available.Width);double width=double.IsInfinity(available.Width)?columns*MinColumnWidth+Gap*(columns-1):available.Width,height=0;
        foreach(var row in Rows(columns)){double share=Math.Max(0,Share(row,columns,width));foreach(var child in row)child.Measure(new Size(share,double.PositiveInfinity));height+=row.Max(child=>child.DesiredSize.Height);}
        return new Size(width,height);
    }
    protected override Size ArrangeOverride(Size final)
    {
        int columns=Columns(final.Width);double top=0;
        foreach(var row in Rows(columns)){double share=Math.Max(0,Share(row,columns,final.Width)),height=row.Max(child=>child.DesiredSize.Height),left=0;foreach(var child in row){child.Arrange(new Rect(left,top,share,height));left+=share+Gap;}top+=height;}
        return final;
    }
}

// The totals of a form stand beside its commands while both are whole, and above them when they are not.
public sealed class SummaryBeside:Panel
{
    bool stacked;
    UIElement Summary=>Children[0];UIElement Commands=>Children[1];
    protected override Size MeasureOverride(Size available)
    {
        var free=new Size(double.PositiveInfinity,double.PositiveInfinity);Summary.Measure(free);Commands.Measure(free);stacked=Summary.DesiredSize.Width+Commands.DesiredSize.Width>available.Width;
        if(!stacked)return new Size(Summary.DesiredSize.Width+Commands.DesiredSize.Width,Math.Max(Summary.DesiredSize.Height,Commands.DesiredSize.Height));
        var line=new Size(available.Width,double.PositiveInfinity);Summary.Measure(line);Commands.Measure(line);return new Size(available.Width,Summary.DesiredSize.Height+Commands.DesiredSize.Height);
    }
    protected override Size ArrangeOverride(Size final)
    {
        double commands=stacked?final.Width:Commands.DesiredSize.Width,top=stacked?Summary.DesiredSize.Height:0,summary=Math.Min(final.Width,Summary.DesiredSize.Width);
        Summary.Arrange(new Rect(stacked?0:Math.Max(0,final.Width-commands-summary),0,summary,stacked?top:final.Height));Commands.Arrange(new Rect(final.Width-commands,top,commands,Math.Max(0,final.Height-top)));return final;
    }
}

// Shows the summary sentence a form already builds as one label and one figure per line; text that is not a list of figures is shown as it is.
public sealed partial class TotalsBlock:System.Windows.Controls.Grid
{
    [GeneratedRegex(@"  [+=|]  ")]private static partial Regex Separator();
    [GeneratedRegex(@"^(?<label>\D+?):? (?<value>-?[\d,]+\.\d{3})(?: (?<unit>JOD))?$")]private static partial Regex Pair();
    public static readonly DependencyProperty SummaryProperty=DependencyProperty.Register("Summary",typeof(string),typeof(TotalsBlock),new PropertyMetadata("",(owner,_)=>((TotalsBlock)owner).Build()));
    readonly ResourceDictionary resources;
    public TotalsBlock(TextBlock source,ResourceDictionary resources){this.resources=resources;SetBinding(SummaryProperty,new Binding(nameof(TextBlock.Text)){Source=source});}
    void Build()
    {
        string summary=(string)GetValue(SummaryProperty)??"";AutomationProperties.SetName(this,summary);Children.Clear();RowDefinitions.Clear();ColumnDefinitions.Clear();if(summary=="")return;
        var pairs=Separator().Split(summary).Select(part=>Pair().Match(part.Trim())).ToList();double body=UiTheme.Size(resources,"Type.Body");
        if(!pairs.All(pair=>pair.Success)){Children.Add(new TextBlock{Text=summary,FontSize=body,FontWeight=FontWeights.SemiBold,TextWrapping=TextWrapping.Wrap});return;}
        foreach(var width in new[]{GridLength.Auto,GridLength.Auto,GridLength.Auto})ColumnDefinitions.Add(new ColumnDefinition{Width=width});
        bool sum=summary.Contains("  =  ");string unit=pairs.Select(pair=>pair.Groups["unit"].Value).LastOrDefault(value=>value!="")??"";
        for(int row=0;row<pairs.Count;row++)
        {
            RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});bool result=row==pairs.Count-1&&(sum||pairs.Count==1),difference=!sum&&row==2;
            if(result&&sum){var rule=new Border{BorderBrush=UiTheme.Brush(resources,"Brush.Border"),BorderThickness=new Thickness(0,1,0,0)};SetRow(rule,row);SetColumnSpan(rule,3);Children.Add(rule);}
            var tone=UiTheme.Brush(resources,difference?"Brush.Danger":"Brush.Text");
            void Cell(string text,int column,bool strong,Brush brush,HorizontalAlignment side,Thickness margin)
            {
                var cell=new TextBlock{Text=text,FontSize=!result?body:UiTheme.Size(resources,column==1&&sum?"Type.Title":"Type.Section"),FontWeight=strong?FontWeights.SemiBold:FontWeights.Normal,Foreground=brush,HorizontalAlignment=side,VerticalAlignment=VerticalAlignment.Center,Margin=margin};
                if(column>0){cell.FlowDirection=FlowDirection.LeftToRight;Typography.SetNumeralAlignment(cell,FontNumeralAlignment.Tabular);}SetRow(cell,row);SetColumn(cell,column);Children.Add(cell);
            }
            double top=result&&sum?4:1;var quiet=UiTheme.Brush(resources,"Brush.Secondary");
            Cell(pairs[row].Groups["label"].Value.Trim(),0,result,result||difference?tone:quiet,HorizontalAlignment.Left,new Thickness(0,top,32,1));
            // The figure column ends on one physical edge in both languages.
            Cell(pairs[row].Groups["value"].Value,1,result||difference,tone,FlowDirection==FlowDirection.RightToLeft?HorizontalAlignment.Left:HorizontalAlignment.Right,new Thickness(0,top,0,1));
            if(result&&unit!="")Cell(unit,2,false,quiet,HorizontalAlignment.Left,new Thickness(8,top,0,1));
        }
    }
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs change){base.OnPropertyChanged(change);if(change.Property==FlowDirectionProperty&&resources!=null)Build();}
}

public sealed partial class MainWindow
{
    static readonly object FieldMark=new();
    // Neighbouring fields of a form share rows when the window is wide enough.
    void PairFields(StackPanel fields)
    {
        for(int start=0;start<fields.Children.Count;start++)
        {
            int count=0;while(start+count<fields.Children.Count&&fields.Children[start+count] is FrameworkElement{Tag:var tag}&&ReferenceEquals(tag,FieldMark))count++;
            if(count<2)continue;
            var run=fields.Children.Cast<UIElement>().Skip(start).Take(count).ToList();fields.Children.RemoveRange(start,count);fields.Children.Insert(start,Columns(2,run.ToArray()));
        }
    }
    FieldGrid Columns(int count,params UIElement[] fields){var grid=new FieldGrid{MaxColumns=count,MinColumnWidth=Math.Max(200,FontSize*(count>2?11:15))};foreach(var field in fields)grid.Children.Add(field);return grid;}
    static void AddCommands(WrapPanel panel,params Button[] commands){foreach(var command in commands){command.Margin=new Thickness(0,0,8,8);panel.Children.Add(command);}}
    // The fields of one line, set into the form and closed until the line is added or edited.
    Border LineEditor(StackPanel fields)=>new(){Child=fields,Background=UiTheme.Brush(Resources,"Brush.Sunken"),CornerRadius=new CornerRadius(8),Padding=new Thickness(16,12,16,4),Margin=new Thickness(0,0,0,12),Visibility=Visibility.Collapsed};
    // Separates the header of an entry form from the fields that describe one line of it.
    Border FormRule()=>new(){BorderBrush=UiTheme.Brush(Resources,"Brush.Divider"),BorderThickness=new Thickness(0,1,0,0),Margin=new Thickness(0,4,0,16)};
    // Commands at the end of a form move to its footer, main action last, where every form keeps it.
    static List<Button> TakeFormCommands(StackPanel fields,Func<Button,bool> isMain)
    {
        var commands=new List<Button>();
        while(fields.Children.Count>0&&!commands.Any(isMain))
        {
            var last=fields.Children[^1];
            if(last is Button button){fields.Children.Remove(button);commands.Insert(0,button);}
            else if(last is WrapPanel panel&&panel.Children.Count>0&&panel.Children.Cast<UIElement>().All(child=>child is Button)){var group=panel.Children.Cast<Button>().ToList();panel.Children.Clear();fields.Children.Remove(panel);commands.InsertRange(0,group);}
            else break;
        }
        if(commands.Count==0&&fields.Children.OfType<Button>().LastOrDefault() is Button submit){fields.Children.Remove(submit);commands.Add(submit);}
        return commands.OrderBy(isMain).ToList();
    }
    Border FormFooter(FrameworkElement? summary,IEnumerable<Button> commands)
    {
        var row=new DockPanel{LastChildFill=false};var actions=new WrapPanel{HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Bottom};
        foreach(var command in commands){command.Margin=new Thickness(8,4,0,4);actions.Children.Add(command);}
        // Totals stand on the side of the amount columns, next to the action that confirms them.
        DockPanel.SetDock(actions,Dock.Right);row.Children.Add(actions);
        // The main action keeps the end corner; when space is short only the other commands wrap.
        FrameworkElement content=row;
        if(actions.Children.Count>1&&actions.Children[^1] is Button main&&IsStyled(main,"PrimaryButton"))
        {
            actions.Children.Remove(main);main.VerticalAlignment=VerticalAlignment.Bottom;var split=new System.Windows.Controls.Grid();split.ColumnDefinitions.Add(new ColumnDefinition());split.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
            split.Children.Add(row);System.Windows.Controls.Grid.SetColumn(main,1);split.Children.Add(main);content=split;
        }
        if(summary!=null){summary.VerticalAlignment=VerticalAlignment.Center;summary.Margin=new Thickness(0,2,32,2);var beside=new SummaryBeside();beside.Children.Add(summary);beside.Children.Add(content);content=beside;}
        return new Border{Background=UiTheme.Brush(Resources,"Brush.Window"),BorderBrush=UiTheme.Brush(Resources,"Brush.Divider"),BorderThickness=new Thickness(0,1,0,0),Padding=new Thickness(24,8,24,8),Child=content};
    }
    // A short form should not leave half of its window empty.
    static void FitDialog(Window window,ScrollViewer? scroll)
    {
        if(scroll==null)return;window.UpdateLayout();double spare=scroll.ViewportHeight-scroll.ExtentHeight;
        if(scroll.Content is FrameworkElement content)spare=scroll.ViewportHeight-content.DesiredSize.Height;
        double height=Math.Max(window.MinHeight,window.ActualHeight-spare);if(spare<24||height>=window.ActualHeight)return;
        double shift=(window.ActualHeight-height)/2;window.Height=height;window.Top+=shift;
    }
}
