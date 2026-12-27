using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
namespace Hisab;

// The printed page: letterhead, facts, ruled tables and a totals block. It must read on A4 in black and white.
public sealed partial class MainWindow
{
    // The printed page on screen. In a narrow window the whole page is drawn smaller instead of scrolling sideways.
    static FlowDocumentScrollViewer PageView(FlowDocument doc,double height)
    {
        var view=new FlowDocumentScrollViewer{Document=doc,Height=height,IsToolBarVisible=false,MinZoom=40};
        view.SizeChanged+=(_,e)=>{if(e.WidthChanged)view.Zoom=Math.Clamp(Math.Floor((view.ActualWidth-20)/doc.PageWidth*100),40,100);};return view;
    }
    FlowDocument Page(string title,string company)
    {
        var doc=new FlowDocument{FontFamily=FontFamily,FontSize=13,FlowDirection=FlowDirection,PagePadding=new(42,66,42,54),ColumnWidth=double.PositiveInfinity,PageWidth=794,PageHeight=1123,Background=UiTheme.Brush(Resources,"Print.Paper"),Foreground=UiTheme.Brush(Resources,"Print.Ink"),TextAlignment=TextAlignment.Left,Tag=title};
        NumberSubstitution.SetSubstitution(doc,NumberSubstitutionMethod.European);
        var head=new Table{CellSpacing=0,Margin=new(0,0,0,16),BorderBrush=UiTheme.Brush(Resources,"Print.Ink"),BorderThickness=new(0,0,0,1.5)};Shares(head,[2,3]);
        var row=new TableRow();row.Cells.Add(new(Line(company,17,FontWeights.SemiBold)){Padding=new(0,0,12,10)});
        var name=Line(title,20,FontWeights.Medium);name.TextAlignment=TextAlignment.Right;row.Cells.Add(new(name){Padding=new(12,0,0,10)});
        head.RowGroups.Add(new(){Rows={row}});
        // Kept in a section so that the data tables stay the only tables at the top level of a report.
        doc.Blocks.Add(new Section(head));return doc;
    }
    // What a table needs so that later pages can repeat its headings and the totals can meet its last column.
    sealed record PrintHead(List<string> Names,List<bool> Figures,double[] Widths,double Size);
    const double PrintWidth=710;
    // WPF drops the last columns of a table when its star widths add up to more than about 100, so they always add up to 1.
    static void Shares(Table table,double[] widths){foreach(double width in widths)table.Columns.Add(new(){Width=new(width/widths.Sum(),GridUnitType.Star)});}
    static TableCell Letterhead(FlowDocument doc)=>((Table)((Section)doc.Blocks.FirstBlock).Blocks.FirstBlock).RowGroups[0].Rows[0].Cells[0];
    static Paragraph Line(string text,double size=0,FontWeight? weight=null)
    {
        var line=new Paragraph{Margin=new(0),KeepTogether=true};line.Inlines.AddRange(Ledger.Runs(text));if(size>0)line.FontSize=size;if(weight is FontWeight w)line.FontWeight=w;return line;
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
            var grid=new Table{CellSpacing=0,Margin=new(0,0,0,12)};Shares(grid,[1,2.1,1,2.1]);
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
            // The amounts end exactly under the last figures column of the table above them.
            var above=doc.Blocks.OfType<Table>().LastOrDefault()?.Tag as PrintHead;double column=Math.Max(130,above is {Figures:[..,true]}?above.Widths[^1]:0);
            var grid=new Table{CellSpacing=0,Margin=new(0,0,0,16)};Shares(grid,[PrintWidth-column-290,240,50,column]);grid.RowGroups.Add(new());block=new Section(grid){Tag="totals"};doc.Blocks.Add(block);
        }
        bool strong=kind!=LedgerTotal.None;var ink=UiTheme.Brush(Resources,"Print.Ink");var row=new TableRow{FontWeight=strong?FontWeights.SemiBold:FontWeights.Normal,FontSize=kind==LedgerTotal.Final?15:13};row.Cells.Add(new());
        row.Cells.Add(new(Line(label.Trim().TrimEnd(':'))){Padding=new(0,4,8,4),BorderBrush=ink,BorderThickness=new(0,strong?1:0,0,0)});
        const string unit=" JOD";bool money=amount.EndsWith(unit,StringComparison.Ordinal);var mark=Figure(money?unit.Trim():"");mark.FontSize=11;mark.FontWeight=FontWeights.Normal;mark.Foreground=UiTheme.Brush(Resources,"Print.Soft");
        row.Cells.Add(new(mark){Padding=new(0,kind==LedgerTotal.Final?7:5,0,0),BorderBrush=ink,BorderThickness=new(0,strong?1:0,0,0)});
        row.Cells.Add(TotalFigure(Figure(money?amount[..^unit.Length]:amount),4,kind,ink));
        ((Table)block.Blocks.FirstBlock).RowGroups[0].Rows.Add(row);
    }
    static TableCell TotalFigure(Paragraph figure,double space,LedgerTotal kind,Brush ink)
    {
        bool final=kind==LedgerTotal.Final;if(final){figure.BorderBrush=ink;figure.BorderThickness=new(0,0,0,1);figure.Padding=new(0,0,0,2);}
        return new(figure){Padding=new(7,space,7,final?2:space),BorderBrush=ink,BorderThickness=new(0,kind==LedgerTotal.None?0:1,0,final?1:0)};
    }
    static Paragraph Figure(string text)=>new(new Run(text)){Margin=new(0),FlowDirection=FlowDirection.LeftToRight,TextAlignment=TextAlignment.Right};
    void PrintTable(FlowDocument doc,IEnumerable<string> headers,IEnumerable<IEnumerable<string>> rows)
    {
        var names=headers.ToList();var data=rows.Select(r=>r.ToList()).ToList();Brush ink=UiTheme.Brush(Resources,"Print.Ink"),line=UiTheme.Brush(Resources,"Print.Line");
        var table=new Table{CellSpacing=0,Margin=new(0,4,0,14),FontSize=names.Count switch{>8=>9.5,8=>10,>5=>11,_=>12.5}};
        // A column holds figures when everything written in it is a number.
        bool Figures(int column){var cells=data.Where(r=>column<r.Count&&r[column].Length>0).ToList();return cells.Count>0&&cells.All(r=>decimal.TryParse(r[column],NumberStyles.Number,CultureInfo.InvariantCulture,out _));}
        var figures=names.Select((_,i)=>Figures(i)).ToList();
        // Figures get the width they need on one line first; the words share what is left by how long they are.
        int Longest(int column)=>data.Select(r=>column<r.Count?r[column].Length:0).DefaultIfEmpty(0).Max();int LongWord(int column)=>HeadParts(names[column],true).Max(w=>w.Length);
        // Dates and document numbers stay on one line as well.
        bool Coded(int column)=>Longest(column)<=24&&data.Count(r=>column<r.Count&&r[column].Any(char.IsAsciiDigit))*2>data.Count;
        double glyph=table.FontSize*.62;var widths=names.Select((_,i)=>figures[i]||Coded(i)?Math.Max(Longest(i),LongWord(i))*glyph+16:0).ToArray();
        // An amount column wide enough for the totals block that may follow it.
        if(figures.Count>0&&figures[^1]&&names.Count<7)widths[^1]=Math.Max(130,widths[^1]);
        // A word is never broken: each remaining column starts at its longest word and grows with its text.
        var open=Enumerable.Range(0,names.Count).Where(i=>widths[i]==0).ToList();double Words(int column)=>Math.Clamp(Math.Max(Longest(column),LongWord(column)+2),8,34);
        double Least(int column)=>Math.Min(16,data.Where(r=>column<r.Count).SelectMany(r=>r[column].Split(' ',StringSplitOptions.RemoveEmptyEntries)).Select(w=>w.Length).Append(LongWord(column)).Max())*glyph+16;
        double left=Math.Max(0,PrintWidth-widths.Sum()-open.Sum(Least)),words=open.Sum(Words);foreach(int i in open)widths[i]=Least(i)+left*Words(i)/words;
        // When the page is too narrow, dates and codes wrap at a space first, then words give way; a figure never breaks.
        double over=widths.Sum()-PrintWidth;foreach(int i in Enumerable.Range(0,names.Count).Where(i=>!figures[i]&&!open.Contains(i))){double give=Math.Clamp(widths[i]-Least(i),0,Math.Max(0,over));widths[i]-=give;over-=give;}
        double spareWords=open.Sum(i=>widths[i]-56);if(over>0&&spareWords>0){double part=Math.Min(1,over/spareWords);foreach(int i in open)widths[i]-=(widths[i]-56)*part;}
        // A lone word column must not push the figures to the far edge, so spare width is shared by the figures too.
        if(figures.Count(f=>f)>1&&widths.Max()>PrintWidth*.52){int wide=Array.IndexOf(widths,widths.Max());double spare=widths[wide]-PrintWidth*.52;widths[wide]-=spare;for(int i=0;i<widths.Length;i++)if(figures[i])widths[i]+=spare/figures.Count(f=>f);}
        Shares(table,widths);table.Tag=new PrintHead(names,figures,widths.Select(w=>w/widths.Sum()*PrintWidth).ToArray(),table.FontSize);
        bool subtotals=names.Count>1&&HasSubtotals(data.Select(r=>r.Count>1?r[1]:""));
        TableCell Cell(string value,int column,bool head,bool last,LedgerTotal kind,bool middle=false)
        {
            // The same emphasis as on screen: a rule above each result, a double rule beneath a final figure.
            if(kind!=LedgerTotal.None&&column<figures.Count&&figures[column]&&value.Length>0){var total=TotalFigure(Figure(value),5,kind,ink);total.FontWeight=FontWeights.SemiBold;if(kind!=LedgerTotal.Final){total.BorderBrush=ink;total.BorderThickness=new(0,1,0,last?1:.5);}return total;}
            bool figure=column<figures.Count&&figures[column];Paragraph text;
            if(figure&&!head)text=Figure(value);else{text=Line(value);if(figure)text.TextAlignment=doc.FlowDirection==FlowDirection.RightToLeft?TextAlignment.Left:TextAlignment.Right;}
            return new(text){Padding=new(7,head?6:5,7,head?6:5),BorderBrush=head||last?ink:line,BorderThickness=new(0,head?1:0,0,head||last?1:.5),FontWeight=head||kind!=LedgerTotal.None?FontWeights.SemiBold:middle?FontWeights.Medium:FontWeights.Normal};
        }
        var group=new TableRowGroup();table.RowGroups.Add(group);var top=new TableRow();for(int i=0;i<names.Count;i++)top.Cells.Add(Cell(names[i],i,true,false,LedgerTotal.None));group.Rows.Add(top);
        var totals=new TotalRowConverter();
        for(int r=0;r<data.Count;r++)
        {
            var row=new TableRow();var kind=data[r].Count>0&&figures.IndexOf(true)>0?(LedgerTotal)totals.Convert(data[r][0],typeof(LedgerTotal),"",CultureInfo.InvariantCulture):LedgerTotal.None;
            bool middle=subtotals&&data[r].Count>1&&subtotalMarks.Contains(data[r][1]);for(int i=0;i<data[r].Count;i++)row.Cells.Add(Cell(data[r][i],i,false,r==data.Count-1,kind,middle));group.Rows.Add(row);
        }
        doc.Blocks.Add(table);
    }
    // Every page carries the document name and its place in the set; a table that continues repeats its headings.
    DocumentPaginator Paged(FlowDocument doc)=>new PrintedPages((DynamicDocumentPaginator)((IDocumentPaginatorSource)doc).DocumentPaginator,doc,UiTheme.Brush(Resources,"Print.Soft"),UiTheme.Brush(Resources,"Print.Line"));
    sealed class PrintedPages(DynamicDocumentPaginator pages,FlowDocument doc,Brush soft,Brush line):DocumentPaginator
    {
        public override bool IsPageCountValid=>pages.IsPageCountValid;
        public override int PageCount=>pages.PageCount;
        public override Size PageSize{get=>pages.PageSize;set=>pages.PageSize=value;}
        public override IDocumentPaginatorSource Source=>pages.Source;
        public override void ComputePageCount()=>pages.ComputePageCount();
        // The table whose rows run over from the page before, if any.
        PrintHead? Continued(DocumentPage page)
        {
            if(pages.GetPagePosition(page) is not TextPointer start)return null;DependencyObject? place=start.Parent;while(place is TextElement element&&place is not Table)place=element.Parent;
            return place is Table{Tag:PrintHead head} table&&start.CompareTo(table.RowGroups[0].Rows[0].ContentEnd)>0?head:null;
        }
        public override DocumentPage GetPage(int number)
        {
            if(!pages.IsPageCountValid)pages.ComputePageCount();var page=pages.GetPage(number);if(page==DocumentPage.Missing)return page;
            double left=doc.PagePadding.Left,right=page.Size.Width-doc.PagePadding.Right,top=page.Size.Height-doc.PagePadding.Bottom+10;bool rtl=doc.FlowDirection==FlowDirection.RightToLeft;
            var sheet=new ContainerVisual();sheet.Children.Add(page.Visual);
            void Rule(double y,Brush brush,double thickness){var rule=new DrawingVisual();using(var draw=rule.RenderOpen())draw.DrawLine(new Pen(brush,thickness),new(left,y),new(right,y));sheet.Children.Add(rule);}
            // Codes and dates keep their order here too, so the words are laid out as runs.
            TextBlock Words(string text,double width,double size,bool physicalRight)
            {
                var block=new TextBlock{FontFamily=doc.FontFamily,FontSize=size,FlowDirection=doc.FlowDirection,TextAlignment=physicalRight==rtl?TextAlignment.Left:TextAlignment.Right,TextWrapping=TextWrapping.Wrap};block.Inlines.AddRange(Ledger.Runs(text));
                block.Width=width;return block;
            }
            void Place(TextBlock block,double x,double y){block.Measure(new(block.Width,double.PositiveInfinity));block.Arrange(new(x,y,block.Width,block.DesiredSize.Height));sheet.Children.Add(block);}
            Rule(top,line,.5);double wide=(right-left)*.8;var name=Words(doc.Tag as string??"",wide,10,rtl);name.Foreground=soft;Place(name,rtl?right-wide:left,top+5);
            var count=Words((number+1)+" / "+pages.PageCount,60,10,!rtl);count.Foreground=soft;Place(count,rtl?left:right-60,top+5);
            if(Continued(page) is PrintHead head)
            {
                double share=(right-left)/PrintWidth,edge=rtl?right:left,foot=doc.PagePadding.Top-3;var blocks=new List<(TextBlock Block,double X)>();
                for(int i=0;i<head.Names.Count;i++)
                {
                    double width=head.Widths[i]*share;if(rtl)edge-=width;var block=Words(head.Names[i],width-14,Math.Min(head.Size,10.5),head.Figures[i]||rtl);block.TextWrapping=TextWrapping.Wrap;block.FontWeight=FontWeights.SemiBold;block.Foreground=doc.Foreground;block.LineHeight=block.FontSize*1.3;
                    blocks.Add((block,edge+7));if(!rtl)edge+=width;
                }
                foreach(var (block,x) in blocks){block.Measure(new(block.Width,double.PositiveInfinity));Place(block,x,Math.Max(10,foot-3-block.DesiredSize.Height));}
                Rule(foot,doc.Foreground,1);
            }
            var printed=new DocumentPage(sheet,page.Size,page.BleedBox,page.ContentBox);printed.PageDestroyed+=(_,_)=>page.Dispose();return printed;
        }
    }
}
