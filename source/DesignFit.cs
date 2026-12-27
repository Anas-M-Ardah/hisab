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

// Keeps every figure of a table whole: names give way first and wrap, then the space inside the cells, then large text gets smaller in that table, and only then does it scroll.
public sealed partial class MainWindow
{
    const double TightEdge=7,ScrollbarWidth=12;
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

    // The text of report columns and the space around it, measured when the report is shaped.
    sealed record ReportText(double Heading,double Content,double Edges);
    static readonly DependencyProperty ReportTextProperty=DependencyProperty.RegisterAttached("ReportText",typeof(Dictionary<DataGridColumn,ReportText>),typeof(MainWindow));
    static readonly DependencyProperty FitterProperty=DependencyProperty.RegisterAttached("Fitter",typeof(Action<double>),typeof(MainWindow));
    // The widths a screen sets after building its table are read at the first layout, and are what the table returns to when there is room.
    void FitColumns(DataGrid grid)
    {
        bool arabic=TableArabic;ColumnRoom[]? natural=null;((double Share,bool Tight,int Ease) Step,bool Wraps) now=((Roomy,false,0),false);var given=new Dictionary<DataGridColumn,double>();(double Row,double Least) rows=default;
        void Fit(double room)
        {
            if(room<=0||grid.Columns.Count==0)return;double size=UiTheme.Size(Resources,"Type.Table"),label=UiTheme.Size(Resources,"Type.Label"),caption=UiTheme.Size(Resources,"Type.Caption");
            var report=(Dictionary<DataGridColumn,ReportText>?)grid.GetValue(ReportTextProperty);
            natural??=grid.Columns.Select(column=>new ColumnRoom(column,column.Width,Math.Max(column.MinWidth,grid.MinColumnWidth),HeaderWord(column.Header?.ToString()??"",label),(column as DataGridBoundColumn)?.ElementStyle,column.HeaderStyle)).ToArray();
            Dictionary<DataGridColumn,double> measured=new(),words=new();static double Eased(double text,int ease)=>Math.Max(Math.Min(text,14),text-ease);
            // A pill keeps its own padding and margin.
            double Content(DataGridColumn column,int ease)=>StatusFields.Contains(ColumnPath(column))?Raw(column)*Eased(caption,ease)/caption+2+16+24-2*TightEdge:Raw(column)*Eased(size,ease)/size+2;
            double Raw(DataGridColumn column)
            {
                if(measured.TryGetValue(column,out double known))return known;string field=ColumnPath(column);bool badge=StatusFields.Contains(field);
                if((grid.ItemsSource as DataView)?.Table is not {} table||field==""||!table.Columns.Contains(field.Replace("_numeric",""))||column is not DataGridBoundColumn&&!badge)return measured[column]=double.PositiveInfinity;
                var values=table.Rows.Cast<DataRow>().Select(row=>row[field.Replace("_numeric","")]?.ToString()??"").Distinct();
                return measured[column]=TextWidth(values,badge?caption:size);
            }
            // The longest word of a name stays in one piece.
            double Word(DataGridColumn column)
            {
                if((grid.ItemsSource as DataView)?.Table is not {} table||!table.Columns.Contains(ColumnPath(column)))return 0;
                return words.TryGetValue(column,out double known)?known:words[column]=Math.Min(size*8,TextWidth(table.Rows.Cast<DataRow>().SelectMany(row=>(row[ColumnPath(column)]?.ToString()??"").Split(' ')).Distinct(),size)+2);
            }
            double Need(ColumnRoom one,double share,bool tight,int ease)
            {
                double text=Eased(size,ease)/size,title=Eased(label,ease)/label;if(report!=null)return tight&&report.TryGetValue(one.Column,out var least)?Math.Max(least.Heading*title,least.Content*text)+2+least.Edges:one.Least;
                double heading=(one.Heading-24-16)*title+4,edges=tight?2*TightEdge:24;
                if(GivesWay(one.Column))return Math.Max(share==Roomy?one.Least:0,Math.Max(Math.Max(heading,Word(one.Column)*text),share==Roomy?0:Math.Min(size*text*share-24,Content(one.Column,ease)))+edges);
                double content=Content(one.Column,ease);if(double.IsInfinity(content))return (one.Least-(tight?24-2*TightEdge:0))*text;
                double whole=Math.Max(heading,content)+edges+(one.Column==grid.Columns[^1]?ScrollbarWidth:0);return tight?whole:Math.Max(one.Least,whole);
            }
            // Text the user made larger than normal gives way last, one unit at a time and never below 14.
            var steps=new List<(double Share,bool Tight,int Ease)>{(Roomy,false,0),(9,false,0),(7,true,0),(5,true,0)};if(FontSize>20)for(int ease=1;ease<=size-14;ease++)steps.Add((5,true,ease));
            var step=steps.FirstOrDefault(next=>natural.Sum(one=>Need(one,next.Share,next.Tight,next.Ease))<=room-1,steps[^1]);
            if(step.Ease!=now.Step.Ease)foreach(var (role,text) in new[]{("Type.Table",size),("Type.Label",label),("Type.Caption",caption)})if(step.Ease==0)grid.Resources.Remove(role);else grid.Resources[role]=Eased(text,step.Ease);
            foreach(var one in natural)
            {
                double least=Math.Floor(Need(one,step.Share,step.Tight,step.Ease));if(one.Column.MinWidth!=least)one.Column.MinWidth=least;
                if(!one.Width.IsStar)one.Column.Width=step.Tight?new DataGridLength(least):one.Width;
            }
            // WPF does not take the width of columns at their minimum away from the others, so the shares it gets already add up.
            var width=natural.ToDictionary(one=>one.Column,one=>one.Width.IsAbsolute?Math.Max(one.Column.MinWidth,one.Column.Width.Value):one.Column.MinWidth);var open=natural.Where(one=>one.Width.IsStar).ToList();
            double left=room-1-natural.Where(one=>!one.Width.IsStar).Sum(one=>width[one.Column]);
            while(open.Count>0)
            {
                double share=left/open.Sum(one=>one.Width.Value);var held=open.Where(one=>one.Width.Value*share<one.Column.MinWidth).ToList();
                if(held.Count==0){foreach(var one in open)width[one.Column]=one.Width.Value*share;break;}
                left-=held.Sum(one=>one.Column.MinWidth);open=open.Except(held).ToList();
            }
            // When a name does not fit on one line, columns wider than their content pass the rest on to it.
            double Whole(ColumnRoom one)=>Content(one.Column,step.Ease)+(step.Tight?2*TightEdge:24)+(one.Column==grid.Columns[^1]?ScrollbarWidth:0);
            bool Short(ColumnRoom one)=>GivesWay(one.Column)&&Whole(one) is var whole&&!double.IsInfinity(whole)&&whole>width[one.Column]+.5;
            var stars=natural.Where(one=>one.Width.IsStar&&!double.IsInfinity(Content(one.Column,step.Ease))).ToList();
            if(report==null&&stars.Any(Short))
            {
                double spare=0;foreach(var one in stars){double keep=Math.Max(one.Column.MinWidth,Math.Min(width[one.Column],Whole(one)));spare+=width[one.Column]-keep;width[one.Column]=keep;}
                // The name that lacks least comes first, so as few columns as possible wrap.
                foreach(var one in stars.Where(Short).OrderBy(one=>Whole(one)-width[one.Column]).ToList()){double passed=Math.Min(spare,Whole(one)-width[one.Column]);width[one.Column]+=passed;spare-=passed;}
                if(spare>0)foreach(var one in stars)width[one.Column]+=spare*one.Width.Value/stars.Sum(other=>other.Width.Value);
            }
            // A width the user dragged stays.
            if(!given.Any(one=>Math.Abs(one.Key.Width.Value-one.Value)>.5))foreach(var one in natural.Where(one=>one.Width.IsStar)){double value=given[one.Column]=width[one.Column];one.Column.Width=new DataGridLength(value,DataGridLengthUnitType.Star,value,value);}
            // Names wrap before they are trimmed.
            bool wraps=report==null&&(step.Share!=Roomy||natural.Any(Short));
            if((step,wraps)==now)return;
            foreach(var one in natural)
            {
                if(one.Column is DataGridBoundColumn bound)bound.ElementStyle=step.Tight||wraps?CellStyle(one,step.Tight,wraps&&GivesWay(one.Column),Eased(size,step.Ease)):one.Cell;
                one.Column.HeaderStyle=step.Tight?HeaderStyle(one):one.Header;
            }
            if(report==null&&wraps!=now.Wraps){if(wraps)rows=(grid.RowHeight,grid.MinRowHeight);grid.MinRowHeight=wraps&&!double.IsNaN(rows.Row)?rows.Row:rows.Least;grid.RowHeight=wraps?double.NaN:rows.Row;}
            now=(step,wraps);
        }
        Style CellStyle(ColumnRoom one,bool tight,bool wrap,double size)
        {
            var edges=tight?Edges(one.Cell,MarginProperty,one.Column):Own(one.Cell,MarginProperty);if(wrap)edges=new Thickness(edges.Left,4,edges.Right,4);
            var style=new Style(typeof(TextBlock),one.Cell);style.Setters.Add(new Setter(MarginProperty,edges));
            if(wrap){style.Setters.Add(new Setter(TextBlock.TextWrappingProperty,TextWrapping.Wrap));style.Setters.Add(new Setter(MaxHeightProperty,Math.Ceiling(size*FontFamily.LineSpacing*3)+1));}
            return style;
        }
        Style HeaderStyle(ColumnRoom one){var style=new Style(typeof(DataGridColumnHeader),one.Header);style.Setters.Add(new Setter(PaddingProperty,Edges(one.Header,PaddingProperty,one.Column)));return style;}
        static Thickness Own(Style? style,DependencyProperty property)=>style?.Setters.OfType<Setter>().LastOrDefault(setter=>setter.Property==property)?.Value is Thickness own?own:new Thickness(12,4,12,4);
        // The last figure of an English row still clears the scrollbar that lies over the edge.
        Thickness Edges(Style? style,DependencyProperty property,DataGridColumn column)
        {
            var edges=Own(style,property);bool last=!arabic&&column==grid.Columns[^1]&&!GivesWay(column);
            return new Thickness(TightEdge,edges.Top,last?16:TightEdge,edges.Bottom);
        }
        void Refit()=>Fit(grid.ActualWidth-grid.BorderThickness.Left-grid.BorderThickness.Right);
        grid.SetValue(FitterProperty,(Action<double>)Fit);grid.SizeChanged+=(s,e)=>{if(e.WidthChanged)Refit();};
        // Searching can bring in longer values than the ones that were measured.
        ((INotifyCollectionChanged)grid.Items).CollectionChanged+=(s,e)=>{if(e.Action==NotifyCollectionChangedAction.Reset)grid.Dispatcher.BeginInvoke(Refit,DispatcherPriority.Loaded);};
    }
    const double Roomy=1000;

