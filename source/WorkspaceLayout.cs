using System.Globalization;
using System.Windows.Data;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
namespace Hisab;

public sealed partial class MainWindow
{
    ScrollViewer contentViewport=null!;
    System.Windows.Controls.Grid workspaceViewport=null!;
    System.Windows.Controls.Grid? dataWorkspace;
    StackPanel? workspaceFooter;
    DataGrid? workspaceTable;
    DockPanel workspaceHost=null!;
    Border? pageActionFooter;

    void ArrangeSettingsFooter()
    {
        var save=body.Children.OfType<Button>().LastOrDefault();if(save==null)return;body.Children.Remove(save);
        pageActionFooter=FormFooter(null,[save]);pageActionFooter.Background=UiTheme.Brush(Resources,"Brush.Surface");
        DockPanel.SetDock(pageActionFooter,Dock.Bottom);workspaceHost.Children.Insert(workspaceHost.Children.IndexOf(workspaceViewport),pageActionFooter);
    }

    void ArrangeDataWorkspace(string route)
    {
        if(route is not ("accounts" or "items" or "invoices" or "quotes" or "reservations" or "warranties" or "item-history" or "excel-import" or "account-import" or "cheques" or "users" or "periods"))return;
        var table=body.Children.OfType<DataGrid>().FirstOrDefault();if(table==null)return;
        if(route=="invoices")
        {
            var groups=body.Children.OfType<WrapPanel>().ToList();var commands=groups.SelectMany(group=>group.Children.OfType<Button>()).ToList();
            foreach(var group in groups){foreach(var command in group.Children.OfType<Button>().ToList())group.Children.Remove(command);body.Children.Remove(group);}
            var open=commands.Single(command=>command.Content?.ToString()==T("فتح / طباعة","Open / print"));commands.Remove(open);
            var frequent=commands.Take(2).ToList();commands.RemoveRange(0,frequent.Count);var more=MoreActions(commands);
            body.Children.Add(Actions(new[]{open}.Concat(frequent).Append(more).ToArray()));BindSelection(table,new[]{open}.Concat(frequent).Append(more).ToArray());
        }
        if(route=="items")foreach(var group in body.Children.OfType<WrapPanel>())BindSelection(table,group.Children.OfType<Button>().ToArray());
        int index=body.Children.IndexOf(table);var trailing=body.Children.Cast<UIElement>().Skip(index+1).ToList();
        body.Children.Remove(table);var footer=new StackPanel();
        foreach(var item in trailing){body.Children.Remove(item);if(item is TextBlock text){text.FontSize=UiTheme.Size(Resources,"Type.Label");text.Foreground=muted;text.Margin=new Thickness(0,8,0,0);footer.Children.Add(text);}else body.Children.Add(item);}
        // Row commands stay inside the page body, where they are looked up, and join the table only visually.
        var commandGroups=route=="periods"?[]:body.Children.OfType<WrapPanel>().Where(group=>group.Children.Count>0&&group.Children.Cast<UIElement>().All(child=>child is Button)).ToList();bool attached=commandGroups.Count>0;
        if(attached){var commands=commandGroups.SelectMany(group=>group.Children.Cast<Button>()).ToList();foreach(var group in commandGroups){group.Children.Clear();body.Children.Remove(group);}body.Children.Add(CommandBar(commands,route is "excel-import" or "account-import"));}
        contentViewport.Content=null;body.Margin=new Thickness(0);
        var layout=new System.Windows.Controls.Grid{Margin=new Thickness(24,16,24,16),VerticalAlignment=VerticalAlignment.Top};
        layout.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});layout.RowDefinitions.Add(new RowDefinition{Height=new GridLength(1,GridUnitType.Star)});layout.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        layout.Children.Add(body);table.MaxHeight=double.PositiveInfinity;table.MinHeight=0;table.BorderThickness=new Thickness(0);table.Background=Brushes.Transparent;
        TableUi.SetEmptyText(table,route=="item-history"?T("لا توجد حركات مطابقة. جرّب مسح الفلاتر.","No matching activity. Try clearing the filters."):T("لا توجد سجلات لعرضها. غيّر البحث أو أضف سجلًا.","No records to show. Change the search or add a record."));
        var content=new System.Windows.Controls.Grid();content.Children.Add(table);
        var surface=new Border{Background=UiTheme.Brush(Resources,"Brush.Surface"),BorderBrush=UiTheme.Brush(Resources,"Brush.BorderSoft"),BorderThickness=new Thickness(1,attached?0:1,1,1),CornerRadius=attached?new CornerRadius(0,0,8,8):new CornerRadius(8),Child=TableSurface(table,content)};
        System.Windows.Controls.Grid.SetRow(surface,1);layout.Children.Add(surface);System.Windows.Controls.Grid.SetRow(footer,2);layout.Children.Add(footer);
        surface.MinHeight=(double)Resources["Row.Height"]*4+FontSize*2.5;
        var scroll=new ScrollViewer{Style=(Style)Resources["PageScroll"],Content=layout,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
        scroll.Resources[typeof(System.Windows.Controls.Primitives.ScrollBar)]=FindResource("FormScrollBar");
        // Height leaves out the margin, so the page fills the viewport exactly and scrolls only when the rows need it.
        double edges=layout.Margin.Top+layout.Margin.Bottom;
        void Fit()=>layout.Height=Math.Max(scroll.ViewportHeight-edges,body.DesiredSize.Height+footer.DesiredSize.Height+surface.MinHeight);
        layout.Height=Math.Max(workspaceViewport.ActualHeight-edges,surface.MinHeight+200);
        scroll.SizeChanged+=(s,e)=>Fit();scroll.ScrollChanged+=(s,e)=>{if(e.OriginalSource==scroll&&e.ViewportHeightChange!=0)Fit();};body.SizeChanged+=(s,e)=>Fit();footer.SizeChanged+=(s,e)=>Fit();
        dataWorkspace=layout;workspaceFooter=footer;workspaceTable=table;workspaceViewport.Children.Clear();workspaceViewport.Children.Add(scroll);
    }
    DataGridColumn TableBadgeColumn(string field,string label,double width,Style header)
    {
        var badge=new FrameworkElementFactory(typeof(Border));badge.SetValue(Border.CornerRadiusProperty,new CornerRadius(4));badge.SetValue(Border.PaddingProperty,new Thickness(8,1,8,2));badge.SetValue(Border.MarginProperty,new Thickness(12,0,12,0));badge.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Left);badge.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);
        badge.SetBinding(Border.BackgroundProperty,new Binding("["+field+"]"){Converter=new StatusTone(Resources,true)});
        var text=new FrameworkElementFactory(typeof(TextBlock));text.SetBinding(TextBlock.TextProperty,new System.Windows.Data.Binding("["+field+"]"));text.SetBinding(TextBlock.ToolTipProperty,new System.Windows.Data.Binding("["+field+"]"));text.SetBinding(TextBlock.ForegroundProperty,new Binding("["+field+"]"){Converter=new StatusTone(Resources,false)});text.SetResourceReference(TextBlock.FontSizeProperty,"Type.Caption");text.SetValue(TextBlock.TextTrimmingProperty,TextTrimming.CharacterEllipsis);badge.AppendChild(text);
        return new DataGridTemplateColumn{Header=label,HeaderStyle=header,SortMemberPath=field,ClipboardContentBinding=new Binding("["+field+"]"),MinWidth=UiTheme.Size(Resources,"Type.Table")*6.5,Width=new DataGridLength(width,DataGridLengthUnitType.Star),CellTemplate=new DataTemplate{VisualTree=badge}};
    }
    FrameworkElement TableSurface(DataGrid table,FrameworkElement content)
    {
        var layout=new DockPanel();var count=new TextBlock{Foreground=muted,FontSize=UiTheme.Size(Resources,"Type.Caption"),Margin=new Thickness(12,5,12,6)};
        void Refresh(){count.Text=T($"{table.Items.Count} سجل",$"{table.Items.Count} records")+(table.SelectedItem==null?"":T(" · سجل محدد"," · 1 selected"))+(table.Tag is int cap&&table.Items.Count>=cap?T($" · يُعرض آخر {cap} فقط، ابحث لتضييق النتائج",$" · showing the latest {cap} only, search to narrow"):"");}
        ((System.Collections.Specialized.INotifyCollectionChanged)table.Items).CollectionChanged+=(s,e)=>Refresh();table.SelectionChanged+=(s,e)=>Refresh();Refresh();
        var footer=new Border{BorderBrush=UiTheme.Brush(Resources,"Brush.Divider"),BorderThickness=new Thickness(0,1,0,0),Child=count};DockPanel.SetDock(footer,Dock.Bottom);layout.Children.Add(footer);layout.Children.Add(content);return layout;
    }

    static readonly HashSet<string> NumericPaths=new(){"Qty","Price","Discount","Amount","Quantity","Cost","AmountText","DebitText","CreditText","amount_text","."};
    // Line-item tables inside forms: scale with the saved text size, align figures, and hand the mouse wheel back to the form when the table has nothing left to scroll.
    void StyleEditorGrid(DataGrid grid,int visibleRows=3)
    {
        double row=(double)Resources["Row.Height"];
        grid.ClearValue(Control.FontSizeProperty);grid.MinColumnWidth=80;grid.Height=double.NaN;grid.MinHeight=row*(visibleRows+1)+2;grid.MaxHeight=grid.MinHeight*2;grid.Margin=new Thickness(0,0,0,12);grid.BorderThickness=new Thickness(1);TableUi.SetCorner(grid,new CornerRadius(8));TableUi.SetEmptyText(grid,T("لم تُضف أي أسطر بعد","No lines added yet"));
        foreach(var column in grid.Columns.OfType<DataGridTextColumn>())
        {
            var full=(column.Binding as Binding)?.Path.Path;var path=full?.Trim('[',']');if(path==null)continue;
            column.ElementStyle=TableCell(path=="."?"":full!,NumericPaths.Contains(path),code:CodeFields.Contains(path));column.HeaderStyle=TableHeader(NumericPaths.Contains(path),column.Header?.ToString()??"");
            if(!NumericPaths.Contains(path))continue;column.MinWidth=Math.Max(column.MinWidth,UiTheme.Size(Resources,"Type.Table")*6);
            if(path is "Qty" or "Price" or "Discount"){var binding=(Binding)column.Binding;binding.StringFormat="N3";binding.ConverterCulture=CultureInfo.InvariantCulture;}
        }
        FitColumns(grid);ForwardWheel(grid);
    }
    // Report columns arrive as plain text; right-align and numerically sort every column after the first whose cells are all figures.
    void AlignFigures(DataGrid grid,System.Data.DataTable table)
    {
        for(int i=1;i<grid.Columns.Count&&i<table.Columns.Count;i++)
        {
            if(grid.Columns[i] is not DataGridTextColumn column)continue;
            var cells=table.Rows.Cast<System.Data.DataRow>().Select(r=>r[i]?.ToString()).Where(v=>!string.IsNullOrWhiteSpace(v)).ToList();
            if(cells.Count==0||!cells.All(v=>decimal.TryParse(v,NumberStyles.Number,CultureInfo.InvariantCulture,out _)))continue;
            column.ElementStyle=TableCell(((Binding)column.Binding).Path.Path,figure:true);column.HeaderStyle=TableHeader(true,table.Columns[i].ColumnName);column.SortMemberPath=table.Columns[i].ColumnName+"_numeric";
        }
    }
    void ForwardWheel(DataGrid grid)
    {
        grid.PreviewMouseWheel+=(s,e)=>
        {
            var inner=Descendants<ScrollViewer>(grid).FirstOrDefault();bool top=inner==null||inner.VerticalOffset<=0,bottom=inner==null||inner.VerticalOffset>=inner.ScrollableHeight;
            if((e.Delta>0&&!top)||(e.Delta<0&&!bottom)||VisualTreeHelper.GetParent(grid) is not UIElement parent)return;
            e.Handled=true;parent.RaiseEvent(new System.Windows.Input.MouseWheelEventArgs(e.MouseDevice,e.Timestamp,e.Delta){RoutedEvent=UIElement.MouseWheelEvent,Source=grid});
        };
    }

    // Widest single word of a column heading plus its padding and sort arrow, so a heading wraps between words and never inside one.
    double HeaderWord(string label,double size)
    {
        var typeface=new Typeface(FontFamily,FontStyles.Normal,FontWeights.SemiBold,FontStretches.Normal);double dpi=VisualTreeHelper.GetDpi(this).PixelsPerDip;
        return label.Split([' ','·','/'],StringSplitOptions.RemoveEmptyEntries).Select(word=>new FormattedText(word,CultureInfo.CurrentUICulture,FlowDirection,typeface,size,Brushes.Black,dpi).Width).DefaultIfEmpty(0).Max()+24+16;
    }
    DataGrid PageTable()=>workspaceTable??body.Children.OfType<DataGrid>().Single();
    FrameworkElement SearchActions(string label,TextBox search,params Button[] actions)
    {
        var bar=new DockPanel();var commands=Actions(actions);commands.VerticalAlignment=VerticalAlignment.Bottom;DockPanel.SetDock(commands,Dock.Right);bar.Children.Add(commands);
        var filters=new System.Windows.Controls.Grid();filters.ColumnDefinitions.Add(new ColumnDefinition{MaxWidth=Math.Max(420,FontSize*26)});filters.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});filters.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});filters.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});filters.Children.Add(Field(label,search));searchFilters=filters;bar.Children.Add(filters);
        double beside=0;
        // The commands, and then the filter, move to a row of their own before the search box gets too small to use.
        void Fit()
        {
            var filter=filters.Children.Count>1?(FrameworkElement)filters.Children[1]:null;if(filter!=null)beside=Math.Max(beside,filter.DesiredSize.Width);
            double buttons=commands.Children.Cast<UIElement>().Sum(child=>child.DesiredSize.Width);bool narrow=bar.ActualWidth<Math.Max(FontSize*18+buttons,FontSize*8+beside+buttons+24);
            DockPanel.SetDock(commands,narrow?Dock.Bottom:Dock.Right);commands.Margin=narrow?new Thickness(0,0,0,4):new Thickness(24,0,-8,4);filters.ColumnDefinitions[0].MaxWidth=narrow?double.PositiveInfinity:Math.Max(420,FontSize*26);
            if(filter==null)return;bool below=bar.ActualWidth<FontSize*7+beside;System.Windows.Controls.Grid.SetRow(filter,below?1:0);System.Windows.Controls.Grid.SetColumn(filter,below?0:1);System.Windows.Controls.Grid.SetColumnSpan(filter,below?2:1);filter.Margin=new Thickness(below?0:16,0,0,12);filter.MaxWidth=below?Math.Max(0,bar.ActualWidth):double.PositiveInfinity;
        }
        commands.Margin=new Thickness(24,0,-8,4);bar.SizeChanged+=(s,e)=>Fit();return bar;
    }
    System.Windows.Controls.Grid? searchFilters;
    // A list filter sits beside its search box instead of taking a row of its own.
    void SearchFilter(FrameworkElement filter)
    {
        filter.VerticalAlignment=VerticalAlignment.Bottom;filter.Margin=new Thickness(16,0,0,12);System.Windows.Controls.Grid.SetColumn(filter,1);searchFilters!.Children.Add(filter);
    }
    void BindSelection(DataGrid table,params Button[] actions)
    {
        void Refresh(){foreach(var action in actions)action.IsEnabled=table.SelectedItem!=null;}
        table.SelectionChanged+=(s,e)=>Refresh();Refresh();
    }
    StackPanel Section(string title)=>new(){Children={Text(title,22,true)},Margin=new Thickness(0,0,0,8)};
    Button MoreActions(IEnumerable<Button> commands)
    {
        var menu=new ContextMenu{Resources=Resources,FontSize=FontSize,FlowDirection=FlowDirection};
        foreach(var command in commands){var entry=new MenuItem{Header=command.Content,Command=command.Command};if(IsStyled(command,"DangerButton"))entry.Style=(Style)Resources["DangerMenuItem"];menu.Items.Add(entry);}
        var more=Btn(T("المزيد…","More…"),()=>menu.IsOpen=true);menu.PlacementTarget=more;menu.Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom;more.ContextMenu=menu;return more;
    }
    FieldGrid FormColumns()=>Columns(2);
    void FoldSection(string title,Action build)
    {
        int before=body.Children.Count;build();var content=new StackPanel();foreach(var child in body.Children.Cast<UIElement>().Skip(before).ToList()){body.Children.Remove(child);content.Children.Add(child);}
        var fold=new Expander{Header=new TextBlock{Text=title,TextWrapping=TextWrapping.Wrap},Content=content,Margin=new Thickness(0,0,0,16),IsExpanded=false};System.Windows.Automation.AutomationProperties.SetName(fold,title);body.Children.Add(fold);
    }

    void ArrangeDialog(Window window,StackPanel fields,string title)
    {
        // Forms retain their existing commands and draft guard while chrome stays visible.
        if(fields.Children.Count>0&&fields.Children[0] is TextBlock heading&&BidiText.Read(heading)==title)fields.Children.RemoveAt(0);
        DockPanel layout;ScrollViewer? viewport=null;bool hasClose=false;
        if(window.Content is DockPanel existing){layout=existing;PairFields(fields);}
        else if(window.Content is ScrollViewer scroll){window.Content=null;layout=new DockPanel();layout.Children.Add(scroll);window.Content=layout;viewport=scroll;
            string close=T("إغلاق","Close");var commands=TakeFormCommands(fields,button=>IsStyled(button,"PrimaryButton"));hasClose=commands.Any(button=>button.Content?.ToString()==close);commands=commands.OrderByDescending(button=>button.Content?.ToString()==close).ToList();PairFields(fields);
            if(commands.Count>0){var footer=FormFooter(fields.Tag is TextBlock summary?new TotalsBlock(summary,Resources):null,commands);DockPanel.SetDock(footer,Dock.Bottom);layout.Children.Insert(0,footer);}}
        else return;
        System.Windows.Documents.TextElement.SetFontSize(layout,UiTheme.Size(Resources,"Type.Body"));window.Background=UiTheme.Brush(Resources,"Brush.Surface");
        var header=new DockPanel();var cancel=Styled(Btn(IsViewOnly(window,fields)?T("إغلاق","Close"):T("إلغاء","Cancel"),window.Close),"QuietButton");cancel.Margin=new Thickness(16,0,-12,0);if(hasClose)cancel.Visibility=Visibility.Collapsed;DockPanel.SetDock(cancel,Dock.Right);header.Children.Add(cancel);var label=Text(title,24,true);label.VerticalAlignment=VerticalAlignment.Center;label.Margin=new Thickness(0,4,0,4);header.Children.Add(label);
        var top=new Border{Child=header,BorderBrush=UiTheme.Brush(Resources,"Brush.Divider"),BorderThickness=new Thickness(0,0,0,1),Padding=new Thickness(24,8,24,8)};DockPanel.SetDock(top,Dock.Top);layout.Children.Insert(0,top);
        var error=Text("",18);error.Visibility=Visibility.Collapsed;error.Foreground=UiTheme.Brush(Resources,"Brush.Danger");error.Background=UiTheme.Brush(Resources,"Brush.DangerTint");error.Padding=new Thickness(24,10,24,10);error.Margin=new Thickness(0);System.Windows.Automation.AutomationProperties.SetLiveSetting(error,System.Windows.Automation.AutomationLiveSetting.Assertive);DockPanel.SetDock(error,Dock.Top);layout.Children.Insert(1,error);formErrors[window]=error;window.Closed+=(_,_)=>formErrors.Remove(window);
        window.MaxWidth=Math.Max(500,SystemParameters.WorkArea.Width-32);window.UseLayoutRounding=true;FitDialog(window,viewport);
    }
}
