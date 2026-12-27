using System.Collections.Specialized;
using System.Data;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Threading;
namespace Hisab;

// Keeps every name and figure of a table whole at the size the user chose: names wrap, then the space inside the cells gives way,
// and then the less important columns move to a second line of the same row (DesignRecord.cs).
public sealed partial class MainWindow
{
    const double TightEdge=7,ScrollbarWidth=12;
    // A record opens into columns again only with this much room to spare, more than a scrollbar takes, so the two never alternate.
    const double UnfoldRoom=24;
    const int MostFoldsPerLayout=6;
    // What a column looks like when there is room for everything. Width is what the screen asked for.
    sealed record ColumnRoom(DataGridColumn Column,DataGridLength Width,double Least,double Heading,Style? Cell,Style? Header);
    double TextWidth(IEnumerable<string> parts,double size)
    {
        var face=new Typeface(FontFamily,FontStyles.Normal,FontWeights.SemiBold,FontStretches.Normal);double dpi=VisualTreeHelper.GetDpi(this).PixelsPerDip;
        // Measuring the longest few is enough, and keeps a report of thousands of rows quick. Figures and codes are drawn with digits of one width, that of the zero.
        return Math.Ceiling(parts.OrderByDescending(part=>part.Length).Take(8).Select(part=>new FormattedText(string.Concat(part.Select(letter=>char.IsAsciiDigit(letter)?'0':letter)),CultureInfo.InvariantCulture,FlowDirection.LeftToRight,face,size,Brushes.Black,dpi).WidthIncludingTrailingWhitespace).DefaultIfEmpty(0).Max());
    }
    static string ColumnPath(DataGridColumn column)=>((column as DataGridBoundColumn)?.Binding as Binding)?.Path.Path.Trim('[',']')??column.SortMemberPath;
    static bool GivesWay(DataGridColumn column)=>column is DataGridTextColumn&&!column.SortMemberPath.EndsWith("_numeric")&&!FigureFields.Contains(ColumnPath(column))&&!CodeFields.Contains(ColumnPath(column))&&!NumericPaths.Contains(ColumnPath(column));
    // The least a wrapping name gets: some nine letters, and more for a long one, so it takes a few lines and not a tall stack of words.
    static double NameRoom(double whole,double size,bool tight)=>Math.Min(whole,Math.Max(size*(tight?8:9)-24,Math.Min(whole/4,size*12)));
    // What the rows show in one column. Lines being entered are records, so their own binding reads them.
    static IEnumerable<string> ShownValues(DataGrid grid,DataGridColumn column)
    {
        string field=ColumnPath(column).Replace("_numeric","");
        if(grid.ItemsSource is DataView{Table:{} table})return table.Columns.Contains(field)?table.Rows.Cast<DataRow>().Select(row=>row[field]?.ToString()??"").Distinct():[];
        return column is DataGridBoundColumn bound?grid.Items.Cast<object>().Select(item=>{var probe=new TextBlock{DataContext=item};probe.SetBinding(TextBlock.TextProperty,bound.Binding);return probe.Text;}).Distinct():[];
    }

