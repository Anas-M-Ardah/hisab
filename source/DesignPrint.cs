using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
namespace Hisab;

// Adds the document title and page number under each page of a printed document that runs past one page.
public sealed class NumberedPages(FlowDocument doc,string title,Brush ink):DocumentPaginator
{
    readonly DocumentPaginator pages=((IDocumentPaginatorSource)doc).DocumentPaginator;
    public override bool IsPageCountValid=>pages.IsPageCountValid;
    public override int PageCount=>pages.PageCount;
    public override Size PageSize{get=>pages.PageSize;set=>pages.PageSize=value;}
    public override IDocumentPaginatorSource Source=>pages.Source;
    public override void ComputePageCount()=>pages.ComputePageCount();
    public override DocumentPage GetPage(int number)
    {
        var page=pages.GetPage(number);if(!pages.IsPageCountValid)pages.ComputePageCount();if(page==DocumentPage.Missing||pages.PageCount<2)return page;
        var footer=new DrawingVisual();
        using(var drawing=footer.RenderOpen())
        {
            // The clear rectangle keeps the page bounds, so a preview of the page is not rescaled.
            drawing.DrawRectangle(Brushes.Transparent,null,new Rect(page.Size));
            FormattedText Line(string text,FlowDirection direction)=>new(text,CultureInfo.InvariantCulture,direction,new Typeface(doc.FontFamily,FontStyles.Normal,FontWeights.Normal,FontStretches.Normal),11,ink,1){MaxTextWidth=Math.Max(1,page.Size.Width-200),MaxLineCount=1,Trimming=TextTrimming.CharacterEllipsis};
            bool arabic=doc.FlowDirection==FlowDirection.RightToLeft;double side=doc.PagePadding.Left,top=page.Size.Height-30;
            var name=Line(title,doc.FlowDirection);var count=Line((number+1)+" / "+pages.PageCount,FlowDirection.LeftToRight);
            drawing.DrawText(name,new Point(arabic?page.Size.Width-side-name.MaxTextWidth:side,top));
            drawing.DrawText(count,new Point(arabic?side:page.Size.Width-side-count.Width,top));
        }
        var sheet=new ContainerVisual();sheet.Children.Add(page.Visual);sheet.Children.Add(footer);return new DocumentPage(sheet,page.Size,page.BleedBox,page.ContentBox);
    }
}

