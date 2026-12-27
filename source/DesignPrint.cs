using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
namespace Hisab;

// The printed page: letterhead, facts, ruled tables and a totals block. It must read on A4 in black and white.
public sealed partial class MainWindow
{
    FlowDocument Page(string title,string company)
    {
        var doc=new FlowDocument{FontFamily=FontFamily,FontSize=13,FlowDirection=FlowDirection,PagePadding=new(42,42,42,54),ColumnWidth=double.PositiveInfinity,PageWidth=794,PageHeight=1123,Background=UiTheme.Brush(Resources,"Print.Paper"),Foreground=UiTheme.Brush(Resources,"Print.Ink"),TextAlignment=TextAlignment.Left,Tag=title};
        NumberSubstitution.SetSubstitution(doc,NumberSubstitutionMethod.European);
        var head=new Table{CellSpacing=0,Margin=new(0,0,0,16),BorderBrush=UiTheme.Brush(Resources,"Print.Ink"),BorderThickness=new(0,0,0,1.5)};head.Columns.Add(new(){Width=new(1,GridUnitType.Star)});head.Columns.Add(new(){Width=new(1,GridUnitType.Star)});
        var row=new TableRow();row.Cells.Add(new(Line(company,17,FontWeights.SemiBold)){Padding=new(0,0,12,10)});
        var name=Line(title,20,FontWeights.Medium);name.TextAlignment=TextAlignment.Right;row.Cells.Add(new(name){Padding=new(12,0,0,10)});
        head.RowGroups.Add(new(){Rows={row}});
        // Kept in a section so that the data tables stay the only tables at the top level of a report.
        doc.Blocks.Add(new Section(head));return doc;
    }
    static TableCell Letterhead(FlowDocument doc)=>((Table)((Section)doc.Blocks.FirstBlock).Blocks.FirstBlock).RowGroups[0].Rows[0].Cells[0];
    static Paragraph Line(string text,double size=0,FontWeight? weight=null)
    {
        var line=new Paragraph{Margin=new(0)};line.Inlines.AddRange(Ledger.Runs(text));if(size>0)line.FontSize=size;if(weight is FontWeight w)line.FontWeight=w;return line;
    }
    void Paragraph(FlowDocument doc,string text,bool bold=false)
    {
        if(string.IsNullOrWhiteSpace(text))return;var line=Line(text,0,bold?FontWeights.SemiBold:FontWeights.Normal);line.Margin=new(0,0,0,8);doc.Blocks.Add(line);
    }
    // Longer text runs the full width behind its quiet label.
    void Clause(FlowDocument doc,string label,string text)
    {
        var line=Line(label);line.Foreground=UiTheme.Brush(Resources,"Print.Soft");var words=new Span{Foreground=UiTheme.Brush(Resources,"Print.Ink")};words.Inlines.AddRange(Ledger.Runs(text));line.Inlines.Add(words);line.Margin=new(0,0,0,8);doc.Blocks.Add(line);
    }
    void Signature(FlowDocument doc,string text){var line=Line(text);line.Margin=new(0,28,0,12);doc.Blocks.Add(line);}
    // Consecutive facts share one block, two to a line: the label quiet, the value in ink.
    void Fact(FlowDocument doc,string label,object? value)
    {
        if(doc.Blocks.LastBlock is not Section{Tag:"facts"} block)
        {
            var grid=new Table{CellSpacing=0,Margin=new(0,0,0,12)};foreach(double width in new[]{1.0,2.1,1.0,2.1})grid.Columns.Add(new(){Width=new(width,GridUnitType.Star)});
            grid.RowGroups.Add(new());block=new Section(grid){Tag="facts"};doc.Blocks.Add(block);
        }
        var rows=((Table)block.Blocks.FirstBlock).RowGroups[0].Rows;if(rows.Count==0||rows[^1].Cells.Count==4)rows.Add(new());
        var words=Line(label.Trim().TrimEnd(':'));words.Foreground=UiTheme.Brush(Resources,"Print.Soft");
        rows[^1].Cells.Add(new(words){Padding=new(0,3,10,3)});rows[^1].Cells.Add(new(Line(value?.ToString()??"",0,FontWeights.Medium)){Padding=new(0,3,16,3)});
    }
    // Consecutive amounts share one block at the figures edge. One rule above a result, two beneath the final total.
    void Sum(FlowDocument doc,string label,string amount,LedgerTotal kind=LedgerTotal.None)
    {
        if(doc.Blocks.LastBlock is not Section{Tag:"totals"} block)
        {
            var grid=new Table{CellSpacing=0,Margin=new(0,0,0,16)};foreach(double width in new[]{1.25,1.0,.75})grid.Columns.Add(new(){Width=new(width,GridUnitType.Star)});
            grid.RowGroups.Add(new());block=new Section(grid){Tag="totals"};doc.Blocks.Add(block);
        }
        bool strong=kind!=LedgerTotal.None;var ink=UiTheme.Brush(Resources,"Print.Ink");var row=new TableRow{FontWeight=strong?FontWeights.SemiBold:FontWeights.Normal,FontSize=kind==LedgerTotal.Final?15:13};row.Cells.Add(new());
        row.Cells.Add(new(Line(label.Trim().TrimEnd(':'))){Padding=new(0,4,8,4),BorderBrush=ink,BorderThickness=new(0,strong?1:0,0,0)});
        var figure=Figure(amount);if(kind==LedgerTotal.Final){figure.BorderBrush=ink;figure.BorderThickness=new(0,0,0,1);figure.Padding=new(0,0,0,2);}
        row.Cells.Add(new(figure){Padding=new(0,4,0,kind==LedgerTotal.Final?2:4),BorderBrush=ink,BorderThickness=new(0,strong?1:0,0,kind==LedgerTotal.Final?1:0)});
        ((Table)block.Blocks.FirstBlock).RowGroups[0].Rows.Add(row);
    }
    static Paragraph Figure(string text)=>new(new Run(text)){Margin=new(0),FlowDirection=FlowDirection.LeftToRight,TextAlignment=TextAlignment.Right};
    void PrintTable(FlowDocument doc,IEnumerable<string> headers,IEnumerable<IEnumerable<string>> rows)
    {
        var names=headers.ToList();var data=rows.Select(r=>r.ToList()).ToList();Brush ink=UiTheme.Brush(Resources,"Print.Ink"),line=UiTheme.Brush(Resources,"Print.Line");
        var table=new Table{CellSpacing=0,Margin=new(0,4,0,14),FontSize=names.Count>8?9.5:names.Count>5?11:12.5};
        // A column holds figures when everything written in it is a number.
        bool Figures(int column){var cells=data.Where(r=>column<r.Count&&r[column].Length>0).ToList();return cells.Count>0&&cells.All(r=>decimal.TryParse(r[column],NumberStyles.Number,CultureInfo.InvariantCulture,out _));}
        var figures=names.Select((_,i)=>Figures(i)).ToList();int first=figures.IndexOf(true);
        for(int i=0;i<names.Count;i++)
        {
            int longest=data.Select(r=>i<r.Count?r[i].Length:0).Append(names[i].Split(' ').Max(w=>w.Length)+2).Max();
            table.Columns.Add(new(){Width=new(Math.Clamp(longest,figures[i]?9:8,figures[i]?16:34),GridUnitType.Star)});
        }
        TableCell Cell(string value,int column,bool head,bool last)
        {
            bool figure=column<figures.Count&&figures[column];Paragraph text;
            if(figure&&!head)text=Figure(value);else{text=Line(value);if(figure)text.TextAlignment=doc.FlowDirection==FlowDirection.RightToLeft?TextAlignment.Left:TextAlignment.Right;}
            return new(text){Padding=new(7,head?6:5,7,head?6:5),BorderBrush=head||last?ink:line,BorderThickness=new(0,head?1:0,0,head||last?1:.5),FontWeight=head?FontWeights.SemiBold:FontWeights.Normal};
        }
        var group=new TableRowGroup();table.RowGroups.Add(group);var top=new TableRow();for(int i=0;i<names.Count;i++)top.Cells.Add(Cell(names[i],i,true,false));group.Rows.Add(top);
        var totals=new TotalRowConverter();
        for(int r=0;r<data.Count;r++)
        {
            var row=new TableRow();if(data[r].Count>0&&first>0&&totals.Convert(data[r][0],typeof(LedgerTotal),"",CultureInfo.InvariantCulture) is not LedgerTotal.None)row.FontWeight=FontWeights.SemiBold;
            for(int i=0;i<data[r].Count;i++)row.Cells.Add(Cell(data[r][i],i,false,r==data.Count-1));group.Rows.Add(row);
        }
        doc.Blocks.Add(table);
    }
    // Every page carries the document name and its place in the set.
    DocumentPaginator Paged(FlowDocument doc)=>new PrintedPages(((IDocumentPaginatorSource)doc).DocumentPaginator,doc,UiTheme.Brush(Resources,"Print.Soft"),UiTheme.Brush(Resources,"Print.Line"));
    sealed class PrintedPages(DocumentPaginator pages,FlowDocument doc,Brush ink,Brush line):DocumentPaginator
    {
        public override bool IsPageCountValid=>pages.IsPageCountValid;
        public override int PageCount=>pages.PageCount;
        public override Size PageSize{get=>pages.PageSize;set=>pages.PageSize=value;}
        public override IDocumentPaginatorSource Source=>pages.Source;
        public override void ComputePageCount()=>pages.ComputePageCount();
        public override DocumentPage GetPage(int number)
        {
            if(!pages.IsPageCountValid)pages.ComputePageCount();var page=pages.GetPage(number);if(page==DocumentPage.Missing)return page;
            double left=doc.PagePadding.Left,right=page.Size.Width-doc.PagePadding.Right,top=page.Size.Height-doc.PagePadding.Bottom+10;bool rtl=doc.FlowDirection==FlowDirection.RightToLeft;
            FormattedText Words(string text,FlowDirection direction)=>new(text,CultureInfo.InvariantCulture,direction,new Typeface(doc.FontFamily,FontStyles.Normal,FontWeights.Normal,FontStretches.Normal),10,ink,1){MaxTextWidth=(right-left)*.8,MaxLineCount=1,Trimming=TextTrimming.CharacterEllipsis};
            var foot=new DrawingVisual();using(var draw=foot.RenderOpen())
            {
                draw.DrawLine(new Pen(line,.5),new(left,top),new(right,top));
                var count=Words((number+1)+" / "+pages.PageCount,FlowDirection.LeftToRight);draw.DrawText(count,new(rtl?left:right-count.Width,top+5));
                var name=Words(doc.Tag as string??"",doc.FlowDirection);draw.DrawText(name,new(rtl?right-name.MaxTextWidth:left,top+5));
            }
            var sheet=new ContainerVisual();sheet.Children.Add(page.Visual);sheet.Children.Add(foot);var printed=new DocumentPage(sheet,page.Size,page.BleedBox,page.ContentBox);printed.PageDestroyed+=(_,_)=>page.Dispose();return printed;
        }
    }
}