    // The text of report columns and the space around it, measured when the report is shaped.
    sealed record ReportText(double Heading,double Content);
    static readonly DependencyProperty ReportTextProperty=DependencyProperty.RegisterAttached("ReportText",typeof(Dictionary<DataGridColumn,ReportText>),typeof(MainWindow));
    static readonly DependencyProperty FitterProperty=DependencyProperty.RegisterAttached("Fitter",typeof(Action<double>),typeof(MainWindow));
    // The widths a screen sets after building its table are read at the first layout, and are what the table returns to when there is room.
    void FitColumns(DataGrid grid)
    {
        bool arabic=TableArabic;ColumnRoom[]? natural=null;ColumnRoom[] order=[];(bool Tight,int Folded) now=(false,0);int folds=0;var given=new Dictionary<DataGridColumn,double>();var unit=ScrollUnit.Pixel;
        void Fit(double room)
        {
            if(room<=0||grid.Columns.Count==0)return;double size=UiTheme.Size(Resources,"Type.Table"),label=UiTheme.Size(Resources,"Type.Label"),caption=UiTheme.Size(Resources,"Type.Caption");
            var report=(Dictionary<DataGridColumn,ReportText>?)grid.GetValue(ReportTextProperty);
            if(natural==null)
            {
                natural=grid.Columns.Select(column=>new ColumnRoom(column,column.Width,Math.Max(column.MinWidth,grid.MinColumnWidth),HeaderWord(column.Header?.ToString()??"",label),(column as DataGridBoundColumn)?.ElementStyle,column.HeaderStyle)).ToArray();
                order=natural.OrderBy(one=>ColumnRank(grid,one.Column,report!=null)).ToArray();unit=VirtualizingPanel.GetScrollUnit(grid);
                foreach(var one in natural)if(one.Column is DataGridBoundColumn bound){TableUi.SetEdges(bound,Own(one.Cell,MarginProperty));bound.ElementStyle=CellStyle(one.Cell,CodeFields.Contains(ColumnPath(bound)));}
            }
            Dictionary<DataGridColumn,(double Whole,double Word)> measured=new();
            (double Whole,double Word) Text(DataGridColumn column)
            {
                if(measured.TryGetValue(column,out var known))return known;bool badge=StatusFields.Contains(ColumnPath(column));if(column is not DataGridBoundColumn&&!badge)return measured[column]=(double.PositiveInfinity,0);
                var values=ShownValues(grid,column).ToList();return measured[column]=(TextWidth(values,badge?caption:size)+2,GivesWay(column)?Math.Min(size*8,TextWidth(values.SelectMany(value=>value.Split(' ')),size)+2):0);
            }
            // A pill keeps its own padding and margin. A code too long for any table wraps like a name.
            double Content(DataGridColumn column)=>Text(column).Whole+(StatusFields.Contains(ColumnPath(column))?16+24-2*TightEdge:0);
            bool LongCode(DataGridColumn column)=>column is DataGridBoundColumn&&CodeFields.Contains(ColumnPath(column))&&Text(column).Whole>size*16;
            double Need(ColumnRoom one,bool tight,bool last)
            {
                bool figure=FigureFields.Contains(ColumnPath(one.Column))||NumericPaths.Contains(ColumnPath(one.Column));double bar=last?ScrollbarWidth:0,edges=tight?2*TightEdge:figure?12+FigureEdge:24;if(report!=null)return tight&&report.TryGetValue(one.Column,out var least)?Math.Max(least.Heading,least.Content)+2+edges+bar:one.Least+(arabic?bar:0);
                double floor=tight?0:one.Least,heading=one.Heading-24+4,content=Content(one.Column);
                if(GivesWay(one.Column)||LongCode(one.Column))return Math.Max(floor,Math.Max(Math.Max(heading,Text(one.Column).Word),NameRoom(content,size,tight))+edges);
                return double.IsInfinity(content)?one.Least-(tight?24-2*TightEdge:0):Math.Max(floor,Math.Max(heading,content)+edges+bar);
            }
            ColumnRoom[] Shown(int folded){var gone=order.Take(folded).ToHashSet();return natural.Where(one=>!gone.Contains(one)).ToArray();}
            bool Fits(int folded,bool tight){var shown=Shown(folded);return shown.Sum(one=>Need(one,tight,one==shown[^1]))<=room-1-(folded<now.Folded?UnfoldRoom:0);}
            int count=0;while(count<natural.Length-1&&!Fits(count,true))count++;
            if(count<now.Folded&&folds>=MostFoldsPerLayout)count=now.Folded;
            (bool Tight,int Folded) next=(!Fits(count,false),count);var visible=Shown(count);var last=visible[^1].Column;
            if(next.Folded!=now.Folded||count>0&&next.Tight!=now.Tight)
            {
                Fold(natural.Except(visible).Select(one=>one.Column).ToList(),next.Tight?TightEdge:12);
                // A share that keeps its value is not measured again when columns come or go, so every share is given anew.
                foreach(var one in visible.Where(one=>one.Width.IsStar))one.Column.Width=new DataGridLength(one.Column.MinWidth);
            }
            foreach(var one in visible)
            {
                double least=Math.Floor(Need(one,next.Tight,one.Column==last));if(one.Column.MinWidth!=least)one.Column.MinWidth=least;
                if(!one.Width.IsStar)one.Column.Width=next.Tight?new DataGridLength(least):one.Width;
            }
            // WPF does not take the width of columns at their minimum away from the others, so the shares it gets already add up.
            var width=visible.ToDictionary(one=>one.Column,one=>one.Width.IsAbsolute?Math.Max(one.Column.MinWidth,one.Column.Width.Value):one.Column.MinWidth);var open=visible.Where(one=>one.Width.IsStar).ToList();
            double left=room-1-visible.Where(one=>!one.Width.IsStar).Sum(one=>width[one.Column]);
            while(open.Count>0)
            {
                double share=left/open.Sum(one=>one.Width.Value);var held=open.Where(one=>one.Width.Value*share<one.Column.MinWidth).ToList();
                if(held.Count==0){foreach(var one in open)width[one.Column]=one.Width.Value*share;break;}
                left-=held.Sum(one=>one.Column.MinWidth);open=open.Except(held).ToList();
            }
            // When a name does not fit on one line, columns wider than their content pass the rest on to it.
            double Whole(ColumnRoom one)=>Content(one.Column)+(next.Tight?2*TightEdge:24)+(one.Column==last?ScrollbarWidth:0);
            bool Short(ColumnRoom one)=>GivesWay(one.Column)&&Whole(one) is var whole&&!double.IsInfinity(whole)&&whole>width[one.Column]+.5;
            var stars=visible.Where(one=>one.Width.IsStar&&!double.IsInfinity(Content(one.Column))).ToList();
            if(report==null&&stars.Any(Short))
            {
                double spare=0;foreach(var one in stars){double keep=Math.Max(one.Column.MinWidth,Math.Min(width[one.Column],Whole(one)));spare+=width[one.Column]-keep;width[one.Column]=keep;}
                // The name that lacks least comes first, so as few columns as possible wrap.
                foreach(var one in stars.Where(Short).OrderBy(one=>Whole(one)-width[one.Column]).ToList()){double passed=Math.Min(spare,Whole(one)-width[one.Column]);width[one.Column]+=passed;spare-=passed;}
                if(spare>0)foreach(var one in stars)width[one.Column]+=spare*one.Width.Value/stars.Sum(other=>other.Width.Value);
            }
            // A width the user dragged stays until the columns themselves change.
            if(!given.Any(one=>Math.Abs(one.Key.Width.Value-one.Value)>.5))foreach(var one in visible.Where(one=>one.Width.IsStar)){double value=given[one.Column]=width[one.Column];one.Column.Width=new DataGridLength(value,DataGridLengthUnitType.Star,value,value);}
            TableUi.SetRecordWidth(grid,room);
            foreach(var one in natural)
            {
                TableUi.SetEdges(one.Column,next.Tight?Edges(one.Cell,MarginProperty,one.Column):Own(one.Cell,MarginProperty));TableUi.SetWrapping(one.Column,LongCode(one.Column)?TextWrapping.Wrap:TextWrapping.NoWrap);
                if(next!=now)one.Column.HeaderStyle=next.Tight||count>0?HeaderStyle(one,next.Tight,count>0):one.Header;
            }
            now=next;
        }
        void Fold(List<DataGridColumn> columns,double edge)
        {
            if(folds++==0)grid.Dispatcher.BeginInvoke(()=>folds=0,DispatcherPriority.ContextIdle);bool stacked=columns.Count>0;given.Clear();
            foreach(var column in grid.Columns)column.Visibility=columns.Contains(column)?Visibility.Collapsed:Visibility.Visible;
            grid.RowDetailsTemplate=stacked?RecordTemplate(columns,edge):null;grid.RowDetailsVisibilityMode=stacked?DataGridRowDetailsVisibilityMode.Visible:DataGridRowDetailsVisibilityMode.Collapsed;
            // One rule closes the whole record, and the heading above it.
            grid.GridLinesVisibility=stacked?DataGridGridLinesVisibility.None:DataGridGridLinesVisibility.Horizontal;TableUi.SetRecordHeader(grid,stacked?RecordHeader(grid,columns,edge):null);
            // A tall record has to be readable to its last line.
            VirtualizingPanel.SetScrollUnit(grid,stacked?ScrollUnit.Pixel:unit);grid.CopyingRowClipboardContent-=CopyWholeRecord;if(stacked)grid.CopyingRowClipboardContent+=CopyWholeRecord;
        }
        // Cells read their edges and wrapping from the column. A new style would miss the rows WPF keeps out of sight.
        Style CellStyle(Style? cell,bool code)
        {
            Binding From(DependencyProperty property)=>new(){Path=new PropertyPath("Column.(0)",property),RelativeSource=new RelativeSource(RelativeSourceMode.FindAncestor,typeof(DataGridCell),1)};
            var style=new Style(typeof(TextBlock),cell);style.Setters.Add(new Setter(MarginProperty,From(TableUi.EdgesProperty)));if(code)style.Setters.Add(new Setter(TextBlock.TextWrappingProperty,From(TableUi.WrappingProperty)));return style;
        }
        Style HeaderStyle(ColumnRoom one,bool tight,bool stacked)
        {
            var style=new Style(typeof(DataGridColumnHeader),one.Header);if(tight)style.Setters.Add(new Setter(PaddingProperty,Edges(one.Header,PaddingProperty,one.Column)));
            if(stacked)style.Setters.Add(new Setter(BorderThicknessProperty,new Thickness(0)));return style;
        }
        static Thickness Own(Style? style,DependencyProperty property)
        {
            for(;style!=null;style=style.BasedOn)if(style.Setters.OfType<Setter>().LastOrDefault(setter=>setter.Property==property)?.Value is Thickness own)return own;return new Thickness(12,4,12,4);
        }
        // The last figure of an English row still clears the scrollbar that lies over the edge.
        Thickness Edges(Style? style,DependencyProperty property,DataGridColumn column)
        {
            var edges=Own(style,property);bool last=!arabic&&column==grid.Columns.LastOrDefault(one=>one.Visibility==Visibility.Visible)&&!GivesWay(column);
            return new Thickness(TightEdge,edges.Top,last?16:TightEdge,edges.Bottom);
        }
        void Refit()=>Fit(grid.ActualWidth-grid.BorderThickness.Left-grid.BorderThickness.Right);
        grid.SetValue(FitterProperty,(Action<double>)Fit);grid.SizeChanged+=(s,e)=>{if(e.WidthChanged)Refit();};
        // Searching or entering a line can bring in longer values than the ones that were measured.
        ((INotifyCollectionChanged)grid.Items).CollectionChanged+=(s,e)=>{if(e.Action==NotifyCollectionChangedAction.Reset||grid.ItemsSource is not DataView)grid.Dispatcher.BeginInvoke(Refit,DispatcherPriority.Loaded);};
    }