public sealed partial class MainWindow
{
    static readonly object PrintHead=new(),PrintFacts=new(),PrintTotals=new();
    [GeneratedRegex(@"^-?(?:0|[1-9][\d,]*)(?:\.\d+)?$")]private static partial Regex PrintedFigure();
    Brush PrintBrush(string name)=>UiTheme.Brush(Resources,"Brush.Print"+name);
    static Paragraph PrintLine(string text,double size=0,Brush? ink=null,bool strong=false)
    {
        var line=new Paragraph{Margin=new(0)};line.Inlines.AddRange(BidiText.Runs(text));if(size>0)line.FontSize=size;if(ink!=null)line.Foreground=ink;if(strong)line.FontWeight=FontWeights.SemiBold;return line;
    }
    static System.Windows.Documents.Table PrintGrid(params double[] widths)
    {
        var table=new System.Windows.Documents.Table{CellSpacing=0,Margin=new(0)};foreach(double width in widths)table.Columns.Add(new TableColumn{Width=new GridLength(width,GridUnitType.Star)});table.RowGroups.Add(new TableRowGroup());return table;
    }
    // Layout tables sit inside a section: only the data tables of a document are its direct blocks.
    static System.Windows.Documents.Table PrintPart(FlowDocument doc,object part,Thickness margin,params double[] widths)
    {
        if(doc.Blocks.LastBlock is Section{Tag:var tag} last&&ReferenceEquals(tag,part))return (System.Windows.Documents.Table)last.Blocks.FirstBlock;
        var table=PrintGrid(widths);doc.Blocks.Add(new Section(table){Tag=part,Margin=margin});return table;
    }
    void Letterhead(FlowDocument doc,string company,string title)
    {
        doc.TextAlignment=TextAlignment.Left;doc.Foreground=PrintBrush("Ink");var head=PrintGrid(2,1);var row=new TableRow();row.Cells.Add(new TableCell(PrintLine(company,22,strong:true)));row.Cells.Add(new TableCell());head.RowGroups[0].Rows.Add(row);
        doc.Blocks.Add(new Section(head){Tag=PrintHead,Padding=new(0,0,0,10),Margin=new(0,0,0,16),BorderBrush=PrintBrush("Ink"),BorderThickness=new(0,0,0,1.5)});
        var name=PrintLine(title,19,strong:true);name.Margin=new(0,0,0,14);doc.Blocks.Add(name);
    }
    NumberedPages PagesOf(FlowDocument doc)=>new(doc,doc.Blocks.OfType<Paragraph>().FirstOrDefault() is Paragraph title?new TextRange(title.ContentStart,title.ContentEnd).Text:"",PrintBrush("Muted"));
    static void PlaceLogo(FlowDocument doc,Image logo)
    {
        if(doc.Blocks.FirstBlock is Section{Blocks.FirstBlock:System.Windows.Documents.Table head}){logo.HorizontalAlignment=HorizontalAlignment.Right;head.RowGroups[0].Rows[0].Cells[1].Blocks.Add(new BlockUIContainer(logo));}
    }
    // Facts about the document, three to a row, each under its own label.
    void Detail(FlowDocument doc,string label,string? value)
    {
        value??="";var rows=PrintPart(doc,PrintFacts,new(0,0,0,8),1,1.6,1).RowGroups[0].Rows;bool wide=value.Length>60;
        if(rows.Count==0||wide||rows[^1].Cells.Sum(cell=>cell.ColumnSpan)>=3)rows.Add(new TableRow());
        var fact=new TableCell(PrintLine(label.Trim().TrimEnd(':'),11,PrintBrush("Muted"))){Padding=new(0,0,16,8),ColumnSpan=wide?3:1};fact.Blocks.Add(PrintLine(value,strong:!wide));rows[^1].Cells.Add(fact);
    }
    void DetailLine(FlowDocument doc,string text)
    {
        if(doc.Blocks.LastBlock is Section{Blocks.FirstBlock:System.Windows.Documents.Table facts,Tag:var tag}&&ReferenceEquals(tag,PrintFacts))facts.RowGroups[0].Rows[^1].Cells[^1].Blocks.Add(PrintLine(text));else Paragraph(doc,text);
    }
    // Totals share one block at the end edge of the page, with every figure on one line.
    void Amount(FlowDocument doc,string label,string value,bool strong=false)
    {
        var table=PrintPart(doc,PrintTotals,new(0,0,0,16),1,1.1,.6);var row=new TableRow();row.Cells.Add(new TableCell());
        double size=strong?15:0;var line=PrintLine(value,size,strong:strong);bool figure=LatinDirection.IsLatin(value);if(figure)line.FlowDirection=FlowDirection.LeftToRight;line.TextAlignment=figure||doc.FlowDirection==FlowDirection.LeftToRight?TextAlignment.Right:TextAlignment.Left;Typography.SetNumeralAlignment(line,FontNumeralAlignment.Tabular);
        foreach(var text in new[]{PrintLine(label.Trim().TrimEnd(':'),size,strong?null:PrintBrush("Muted"),strong),line})row.Cells.Add(new TableCell(text){Padding=new(0,strong?6:3,0,strong?6:3),BorderBrush=PrintBrush(strong?"Ink":"Rule"),BorderThickness=new(0,strong?1:0,0,0)});
        table.RowGroups[0].Rows.Add(row);
    }
    void Clause(FlowDocument doc,string label,string text)
    {
        var line=new Paragraph{FontSize=12,Margin=new(0,0,0,6)};line.Inlines.Add(new Run(label){FontWeight=FontWeights.SemiBold});line.Inlines.AddRange(BidiText.Runs(text));doc.Blocks.Add(line);
    }
    void Notice(FlowDocument doc,string text)
    {
        var line=PrintLine(text,14,strong:true);line.BorderBrush=PrintBrush("Ink");line.BorderThickness=new(1.5);line.Padding=new(10,6,10,6);line.Margin=new(0,0,0,14);doc.Blocks.Add(line);
    }
    void Signature(FlowDocument doc,string text){var line=PrintLine(text);line.Margin=new(0,28,0,10);doc.Blocks.Add(line);}
    // A figure column needs room for its longest number; text columns share the rest by how much they hold.
    static double PrintWidth(string header,List<string> values,bool figure)
    {
        int word=header.Split(' ').Max(part=>part.Length),longest=values.Select(value=>value.Length).DefaultIfEmpty(0).Max();
        return figure?Math.Clamp(Math.Max(word,longest)+2,8,16):Math.Clamp(Math.Max(word+2,longest),10,34);
    }
    void DataTableBlock(FlowDocument doc,List<string> headers,List<List<string>> rows)
    {
        var figures=headers.Select((_,column)=>rows.Any(row=>column<row.Count&&row[column]!="")&&rows.All(row=>column>=row.Count||row[column]==""||PrintedFigure().IsMatch(row[column]))).ToList();
        var table=PrintGrid(headers.Select((header,column)=>PrintWidth(header,rows.Where(row=>column<row.Count).Select(row=>row[column]).ToList(),figures[column])).ToArray());
        table.Margin=new(0,4,0,16);table.FontSize=headers.Count>6?10.5:headers.Count>4?11.5:12.5;var group=table.RowGroups[0];
        TableRow Row(List<string> values,bool header,bool total)
        {
            var row=new TableRow();if(header)row.Background=PrintBrush("Head");
            for(int column=0;column<values.Count;column++)
            {
                bool figure=column<figures.Count&&figures[column];var line=PrintLine(values[column],strong:header||total);
                if(figure){bool arabic=doc.FlowDirection==FlowDirection.RightToLeft;if(!header)line.FlowDirection=FlowDirection.LeftToRight;line.TextAlignment=header&&arabic?TextAlignment.Left:TextAlignment.Right;Typography.SetNumeralAlignment(line,FontNumeralAlignment.Tabular);}
                row.Cells.Add(new TableCell(line){Padding=new(6,header?6:5,6,header?6:5),BorderBrush=PrintBrush(header||total?"Ink":"Rule"),BorderThickness=header?new(0,1,0,1):total?new(0,1,0,.5):new(0,0,0,.5)});
            }
            return row;
        }
        group.Rows.Add(Row(headers,true,false));for(int index=0;index<rows.Count;index++)group.Rows.Add(Row(rows[index],false,index>=rows.Count-3&&rows[index].Count>0&&ReportTotal.IsTotal(rows[index][0])));doc.Blocks.Add(table);
    }
}
