using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
namespace Hisab;

// Keeps codes, dates, signed numbers and currency as left-to-right runs inside Arabic, without touching the text itself.
public static partial class BidiText
{
    // Under ar-JO, WPF reorders a code that follows Arabic letters (SI-000001 becomes 000001-SI). General Arabic does not.
    public static readonly System.Windows.Markup.XmlLanguage Language=System.Windows.Markup.XmlLanguage.GetLanguage("ar-001");
    // Signs that belong to a Latin phrase join its words; " / ", " · " and " — " separate parts that keep the Arabic order.
    // A bracket that holds only Latin text, such as "(Yes / No)", is one phrase.
    [GeneratedRegex(@"\([A-Za-z][A-Za-z0-9 ./,&+'-]*\)|[-+]?[A-Za-z0-9](?:[A-Za-z0-9.,:/%#+_-]*[A-Za-z0-9%])?(?:[ ""&'(),.:;#@*+→-]{1,4}[A-Za-z0-9](?:[A-Za-z0-9.,:/%#+_-]*[A-Za-z0-9%])?)*(?:(?<=[0-9])"")?")]
    private static partial Regex LatinRun();
    public static IEnumerable<Run> Runs(string text)
    {
        int position=0;
        for(var match=LatinRun().Match(text);match.Success;match=LatinRun().Match(text,position))
        {
            if(match.Index>position)yield return new Run(text[position..match.Index]);
            position=PhraseEnd(text,match.Index,match.Index+match.Length);yield return new Run(text[match.Index..position]){FlowDirection=FlowDirection.LeftToRight};
        }
        if(position<text.Length)yield return new Run(text[position..]);
    }
    // A phrase keeps the brackets it opens; a bracket that closes something opened before it ends the phrase.
    static int PhraseEnd(string text,int start,int end)
    {
        var open=new Stack<int>();int Trim(int at){while(at>start+1&&text[at-1]==' ')at--;return at;}
        for(int at=start;at<end;at++)
        {
            if(text[at]=='(')open.Push(at);else if(text[at]==')'&&!open.TryPop(out _))return Trim(at);
        }
        while(open.Count>0&&end<text.Length&&text[end]==')'){open.Pop();end++;}
        // A bracket that goes on in Arabic, as in "JOD (0 للآجل)", is not part of the Latin phrase before it.
        return open.Count>0&&open.Last()>start?Trim(open.Last()):end;
    }
    // TextBlock.Text stays empty for text that was added as runs.
    public static string Read(TextBlock block)=>string.Concat(block.Inlines.OfType<Run>().Select(run=>run.Text));
    public static void Show(TextBlock block,string text)
    {
        if(!LatinRun().IsMatch(text)){block.Text=text;return;}
        block.Inlines.Clear();block.Inlines.AddRange(Runs(text));
    }
}

public sealed partial class MainWindow
{
    Button Styled(Button button,string style){button.Style=(Style)Resources[style];return button;}
    Button Danger(Button button)=>Styled(button,"DangerButton");
    bool IsStyled(Button button,string style)=>ReferenceEquals(button.Style,Resources[style]);
    static double TypeRole(double size,ResourceDictionary resources)=>UiTheme.Size(resources,size switch{>=26=>"Type.Title",>=21=>"Type.Section",>=17 or 0=>"Type.Body",_=>"Type.Label"});