    // Report columns are as wide as what they hold, text wraps, and every row has air around it.
    void ShapeReport(DataGrid grid,DataTable table,double width=0)
    {
        double size=UiTheme.Size(Resources,"Type.Table"),label=UiTheme.Size(Resources,"Type.Label");var text=new Dictionary<DataGridColumn,ReportText>();
        for(int index=0;index<grid.Columns.Count;index++)
        {
            if(grid.Columns[index] is not DataGridTextColumn column)continue;
            var values=ShownValues(grid,column).ToList();bool figure=column.SortMemberPath.EndsWith("_numeric");
            double heading=HeaderWord(column.Header?.ToString()??"",label),whole=TextWidth(values,size)+2,word=Math.Min(TextWidth(values.SelectMany(value=>value.Split(' ')),size)+2,size*14);
            double content=figure?whole:Math.Max(word,NameRoom(whole,size,false)),edges=figure?12+FigureEdge:24;
            column.MinWidth=Math.Max(heading,content+edges);text[column]=new ReportText(heading-24,content);
            double wanted=Math.Max(column.MinWidth,Math.Min(whole+edges,size*(index==0?26:18)));column.Width=new DataGridLength(wanted,DataGridLengthUnitType.Star);
            var style=new Style(typeof(TextBlock),column.ElementStyle);style.Setters.Add(new Setter(MarginProperty,new Thickness(12,6,figure?FigureEdge:12,6)));column.ElementStyle=style;
        }
        grid.MinRowHeight=Math.Max(32,size*2);
        // Fitting before the first layout means the first drawing already uses the final widths.
        grid.SetValue(ReportTextProperty,text);((Action<double>)grid.GetValue(FitterProperty))(width);
    }

