using System.Globalization;
using System.Windows.Data;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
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
        pageActionFooter=new LedgerFooter(null,[save]);
        DockPanel.SetDock(pageActionFooter,Dock.Bottom);workspaceHost.Children.Insert(workspaceHost.Children.IndexOf(workspaceViewport),pageActionFooter);
    }

    void ArrangeDataWorkspace(string route)
    {
        if(route is not ("accounts" or "items" or "invoices" or "quotes" or "reservations" or "warranties" or "item-history" or "excel-import" or "cheques" or "users" or "periods"))return;
        var table=body.Children.OfType<DataGrid>().FirstOrDefault();if(table==null)return;
        if(route=="invoices")
        {
            var groups=body.Children.OfType<WrapPanel>().ToList();var commands=groups.SelectMany(group=>group.Children.OfType<Button>()).ToList();
            foreach(var group in groups){foreach(var command in group.Children.OfType<Button>().ToList())group.Children.Remove(command);body.Children.Remove(group);}
            var open=commands.Single(command=>command.Content?.ToString()==T("فتح / طباعة","Open / print"));commands.Remove(open);
            var frequent=commands.Take(2).ToList();commands.RemoveRange(0,frequent.Count);var more=MoreActions(commands);
            body.Children.Add(CommandStrip(new[]{open}.Concat(frequent).Append(more).ToArray()));BindSelection(table,new[]{open}.Concat(frequent).Append(more).ToArray());
        }
        if(route=="items")foreach(var strip in body.Children.OfType<Border>().Where(IsCommandStrip))BindSelection(table,((WrapPanel)strip.Child).Children.OfType<Button>().ToArray());
        int index=body.Children.IndexOf(table);var trailing=body.Children.Cast<UIElement>().Skip(index+1).ToList();
        body.Children.Remove(table);var footer=new StackPanel();
        foreach(var item in trailing){body.Children.Remove(item);if(item is TextBlock text){text.FontSize=TypeSize("Label");text.Margin=new Thickness(0,0,0,4);text.Foreground=muted;footer.Children.Add(text);}else body.Children.Add(item);}
        // The commands for the selected row always touch the table they act on.
        var commandStrip=body.Children.OfType<Border>().LastOrDefault(IsCommandStrip);if(commandStrip!=null){body.Children.Remove(commandStrip);body.Children.Add(commandStrip);}
        contentViewport.Content=null;body.Margin=new Thickness(0,0,0,commandStrip==null?8:0);footer.Margin=new Thickness(0,footer.Children.Count==0?0:8,0,0);
        var layout=new System.Windows.Controls.Grid{Margin=new Thickness(24,12,24,12),VerticalAlignment=VerticalAlignment.Top};
        layout.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});layout.RowDefinitions.Add(new RowDefinition{Height=new GridLength(1,GridUnitType.Star)});layout.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        layout.Children.Add(body);table.MaxHeight=double.PositiveInfinity;table.MinHeight=0;table.Margin=new Thickness(0);table.BorderThickness=new Thickness(0);Ledger.SetShowsEmpty(table,false);
        var content=new System.Windows.Controls.Grid();content.Children.Add(table);
        var empty=new TextBlock{Text=route=="item-history"?T("لا توجد حركات مطابقة. جرّب مسح الفلاتر.","No matching activity. Try clearing the filters."):T("لا توجد سجلات لعرضها. غيّر البحث أو أضف سجلًا.","No records to show. Change the search or add a record."),Foreground=muted,FontSize=TypeSize("Body"),TextWrapping=TextWrapping.Wrap,TextAlignment=TextAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Top,Margin=new Thickness(24),IsHitTestVisible=false};
        // The message stands right beneath the headings, so a short window never cuts it.
        table.Loaded+=(s,e)=>{if(table.Template.FindName("DG_ScrollViewer",table) is not ScrollViewer view||view.Template.FindName("heads",view) is not FrameworkElement head)return;void Place()=>empty.Margin=new Thickness(24,head.ActualHeight+12,24,8);head.SizeChanged+=(a,b)=>Place();Place();};
        var emptyStyle=new Style(typeof(TextBlock));emptyStyle.Setters.Add(new Setter(VisibilityProperty,Visibility.Collapsed));var noRows=new DataTrigger{Binding=new System.Windows.Data.Binding(nameof(ItemsControl.HasItems)){Source=table},Value=false};noRows.Setters.Add(new Setter(VisibilityProperty,Visibility.Visible));emptyStyle.Triggers.Add(noRows);empty.Style=emptyStyle;content.Children.Add(empty);
        var surface=new Border{Background=UiTheme.Brush(Resources,"Brush.Surface"),BorderBrush=UiTheme.Brush(Resources,"Brush.Divider"),BorderThickness=new Thickness(1),Child=TableSurface(table,content)};
        System.Windows.Controls.Grid.SetRow(surface,1);layout.Children.Add(surface);System.Windows.Controls.Grid.SetRow(footer,2);layout.Children.Add(footer);
        surface.MinHeight=(double)Resources["Row.Height"]*5+TypeSize("Table")*6;
        var scroll=new ScrollViewer{Content=layout,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
        scroll.Resources[typeof(System.Windows.Controls.Primitives.ScrollBar)]=FindResource("FormScrollBar");
        // The page fills the window exactly; only when the window is too short does it scroll as a whole.
        void Fit()=>layout.Height=Math.Max(scroll.ActualHeight-layout.Margin.Top-layout.Margin.Bottom,body.DesiredSize.Height+footer.DesiredSize.Height+surface.MinHeight);
        layout.Height=Math.Max(workspaceViewport.ActualHeight-layout.Margin.Top-layout.Margin.Bottom,surface.MinHeight+200);
        scroll.SizeChanged+=(s,e)=>Fit();body.SizeChanged+=(s,e)=>Fit();footer.SizeChanged+=(s,e)=>Fit();
        dataWorkspace=layout;workspaceFooter=footer;workspaceTable=table;workspaceViewport.Children.Clear();workspaceViewport.Children.Add(scroll);
    }
    DataGridColumn TableBadgeColumn(string field,string label,double width,Style header)
    {
        var badge=new FrameworkElementFactory(typeof(Border));badge.SetValue(Border.CornerRadiusProperty,(CornerRadius)Resources["Radius"]);badge.SetValue(Border.PaddingProperty,new Thickness(8,1,8,1));badge.SetValue(Border.MarginProperty,new Thickness(12,0,12,0));badge.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Left);badge.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);
        var tone=new StatusToneConverter();var chrome=new Style(typeof(Border));var word=new Style(typeof(TextBlock));
        foreach(var name in new[]{"Neutral","Success","Warning","Danger","Info"})
        {
            Binding State()=>new("["+field+"]"){Converter=tone};var back=new DataTrigger{Binding=State(),Value=name};back.Setters.Add(new Setter(Border.BackgroundProperty,UiTheme.Brush(Resources,"Brush."+name+".Tint")));chrome.Triggers.Add(back);
            var front=new DataTrigger{Binding=State(),Value=name};front.Setters.Add(new Setter(TextBlock.ForegroundProperty,UiTheme.Brush(Resources,"Brush."+name)));word.Triggers.Add(front);
        }
        badge.SetValue(FrameworkElement.StyleProperty,chrome);
        var text=new FrameworkElementFactory(typeof(TextBlock));text.SetBinding(TextBlock.TextProperty,new System.Windows.Data.Binding("["+field+"]"));text.SetBinding(TextBlock.ToolTipProperty,new System.Windows.Data.Binding("["+field+"]"));text.SetValue(FrameworkElement.StyleProperty,word);text.SetValue(TextBlock.FontWeightProperty,FontWeights.Medium);text.SetBinding(TextBlock.FontSizeProperty,TableText());badge.AppendChild(text);
        return new DataGridTemplateColumn{Header=label,HeaderStyle=header,SortMemberPath=field,ClipboardContentBinding=new Binding("["+field+"]"),Width=new DataGridLength(width,DataGridLengthUnitType.Star),MinWidth=Math.Max(HeaderWord(label,TypeSize("Label")),TypeSize("Label")*6.5),CellTemplate=new DataTemplate{VisualTree=badge}};
    }
    FrameworkElement TableSurface(DataGrid table,FrameworkElement content)
    {
        var layout=new DockPanel();var count=new TextBlock{Foreground=muted,FontSize=TypeSize("Small"),Margin=new Thickness(12,3,12,3)};
        void Refresh(){count.Text=T($"{table.Items.Count} سجل",$"{table.Items.Count} records")+(table.SelectedItem==null?"":T(" · سجل محدد"," · 1 selected"))+(table.Tag is int cap&&table.Items.Count>=cap?T($" · يُعرض آخر {cap} فقط، ابحث لتضييق النتائج",$" · showing the latest {cap} only, search to narrow"):"");}
        ((System.Collections.Specialized.INotifyCollectionChanged)table.Items).CollectionChanged+=(s,e)=>Refresh();table.SelectionChanged+=(s,e)=>Refresh();Refresh();
        var footer=new Border{Background=UiTheme.Brush(Resources,"Brush.Head"),BorderBrush=UiTheme.Brush(Resources,"Brush.Divider"),BorderThickness=new Thickness(0,1,0,0),Child=count};DockPanel.SetDock(footer,Dock.Bottom);layout.Children.Add(footer);layout.Children.Add(content);return layout;
    }

    static readonly HashSet<string> NumericPaths=new(){"Qty","Price","Discount","Amount","Quantity","Cost","AmountText","DebitText","CreditText","amount_text","."};
    // Line-item tables inside forms: scale with the saved text size, align figures, and hand the mouse wheel back to the form when the table has nothing left to scroll.
    void StyleEditorGrid(LedgerGrid grid,int visibleRows=3)
    {
        double row=(double)Resources["Row.Height"];bool ruled=false;
        // Rows grow with their names, and the table grows a little with its rows before it scrolls.
        grid.FontSize=TypeSize("Table");grid.RowHeight=double.NaN;grid.MinRowHeight=row;grid.MinColumnWidth=48;grid.Height=double.NaN;grid.MinHeight=row*visibleRows+TypeSize("Table")*2.6;grid.MaxHeight=grid.MinHeight*1.5;grid.Margin=new Thickness(0,0,0,16);
        foreach(var column in grid.Columns.OfType<DataGridTextColumn>())
        {
            var path=(column.Binding as Binding)?.Path.Path.Trim('[',']');
            if(path==null||!NumericPaths.Contains(path))
            {
                var plain=new Style(typeof(TextBlock));plain.Setters.Add(new Setter(MarginProperty,new DynamicResourceExtension("Table.Cell")));plain.Setters.Add(new Setter(VerticalAlignmentProperty,VerticalAlignment.Center));plain.Setters.Add(new Setter(TextBlock.TextWrappingProperty,TextWrapping.Wrap));if(column.Binding!=null)plain.Setters.Add(new Setter(ToolTipProperty,column.Binding));
                if(path is "Number" or "Due" or "voucher" or "invoice" or "date"){plain.Setters.Add(new Setter(TextBlock.FlowDirectionProperty,FlowDirection.LeftToRight));plain.Setters.Add(new Setter(TextBlock.TextAlignmentProperty,vm.Arabic?TextAlignment.Right:TextAlignment.Left));column.MinWidth=TypeSize("Table")*8.5;}
                column.ElementStyle=plain;continue;
            }
            if(path is "Qty" or "Price" or "Discount"&&column.Binding is Binding binding){binding.StringFormat="N3";binding.ConverterCulture=CultureInfo.InvariantCulture;}
            var cell=new Style(typeof(TextBlock));cell.Setters.Add(new Setter(MarginProperty,new DynamicResourceExtension("Table.Cell")));cell.Setters.Add(new Setter(VerticalAlignmentProperty,VerticalAlignment.Center));cell.Setters.Add(new Setter(TextBlock.FlowDirectionProperty,FlowDirection.LeftToRight));cell.Setters.Add(new Setter(TextBlock.TextAlignmentProperty,TextAlignment.Right));cell.Setters.Add(new Setter(System.Windows.Documents.Typography.NumeralAlignmentProperty,FontNumeralAlignment.Tabular));
            column.ElementStyle=cell;
            var header=new Style(typeof(System.Windows.Controls.Primitives.DataGridColumnHeader),(Style)FindResource(typeof(System.Windows.Controls.Primitives.DataGridColumnHeader)));header.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty,FigureEdge));column.HeaderStyle=header;
            if(!ruled){ruled=true;RuleBefore(column);}
        }
        ForwardWheel(grid);FitColumns(grid);
    }
    // Report columns arrive as plain text; right-align and numerically sort every column after the first whose cells are all figures.
    void AlignFigures(DataGrid grid,System.Data.DataTable table)
    {
        bool ruled=false;
        for(int i=1;i<grid.Columns.Count&&i<table.Columns.Count;i++)
        {
            if(grid.Columns[i] is not DataGridTextColumn column)continue;
            var cells=table.Rows.Cast<System.Data.DataRow>().Select(r=>r[i]?.ToString()).Where(v=>!string.IsNullOrWhiteSpace(v)).ToList();
            if(cells.Count==0||!cells.All(v=>decimal.TryParse(v,NumberStyles.Number,CultureInfo.InvariantCulture,out _)))continue;
            var cell=new Style(typeof(TextBlock),column.ElementStyle);cell.Setters.Add(new Setter(TextBlock.TextWrappingProperty,TextWrapping.NoWrap));cell.Setters.Add(new Setter(TextBlock.FlowDirectionProperty,FlowDirection.LeftToRight));cell.Setters.Add(new Setter(TextBlock.TextAlignmentProperty,TextAlignment.Right));cell.Setters.Add(new Setter(System.Windows.Documents.Typography.NumeralAlignmentProperty,FontNumeralAlignment.Tabular));
            var header=new Style(typeof(System.Windows.Controls.Primitives.DataGridColumnHeader),column.HeaderStyle);header.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty,FigureEdge));
            column.ElementStyle=cell;column.HeaderStyle=header;column.SortMemberPath=table.Columns[i].ColumnName+"_numeric";
            if(!ruled){ruled=true;RuleBefore(column);}
        }
        RuleTotals(grid,table);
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
        return label.Split([' ','·','/'],StringSplitOptions.RemoveEmptyEntries).Select(word=>new FormattedText(word,CultureInfo.CurrentUICulture,FlowDirection,typeface,size,Brushes.Black,dpi).Width).DefaultIfEmpty(0).Max()+32+16;
    }
    DataGrid PageTable()=>workspaceTable??body.Children.OfType<DataGrid>().Single();
    FrameworkElement SearchActions(string label,TextBox search,params Button[] actions)
    {
        var bar=new DockPanel{Margin=new Thickness(0,0,0,4)};var commands=Actions(actions);commands.Margin=new Thickness(24,0,0,0);foreach(var action in actions)action.Margin=new Thickness(action==actions[0]?0:8,0,0,4);DockPanel.SetDock(commands,Dock.Right);bar.Children.Add(commands);var field=Field(label,search);field.Margin=new Thickness(0,0,0,4);bar.Children.Add(field);
        bar.SizeChanged+=(s,e)=>{bool narrow=bar.ActualWidth<TypeSize("Body")*(actions.Length>2?66:52);DockPanel.SetDock(commands,narrow?Dock.Bottom:Dock.Right);commands.Margin=new Thickness(narrow?0:24,0,0,0);};return bar;
    }
    void BindSelection(DataGrid table,params Button[] actions)
    {
        void Refresh(){foreach(var action in actions)action.IsEnabled=table.SelectedItem!=null;}
        table.SelectionChanged+=(s,e)=>Refresh();Refresh();
    }
    StackPanel Section(string title)=>new(){Children={Text(title,22,true)},Margin=new Thickness(0,0,0,8)};
    Button MoreActions(IEnumerable<Button> commands)
    {
        var menu=new ContextMenu{Resources=Resources,FlowDirection=FlowDirection};
        foreach(var command in commands)menu.Items.Add(new MenuItem{Header=command.Content,Command=command.Command,Foreground=command.Style==ButtonStyle("DangerButton")?UiTheme.Brush(Resources,"Brush.Danger"):ink});
        var more=Btn(T("المزيد…","More…"),()=>menu.IsOpen=true);menu.PlacementTarget=more;menu.Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom;more.ContextMenu=menu;return more;
    }
    FormGrid FormColumns()=>new(){Unit=TypeSize("Body")};
    void FoldSection(string title,Action build)
    {
        int before=body.Children.Count;build();var content=new StackPanel();foreach(var child in body.Children.Cast<UIElement>().Skip(before).ToList()){body.Children.Remove(child);content.Children.Add(child);}
        var section=new Expander{Header=new TextBlock{Text=title,TextWrapping=TextWrapping.Wrap},Content=content,Margin=new Thickness(0,0,0,12),Foreground=ink,IsExpanded=false};System.Windows.Automation.AutomationProperties.SetName(section,title);body.Children.Add(section);
    }

    void ArrangeDialog(Window window,StackPanel fields,string title)
    {
        // Forms retain their existing commands and draft guard while chrome stays visible.
        if(fields.Children.Count>0&&fields.Children[0] is TextBlock heading&&Ledger.GetText(heading)==title)fields.Children.RemoveAt(0);
        DockPanel layout;
        if(window.Content is DockPanel existing)layout=existing;
        else if(window.Content is ScrollViewer scroll){window.Content=null;layout=new DockPanel();layout.Children.Add(scroll);window.Content=layout;
            var gathered=FormFooter(fields);DockPanel.SetDock(gathered,Dock.Bottom);layout.Children.Insert(0,gathered);}
        else return;
        // A form that already ends with its own Close needs no second button that does the same.
        var footer=layout.Children.OfType<LedgerFooter>().FirstOrDefault();string close=T("إغلاق","Close");
        if(footer!=null&&!footer.Buttons.Any(b=>b.Content?.ToString()==close))footer.Add(Btn(window.Tag is "reading"?close:T("إلغاء","Cancel"),window.Close),first:true);
        TextElement.SetFontSize(layout,TypeSize("Body"));layout.Background=UiTheme.Brush(Resources,"Brush.Surface");
        var label=Text(title,24,true);label.Margin=new Thickness(24,12,24,10);var header=new Border{BorderBrush=UiTheme.Brush(Resources,"Brush.Divider"),BorderThickness=new Thickness(0,0,0,1),Child=label};DockPanel.SetDock(header,Dock.Top);layout.Children.Insert(0,header);
        var error=Text("",18);error.Visibility=Visibility.Collapsed;error.FontWeight=FontWeights.SemiBold;error.Foreground=UiTheme.Brush(Resources,"Brush.Danger");error.Background=UiTheme.Brush(Resources,"Brush.Danger.Tint");error.Padding=new Thickness(24,8,24,8);error.Margin=new Thickness(0);System.Windows.Automation.AutomationProperties.SetLiveSetting(error,System.Windows.Automation.AutomationLiveSetting.Assertive);DockPanel.SetDock(error,Dock.Top);layout.Children.Insert(1,error);formErrors[window]=error;window.Closed+=(_,_)=>formErrors.Remove(window);
        window.MaxWidth=Math.Max(500,SystemParameters.WorkArea.Width-32);window.UseLayoutRounding=true;
        // Opens as tall as its content, up to the screen, and stays the size the user gives it afterwards.
        double opened=window.ActualHeight;window.SizeToContent=SizeToContent.Height;window.UpdateLayout();window.SizeToContent=SizeToContent.Manual;window.Top=Math.Max(SystemParameters.WorkArea.Top,window.Top+(opened-window.ActualHeight)/2);
    }
}
