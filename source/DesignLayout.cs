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
    [GeneratedRegex(@"[-+]?[A-Za-z0-9](?:[A-Za-z0-9.,:/%#+_-]*[A-Za-z0-9%])?(?:[ ""&'(),.:;#@*+→-]{1,4}[A-Za-z0-9](?:[A-Za-z0-9.,:/%#+_-]*[A-Za-z0-9%])?)*(?:(?<=[0-9])"")?")]
    private static partial Regex LatinRun();
    public static IEnumerable<Run> Runs(string text)
    {
        int position=0;
        foreach(Match match in LatinRun().Matches(text))
        {
            if(match.Index>position)yield return new Run(text[position..match.Index]);
            yield return new Run(match.Value){FlowDirection=FlowDirection.LeftToRight};position=match.Index+match.Length;
        }
        if(position<text.Length)yield return new Run(text[position..]);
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
    Border StatusPill(string word)
    {
        var tone=StatusTone.For(word);
        return new Border{Background=UiTheme.Brush(Resources,"Brush."+tone+"Tint"),CornerRadius=new CornerRadius(4),Padding=new Thickness(8,2,8,3),HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Center,Child=new TextBlock{Text=word,Foreground=UiTheme.Brush(Resources,"Brush."+tone),FontSize=UiTheme.Size(Resources,"Type.Caption")}};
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
