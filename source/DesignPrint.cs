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
    FormattedText Line(string text,FlowDirection direction)=>new(text,CultureInfo.InvariantCulture,direction,new Typeface(doc.FontFamily,FontStyles.Normal,FontWeights.Normal,FontStretches.Normal),11,ink,1){MaxTextWidth=Math.Max(1,doc.PageWidth-200)};
    // A long title wraps, and the page above it ends earlier.
    public double Depth=>Line(title,doc.FlowDirection).Height+20;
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
            var name=Line(title,doc.FlowDirection);bool arabic=doc.FlowDirection==FlowDirection.RightToLeft;double side=doc.PagePadding.Left,top=Math.Min(page.Size.Height-30,page.Size.Height-12-name.Height);
            var count=Line((number+1)+" / "+pages.PageCount,FlowDirection.LeftToRight);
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
        // Star widths of a printed table must not add up to more than 100: WPF then gives the last columns no room at all.
        double sum=widths.Sum();var table=new System.Windows.Documents.Table{CellSpacing=0,Margin=new(0)};foreach(double width in widths)table.Columns.Add(new TableColumn{Width=new GridLength(width/sum,GridUnitType.Star)});table.RowGroups.Add(new TableRowGroup());return table;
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
    NumberedPages PagesOf(FlowDocument doc)
    {
        var pages=new NumberedPages(doc,doc.Blocks.OfType<Paragraph>().FirstOrDefault() is Paragraph title?new TextRange(title.ContentStart,title.ContentEnd).Text:"",PrintBrush("Muted"));
        var padding=doc.PagePadding;if(pages.Depth>padding.Bottom)doc.PagePadding=new(padding.Left,padding.Top,padding.Right,pages.Depth);return pages;
    }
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
        // In Arabic the currency stands before the number, so the digits themselves can end where the amount column above them ends.
        bool arabic=doc.FlowDirection==FlowDirection.RightToLeft;const double Unit=.06,Label=.42;double edge=doc.Blocks.OfType<System.Windows.Documents.Table>().LastOrDefault()?.Tag is double above&&above>Unit+Label?above:.74;
        var table=arabic?PrintPart(doc,PrintTotals,new(0,0,0,16),edge-Unit-Label,Label,Unit,1-edge):PrintPart(doc,PrintTotals,new(0,0,0,16),1,1.1,.6);var row=new TableRow();row.Cells.Add(new TableCell());
        double size=strong?15:0;const string Currency=" JOD";bool split=arabic&&value.EndsWith(Currency);var line=PrintLine(split?value[..^Currency.Length]:value,size,strong:strong);bool figure=LatinDirection.IsLatin(value);if(figure)line.FlowDirection=FlowDirection.LeftToRight;line.TextAlignment=figure||!arabic?TextAlignment.Right:TextAlignment.Left;Typography.SetNumeralAlignment(line,FontNumeralAlignment.Tabular);
        var parts=new List<Paragraph>{PrintLine(label.Trim().TrimEnd(':'),size,strong?null:PrintBrush("Muted"),strong),line};
        if(arabic){var unit=PrintLine(split?Currency.Trim():"",strong:strong);unit.TextAlignment=TextAlignment.Right;parts.Insert(1,unit);}
        foreach(var text in parts)row.Cells.Add(new TableCell(text){Padding=new(arabic&&text==line?6:0,strong?6:3,arabic?0:text==line?6:0,strong?6:3),BorderBrush=PrintBrush(strong?"Ink":"Rule"),BorderThickness=new(0,strong?1:0,0,0)});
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
    // Widths in page units for one type size, or null when the figures and whole words do not all fit. Room left over goes to the text.
    double[]? PrintWidths(List<string> headers,List<List<string>> rows,List<bool> figures,double size,double page,bool force)
    {
        const double Padding=14;double Widest(IEnumerable<string> parts)=>TextWidth(parts,size);string[] Words(string text)=>text.Split([' ','\n'],StringSplitOptions.RemoveEmptyEntries);
        var least=new double[headers.Count];var wanted=new double[headers.Count];
        for(int column=0;column<headers.Count;column++)
        {
            int at=column;var values=rows.Where(row=>at<row.Count).Select(row=>row[at]).Distinct().ToList();double head=Widest(Words(headers[at])),whole=Widest(values.SelectMany(value=>value.Split('\n')));
            least[at]=(figures[at]?Math.Max(head,whole):Math.Max(head,Math.Min(Widest(values.SelectMany(Words)),page*.3)))+Padding;
            wanted[at]=Math.Max(least[at],Math.Min(whole+Padding,page*.5));
        }
        double free=page-least.Sum(),wish=wanted.Sum()-least.Sum();
        if(free<0){if(!force)return null;double words=least.Where((_,at)=>!figures[at]).Sum(),share=words>0?Math.Max(.4,(words+free)/words):1;return least.Select((width,at)=>figures[at]?width:width*share).ToArray();}
        if(wish>free)return least.Select((width,at)=>width+(wanted[at]-width)*free/wish).ToArray();
        double spare=free-wish;return wanted.Select((width,at)=>width+spare*((at==0?.4:0)+.6/headers.Count)).ToArray();
    }
    void DataTableBlock(FlowDocument doc,List<string> headers,List<List<string>> rows)
    {
        var figures=headers.Select((_,column)=>rows.Any(row=>column<row.Count&&row[column]!="")&&rows.All(row=>column>=row.Count||row[column]==""||PrintedFigure().IsMatch(row[column]))).ToList();
        double size=headers.Count>6?10.5:headers.Count>4?11.5:12.5,page=doc.PageWidth-doc.PagePadding.Left-doc.PagePadding.Right;double[]? widths;
        while((widths=PrintWidths(headers,rows,figures,size,page,size<=8.5))==null)size-=.5;
        var table=PrintGrid(widths);table.Margin=new(0,4,0,16);table.FontSize=size;var group=table.RowGroups[0];
        int amount=figures.LastIndexOf(true);if(amount>=0)table.Tag=widths.Take(amount).Sum()/widths.Sum();var totals=ReportTotal.Rows(rows);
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
        group.Rows.Add(Row(headers,true,false));for(int index=0;index<rows.Count;index++)group.Rows.Add(Row(rows[index],false,totals.Contains(index)));doc.Blocks.Add(table);
    }
    // A document on screen is a sheet: white, centred, with an edge, on the pale workspace.
    Border Sheet(FlowDocument doc,double height)
    {
        // The viewer does not paint its own background, so the page is the frame around it.
        var view=new FlowDocumentScrollViewer{Document=doc,Height=height,IsToolBarVisible=false,BorderThickness=new(0)};
        var page=new Border{Child=view,MaxWidth=doc.PageWidth+20,Background=PrintBrush("Paper"),BorderBrush=UiTheme.Brush(Resources,"Brush.Border"),BorderThickness=new(1)};
        return new Border{Child=page,Background=UiTheme.Brush(Resources,"Brush.Window"),CornerRadius=new(8),Padding=new(16),Margin=new(0,0,0,8)};
    }
}