    // A report table uses the height the page has left and ends on a whole row; a long one scrolls inside itself.
    void FillPage(DataGrid grid)
    {
        void Fit()
        {
            if(workspaceViewport.ActualHeight<=0||PresentationSource.FromVisual(grid)==null)return;
            // Measured with a small table first, so what stands around it is known.
            double view=workspaceViewport.ActualHeight,row=grid.MinRowHeight;grid.MaxHeight=row*6;UpdateLayout();double room=view-(body.DesiredSize.Height-grid.ActualHeight)-1;
            grid.MaxHeight=view;UpdateLayout();
            var rows=Descendants<ScrollContentPresenter>(grid).FirstOrDefault();double used=rows==null?0:grid.ActualHeight-rows.ActualHeight;bool whole=true;
            for(int index=0;index<grid.Items.Count;index++)
            {
                double height=grid.ItemContainerGenerator.ContainerFromIndex(index) is DataGridRow {ActualHeight:>0} shown?shown.ActualHeight:row;
                // On a small page the first rows stay visible together, and the page itself scrolls.
                if(used+height>(index<5?view:room)+.5){whole=index==0;break;}
                used+=height;
            }
            grid.MaxHeight=whole?view:used;
        }
        // The page and the heading of the table settle after this layout, so the table follows once that is done.
        void Later()=>grid.Dispatcher.BeginInvoke(Fit,DispatcherPriority.Background);
        SizeChangedEventHandler follow=(_,e)=>Later();var page=workspaceViewport;
        grid.Loaded+=(_,_)=>{page.SizeChanged-=follow;page.SizeChanged+=follow;Later();};grid.Unloaded+=(_,_)=>page.SizeChanged-=follow;
        if(page.ActualHeight>0)Fit();
    }
}