    // Report columns are as wide as what they hold, text wraps, and every row has air around it.
    void ShapeReport(DataGrid grid,DataTable table,double width=0)
    {
        double size=UiTheme.Size(Resources,"Type.Table"),label=UiTheme.Size(Resources,"Type.Label");var text=new Dictionary<DataGridColumn,ReportText>();
        for(int index=0;index<grid.Columns.Count;index++)
        {
            if(grid.Columns[index] is not DataGridTextColumn column)continue;
            string name=ColumnPath(column);var values=table.Rows.Cast<DataRow>().Select(row=>row[name]?.ToString()??"").Distinct().ToList();bool figure=column.SortMemberPath.EndsWith("_numeric");
            double heading=HeaderWord(column.Header?.ToString()??"",label),whole=TextWidth(values,size)+2,word=Math.Min(TextWidth(values.SelectMany(value=>value.Split(' ')),size)+2,size*14);
            double content=figure?whole:word,edges=figure?12+FigureEdge:24,bar=index==grid.Columns.Count-1?ScrollbarWidth:0;
            column.MinWidth=Math.Max(heading,content+edges)+(TableArabic?bar:0);text[column]=new ReportText(heading-24-16,content-2,2*TightEdge+bar);
            double wanted=Math.Max(column.MinWidth,Math.Min(whole+edges,size*(index==0?26:18)));column.Width=new DataGridLength(wanted,DataGridLengthUnitType.Star);
            var style=new Style(typeof(TextBlock),column.ElementStyle);style.Setters.Add(new Setter(MarginProperty,new Thickness(12,6,figure?FigureEdge:12,6)));
            style.Setters.Add(new Setter(TextBlock.TextWrappingProperty,figure?TextWrapping.NoWrap:TextWrapping.Wrap));style.Setters.Add(new Setter(TextBlock.TextTrimmingProperty,TextTrimming.None));column.ElementStyle=style;
        }
        grid.RowHeight=double.NaN;grid.MinRowHeight=Math.Max(32,size*2);VirtualizingPanel.SetScrollUnit(grid,ScrollUnit.Pixel);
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
            var header=Descendants<DataGridColumnHeadersPresenter>(grid).FirstOrDefault();var bar=Descendants<ScrollBar>(grid).FirstOrDefault(one=>one.Orientation==Orientation.Horizontal);
            double used=(header?.ActualHeight??0)+(bar is {IsVisible:true}?bar.ActualHeight:0)+grid.BorderThickness.Top+grid.BorderThickness.Bottom;bool whole=true;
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