    // A left-to-right figure that still sits at the reading start of its parent.
    TextBlock Figure(string value,double size,bool warnNegative=false)
    {
        var text=new TextBlock{Text=value,FontSize=size,FontWeight=FontWeights.SemiBold,FlowDirection=FlowDirection.LeftToRight,HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Center};
        Typography.SetNumeralAlignment(text,FontNumeralAlignment.Tabular);if(warnNegative&&value.StartsWith('-'))text.Foreground=UiTheme.Brush(Resources,"Brush.Danger");return text;
    }
    // When one balance has no room for its currency beside it, all of them show it underneath.
    static void StackCurrency(System.Windows.Controls.Primitives.UniformGrid overview)
    {
        const double Gap=8,CellPadding=41;var lines=overview.Children.OfType<Border>().Select(cell=>((StackPanel)cell.Child).Children.OfType<StackPanel>().Single()).ToList();
        overview.SizeChanged+=(_,e)=>
        {
            double room=e.NewSize.Width/overview.Columns-CellPadding;
            bool stacked=lines.Any(line=>{var currency=(FrameworkElement)line.Children[1];return line.Children[0].DesiredSize.Width+currency.DesiredSize.Width-currency.Margin.Left+Gap>room;});
            foreach(var line in lines){line.Orientation=stacked?Orientation.Vertical:Orientation.Horizontal;((FrameworkElement)line.Children[1]).Margin=new Thickness(stacked?0:Gap,0,0,4);}
        };
    }
    Border StatusPill(string word)
    {
        var tone=StatusTone.For(word);
        return new Border{Background=UiTheme.Brush(Resources,"Brush."+tone+"Tint"),CornerRadius=new CornerRadius(4),Padding=new Thickness(8,2,8,3),HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Center,Child=new TextBlock{Text=word,Foreground=UiTheme.Brush(Resources,"Brush."+tone),FontSize=UiTheme.Size(Resources,"Type.Caption")}};
    }
    // In a narrow window with large text the page needs the room more, so the rail's labels go back to a normal reading size.
    double RailWidth(Border rail,double window)
    {
        double normal=window<1000?Math.Min(216,FontSize*11):Math.Clamp(FontSize*(vm.Arabic?11.6:12.8),204,300);bool narrow=FontSize>20&&window<1200;
        if(narrow){rail.Resources["Type.Nav"]=17.0;rail.Resources["Type.Caption"]=Math.Min(16,UiTheme.Size(Resources,"Type.Caption"));rail.Resources["Nav.Height"]=40.0;}else{rail.Resources.Remove("Type.Nav");rail.Resources.Remove("Type.Caption");rail.Resources.Remove("Nav.Height");}
        return narrow?Math.Min(normal,216):normal;
    }
    // The rail's list ends on a whole entry above the settings; once it is scrolled, a fade shows that it goes on.
    static void WholeRows(DockPanel rail,ScrollViewer view,StackPanel entries)
    {
        view.VerticalAlignment=VerticalAlignment.Top;
        void Fit()
        {
            double room=rail.ActualHeight-rail.Children.OfType<FrameworkElement>().Where(part=>part!=view).Sum(part=>part.ActualHeight+part.Margin.Top+part.Margin.Bottom),used=0;if(room<=0)return;
            foreach(FrameworkElement entry in entries.Children){double next=used+entry.ActualHeight+entry.Margin.Top+entry.Margin.Bottom;if(next>room+.5)break;used=next;}
            double height=used>0?used:room;if(Math.Abs(view.MaxHeight-height)>.5)view.MaxHeight=height;
        }
        void Fade()
        {
            if(view.VerticalOffset<1||view.ViewportHeight<=0){view.OpacityMask=null;return;}
            double edge=24/view.ViewportHeight;bool more=view.VerticalOffset<view.ScrollableHeight-1;
            view.OpacityMask=new LinearGradientBrush(new GradientStopCollection{new(Colors.Transparent,0),new(Colors.Black,edge),new(Colors.Black,1-edge),new(more?Colors.Transparent:Colors.Black,1)},new Point(0,0),new Point(0,1));
        }
        rail.SizeChanged+=(_,_)=>Fit();entries.SizeChanged+=(_,_)=>Fit();view.ScrollChanged+=(_,_)=>Fade();
    }
    // Commands that need no selected row stay above the table; a border keeps them out of its command bar.
    Border PageActions(params Button[] commands)=>new(){Child=Actions(commands),Margin=new Thickness(0,0,0,4)};
    void AddQuiet(Border actions,params Button[] commands){foreach(var command in commands){Styled(command,"QuietButton");command.Margin=new Thickness(0,0,4,8);((WrapPanel)actions.Child).Children.Add(command);}}
    // On a page with several tables the command bar and its table are neighbours in the page itself.
    void AddTable(DataGrid table,params Button[] commands)
    {
        TableUi.SetEmptyText(table,T("لا توجد سجلات بعد","No records yet"));body.Children.Add(TableBar(table,commands));table.Margin=new Thickness(0,0,0,24);body.Children.Add(table);
    }
    Border TableBar(DataGrid table,params Button[] commands)
    {
        var bar=CommandBar(commands);bar.BorderBrush=table.BorderBrush;TableUi.SetCorner(table,new CornerRadius(0,0,8,8));return bar;
    }
    // Commands for the selected row, joined to the top edge of their table.
    Border CommandBar(IEnumerable<Button> commands,bool keepPrimary=false)
    {
        var bar=new WrapPanel();
        foreach(var command in commands)
        {
            if(IsStyled(command,"PrimaryButton")){if(!keepPrimary)Styled(command,"TonalButton");}
            else if(!IsStyled(command,"TonalButton")&&!IsStyled(command,"DangerButton"))Styled(command,"QuietButton");
            command.Margin=new Thickness(0,0,4,4);bar.Children.Add(command);
        }
        return new Border{Child=bar,Background=UiTheme.Brush(Resources,"Brush.Surface"),BorderBrush=UiTheme.Brush(Resources,"Brush.BorderSoft"),BorderThickness=new Thickness(1,1,1,0),CornerRadius=new CornerRadius(8,8,0,0),Padding=new Thickness(8,4,4,0)};
    }
}
