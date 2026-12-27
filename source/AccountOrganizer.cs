using System.Data;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
namespace Hisab;

public sealed partial class MainWindow
{
    sealed class DisclosureVisibility:IValueConverter { public object Convert(object value,Type targetType,object parameter,System.Globalization.CultureInfo culture)=>(bool)value?Visibility.Visible:Visibility.Collapsed;public object ConvertBack(object value,Type targetType,object parameter,System.Globalization.CultureInfo culture)=>throw new NotSupportedException(); }
    sealed class DisclosureGeometry(bool rtl):IValueConverter
    {
        public object Convert(object value,Type targetType,object parameter,System.Globalization.CultureInfo culture)=>Geometry.Parse((bool)value?(rtl?"M 12 2 L 5 9 L 12 16":"M 5 2 L 12 9 L 5 16"):"M 2 5 L 9 12 L 16 5");
        public object ConvertBack(object value,Type targetType,object parameter,System.Globalization.CultureInfo culture)=>throw new NotSupportedException();
    }
    void HierarchyAccountsPage(bool organize=false)
    {
        bool editable=S.User.Role is "Admin" or "Accountant";organize=editable;
        var snapshot=S.AccountOutline(vm.Arabic);var entries=snapshot.ToDictionary(x=>x.Account.Id);
        var children=snapshot.Where(x=>x.Account.ParentId!=null).ToLookup(x=>x.Account.ParentId!.Value);var scope=Guid.NewGuid();
        IEnumerable<long> Family(long id){yield return id;foreach(var child in children[id])foreach(var descendant in Family(child.Account.Id))yield return descendant;}
        string Breadcrumb(long id){var names=new List<string>();for(long? next=id;next!=null;next=entries[next.Value].Account.ParentId)names.Add(entries[next.Value].DisplayName);names.Reverse();return string.Join(" / ",names);}
        bool ValidMove(long id,long? parent,out string reason)
        {
            reason="";if(!entries.ContainsKey(id)||parent!=null&&!entries.ContainsKey(parent.Value))reason=T("الحساب غير موجود","Account no longer exists");
            else if(entries[id].Account.ParentId==parent)reason=T("الحساب موجود هنا بالفعل","Account is already here");
            else if(parent!=null&&Family(id).Contains(parent.Value))reason=T("لا يمكن نقل الحساب إلى نفسه أو أحد فروعه","Cannot move an account into itself or its children");
            else if(parent!=null&&entries[parent.Value].Account.Kind!=entries[id].Account.Kind)reason=T("اختر حسابًا من نفس النوع","Choose an account of the same type");return reason.Length==0;
        }
        vm.Status="";
        var search=Input();search.Name="AccountSearch";
        System.Windows.Automation.AutomationProperties.SetName(search,T("بحث بالاسم أو الكود","Search name or code"));
        var newAccount=Btn(T("+ حساب","+ Account"),()=>{});newAccount.IsEnabled=editable;var newChild=Btn(T("+ حساب فرعي","+ Sub-account"),()=>{});newChild.IsEnabled=false;
        var compactDetails=Btn(T(organize?"تعديل الحساب":"تفاصيل الحساب",organize?"Edit account":"Account details"),()=>{});compactDetails.Name="AccountDetailsButton";compactDetails.Visibility=Visibility.Collapsed;
        DataTable Rows()
        {
            var table=new DataTable();foreach(var column in new[]{"id","name","code","own","balance","sub"})table.Columns.Add(column,column=="id"?typeof(long):typeof(string));table.Columns.Add("expand",typeof(bool));table.Columns.Add("toggle",typeof(bool));table.Columns.Add("depth",typeof(int));table.Columns.Add("section",typeof(bool));
            var matching=new HashSet<long>();string query=search.Text.Trim();if(query.Length>0)foreach(var entry in snapshot.Where(x=>(x.DisplayName+" "+x.Account.Code).Contains(query,StringComparison.OrdinalIgnoreCase))){matching.UnionWith(Family(entry.Account.Id));for(long? id=entry.Account.ParentId;id!=null;id=entries[id.Value].Account.ParentId)matching.Add(id.Value);}
            // Parents show the balance including sub-accounts plus, quietly, their own postings; leaves show just their balance.
            void Add(AccountOutlineEntry entry,int depth){long id=entry.Account.Id;if(query.Length>0&&!matching.Contains(id))return;int count=children[id].Count();table.Rows.Add(id,entry.DisplayName,entry.Account.Code,count>0?Store.Money(entry.Own):"",Store.Money(entry.Total),"",count>0,query.Length==0&&collapsedAccountGroups.Contains(id),depth,false);if(query.Length>0||!collapsedAccountGroups.Contains(id))foreach(var child in children[id])Add(child,depth+1);}
            foreach(var kind in AccountSectionKinds)
            {
                var roots=snapshot.Where(x=>x.Account.ParentId==null&&SectionKind(x.Account.Kind)==kind&&(query.Length==0||matching.Contains(x.Account.Id))).ToList();if(roots.Count==0)continue;
                long sectionId=SectionId(kind);table.Rows.Add(sectionId,AccountKind(kind),"","",Store.Money(roots.Sum(x=>x.Total)),AccountCount(snapshot.Count(x=>SectionKind(x.Account.Kind)==kind)),true,query.Length==0&&collapsedAccountGroups.Contains(sectionId),0,true);
                if(query.Length>0||!collapsedAccountGroups.Contains(sectionId))foreach(var root in roots)Add(root,0);
            }
            return table;
        }
        var table=Grid(Rows(),("name",T("الحساب","Account"),3),("code",T("الكود","Code"),1),("own",T("منها مباشر · JOD","Of which own · JOD"),1),("balance",T("الرصيد · JOD","Balance · JOD"),1));table.MaxHeight=double.PositiveInfinity;table.MinHeight=0;table.CanUserSortColumns=false;table.AllowDrop=organize;table.Tag=scope;
        table.Columns[1].Width=new DataGridLength(Math.Max(110,FontSize*5.5));table.Columns[1].MinWidth=Math.Max(100,FontSize*5);foreach(int numeric in new[]{2,3}){table.Columns[numeric].Width=new DataGridLength(Math.Max(150,FontSize*7.5));table.Columns[numeric].MinWidth=Math.Max(130,FontSize*6.5);}
        table.ColumnHeaderHeight=double.NaN;table.MinRowHeight=Math.Max(40,table.MinRowHeight);Ledger.SetShowsEmpty(table,false);
        foreach(int quiet in new[]{1,2}){if(table.Columns[quiet] is DataGridTextColumn text){var style=new Style(typeof(TextBlock),text.ElementStyle);var onSelected=new DataTrigger{Binding=new Binding(nameof(DataGridRow.IsSelected)){RelativeSource=new RelativeSource(RelativeSourceMode.FindAncestor,typeof(DataGridRow),1)},Value=true};onSelected.Setters.Add(new Setter(TextBlock.ForegroundProperty,ink));style.Triggers.Add(onSelected);text.ElementStyle=style;}}
        var rowStyle=new Style(typeof(DataGridRow),(Style)FindResource(typeof(DataGridRow)));var selection=new Trigger{Property=DataGridRow.IsSelectedProperty,Value=true};selection.Setters.Add(new Setter(Control.BackgroundProperty,UiTheme.SelectionTint(Resources)));selection.Setters.Add(new Setter(Control.ForegroundProperty,ink));rowStyle.Triggers.Add(selection);var sectionRow=new DataTrigger{Binding=new Binding("[section]"),Value=true};sectionRow.Setters.Add(new Setter(Control.BackgroundProperty,UiTheme.Brush(Resources,"Brush.Window")));rowStyle.Triggers.Add(sectionRow);table.RowStyle=rowStyle;
        var cellStyle=new Style(typeof(DataGridCell),(Style)FindResource(typeof(DataGridCell)));var selectedCell=new Trigger{Property=DataGridCell.IsSelectedProperty,Value=true};selectedCell.Setters.Add(new Setter(Control.ForegroundProperty,ink));cellStyle.Triggers.Add(selectedCell);table.CellStyle=cellStyle;
        var detail=new StackPanel();var editorActions=new StackPanel();var hint=Text("",16);hint.FontSize=TypeSize("Label");hint.Foreground=muted;hint.Margin=new(0);var undo=Btn(T("تراجع","Undo"),()=>{});undo.IsEnabled=editable&&lastAccountChange!=null;undo.Margin=new(12,0,0,0);
        TextBox? editName=null,editCode=null;ComboBox? editParent=null;long? editing=null;bool selecting=false;Window? editorDialog=null;
        bool Dirty()=>organize&&editing is long id&&entries.ContainsKey(id)&&(editName!.Text!=entries[id].DisplayName||editCode!.Text!=entries[id].Account.Code||(editParent!.SelectedItem as PositionChoice)?.Id!=entries[id].Account.ParentId);
        bool Discard()=>!Dirty()||MessageBox.Show(this,T("تجاهل التعديل غير المحفوظ؟","Discard the unsaved account edit?"),T("تعديل الحساب","Account edit"),MessageBoxButton.YesNo,MessageBoxImage.Question)==MessageBoxResult.Yes;
        leaveAccountEditor=Discard;
        void Refresh(long? selected,bool reload=false)
        {
            selecting=true;if(reload){snapshot=S.AccountOutline(vm.Arabic);entries=snapshot.ToDictionary(x=>x.Account.Id);children=snapshot.Where(x=>x.Account.ParentId!=null).ToLookup(x=>x.Account.ParentId!.Value);}
            // The deepest visible name still gets a readable width beside its indent, grip and arrow; long names ask for more, so they take fewer lines.
            var rows=Rows();var shown=rows.Rows.Cast<DataRow>().ToList();double letters=Math.Clamp(shown.Select(r=>r["name"].ToString()!.Length).DefaultIfEmpty(0).Max()/6.0,6,8);
            table.Columns[0].MinWidth=Math.Max(220,(organize?104:64)+shown.Select(r=>(int)r["depth"]).DefaultIfEmpty(0).Max()*28+TypeSize("Table")*letters);table.ItemsSource=rows.DefaultView;table.SelectedItem=((DataView)table.ItemsSource).Cast<DataRowView>().FirstOrDefault(r=>(long)r["id"]==selected);selectedAccountId=table.SelectedItem is DataRowView row?(long)row["id"]:null;selecting=false;Details();
            if(table.SelectedItem!=null)table.ScrollIntoView(table.SelectedItem);compactDetails.IsEnabled=selectedAccountId!=null;
            hint.Text=organize?T("اسحب المقبض إلى حساب رئيسي أو إلى عنوان النوع. الإفلات يحفظ النقل.","Drag the grip onto a parent account or a type heading. Dropping saves the move."):T("اختر حسابًا لعرض التفاصيل والأرصدة.","Select an account to see its details and balances.");
        }
        void SaveEdit()
        {
            if(editing is not long id)return;var before=S.AccountEdit(id);S.EditAccount(id,editCode!.Text,editName!.Text,vm.Arabic,(editParent!.SelectedItem as PositionChoice)?.Id);lastAccountChange=new(before,S.AccountEdit(id));undo.IsEnabled=true;editing=null;Refresh(id,true);hint.Text=T("تم حفظ التعديل. يمكنك التراجع.","Account saved. Undo is available.");editorDialog?.Close();
        }
        void Details()
        {
            detail.Children.Clear();editorActions.Children.Clear();editName=null;editCode=null;editParent=null;editing=selectedAccountId;newChild.IsEnabled=editable&&selectedAccountId!=null;
            if(selectedAccountId is not long id){detail.Children.Add(Text(T("اختر حسابًا لعرض تفاصيله","Select an account to view its details"),18));return;}
            var entry=entries[id];var account=entry.Account;
            var breadcrumb=Text(Breadcrumb(id),14);breadcrumb.FontSize=TypeSize("Small");breadcrumb.Foreground=muted;breadcrumb.Margin=new(0,0,0,8);detail.Children.Add(breadcrumb);
            var title=Text(entry.DisplayName,22,true);title.Margin=new(0,0,0,2);detail.Children.Add(title);var identity=Text(account.Code+" · "+AccountKind(account.Kind)+(children[id].Any()?" · "+SubAccountCount(children[id].Count()):""),16);identity.Foreground=muted;identity.Margin=new(0,0,0,16);detail.Children.Add(identity);
            FrameworkElement EditorField(string label,Control control) { var field=new StackPanel{Margin=new Thickness(0,0,0,12)};var caption=Text(label,16,true);caption.FontWeight=FontWeights.Medium;caption.Margin=new(0,0,0,4);field.Children.Add(caption);field.Children.Add(control);System.Windows.Automation.AutomationProperties.SetLabeledBy(control,caption);return field; }
            if(organize)
            {
                editName=Input(entry.DisplayName);editName.Name="AccountNameEditor";editCode=Input(account.Code,true);editCode.Name="AccountCodeEditor";editCode.IsEnabled=!account.System;
                editParent=new ComboBox{DisplayMemberPath="Label",SelectedValuePath="Id",ItemsSource=new[]{new PositionChoice(null,T("المستوى الرئيسي","Top level"))}.Concat(snapshot.Where(x=>x.Account.Kind==account.Kind&&!Family(id).Contains(x.Account.Id)).Select(x=>new PositionChoice(x.Account.Id,Breadcrumb(x.Account.Id)))).ToList()};editParent.SelectedValue=account.ParentId;if(editParent.SelectedIndex<0)editParent.SelectedIndex=0;
                editParent.Name="AccountParentEditor";
                editParent.MaxDropDownHeight=320;
                editParent.Resources[typeof(ScrollBar)]=FindResource("FormScrollBar");
                editParent.ToolTip=(editParent.SelectedItem as PositionChoice)?.Label;
                detail.Children.Add(EditorField(T("اسم الحساب","Account name"),editName));detail.Children.Add(EditorField(T("كود الحساب","Account code"),editCode));detail.Children.Add(EditorField(T("الحساب الرئيسي","Parent account"),editParent));
                var save=Btn(T("حفظ التعديل","Save changes"),SaveEdit,true);save.Name="AccountSaveButton";save.HorizontalAlignment=HorizontalAlignment.Stretch;save.Margin=new(0,12,0,0);editorActions.Children.Add(save);detail.Children.Add(Actions(Btn(T("نقل إلى…","Move to…"),()=>MoveDialog(id)),Btn(T("الأسماء والعناوين","Names & addresses"),()=>BilingualForm("accounts",id))));
            }
            else{var edit=Btn(T("تعديل الحساب","Edit account"),()=>AccountForm(account));edit.IsEnabled=editable;detail.Children.Add(Actions(edit,Btn(T("الأسماء والعناوين","Names & addresses"),()=>BilingualForm("accounts",id))));}
            detail.Children.Add(BalanceBlock(entry,children[id].ToList()));
        }
        void Move(long id,long? parent)
        {
            if(!ValidMove(id,parent,out var reason)){hint.Text=reason;return;}if(!Discard())return;var before=S.AccountEdit(id);S.MoveAccount(id,parent);lastAccountChange=new(before,S.AccountEdit(id));undo.IsEnabled=true;if(parent!=null)collapsedAccountGroups.Remove(parent.Value);editing=null;search.Text="";Refresh(id,true);hint.Text=T("تم نقل الحساب. يمكنك التراجع.","Account moved. Undo is available.");
        }
        void MoveDialog(long id)
        {
            if(!entries.TryGetValue(id,out var moving)||!Discard())return;var account=moving.Account;
            var (w,p,finish)=Dialog(T("نقل الحساب","Move account"),700,false);var current=Text(Breadcrumb(id),18);current.Foreground=muted;p.Children.Add(current);
            var choices=new[]{new PositionChoice(null,T("المستوى الرئيسي","Top level")+": "+AccountKind(account.Kind))}.Concat(snapshot.Where(x=>x.Account.Kind==account.Kind&&!Family(id).Contains(x.Account.Id)).Select(x=>new PositionChoice(x.Account.Id,Breadcrumb(x.Account.Id)))).ToList();
            var target=new ComboBox{ItemsSource=choices,DisplayMemberPath="Label",SelectedValuePath="Id"};target.SelectedValue=account.ParentId;if(target.SelectedIndex<0)target.SelectedIndex=0;
            p.Children.Add(Field(T("انقل تحت","Move under"),target));p.Children.Add(Text(T("يجب أن يكون الحساب الرئيسي من نفس النوع. يمكنك التراجع بعد النقل.","The parent must have the same type. You can undo after moving."),16));
            p.Children.Add(Btn(T("نقل","Move"),()=>{var parent=(target.SelectedItem as PositionChoice)?.Id;if(!ValidMove(id,parent,out var reason))throw new InvalidOperationException(reason);finish();Move(id,parent);},true));w.ShowDialog();
        }
        undo.Command=new RelayCommand(()=>Guard(()=>{if(lastAccountChange is not AccountChange change||!Discard())return;S.UndoAccountEdit(change.Before,change.After);lastAccountChange=null;undo.IsEnabled=false;editing=null;for(long? id=change.Before.Parent;id!=null;id=entries[id.Value].Account.ParentId)collapsedAccountGroups.Remove(id.Value);search.Text="";Refresh(change.Before.Id,true);hint.Text=T("تم التراجع عن آخر تغيير","Last change undone");}));
        undo.ToolTip=T("التراجع عن آخر نقل أو تعديل محفوظ","Undo the last saved move or edit");ToolTipService.SetShowOnDisabled(undo,true);
        var outline=new FrameworkElementFactory(typeof(DockPanel));outline.SetBinding(FrameworkElement.MarginProperty,new Binding("[depth]"){Converter=new AccountIndent()});
        if(organize){var handle=new FrameworkElementFactory(typeof(Button));handle.SetValue(FrameworkElement.NameProperty,"AccountDragHandle");handle.SetValue(FrameworkElement.StyleProperty,ButtonStyle("QuietButton"));handle.SetValue(Control.MinWidthProperty,40.0);handle.SetValue(FrameworkElement.WidthProperty,40.0);handle.SetValue(Control.MinHeightProperty,40.0);handle.SetValue(Control.PaddingProperty,new Thickness(0));handle.SetValue(FrameworkElement.MarginProperty,new Thickness(0));handle.SetValue(Control.BorderThicknessProperty,new Thickness(0));handle.SetValue(Control.BackgroundProperty,Brushes.Transparent);handle.SetValue(FrameworkElement.CursorProperty,Cursors.SizeAll);handle.SetValue(DockPanel.DockProperty,Dock.Left);handle.SetBinding(UIElement.VisibilityProperty,new Binding("[section]"){Converter=new HiddenWhenTrue()});handle.SetValue(System.Windows.Automation.AutomationProperties.NameProperty,T("اسحب الحساب","Drag account"));var dots=new GeometryGroup();foreach(double x in new[]{3.0,10.0})foreach(double y in new[]{3.0,10.0,17.0})dots.Children.Add(new EllipseGeometry(new Point(x,y),1.5,1.5));var mark=new FrameworkElementFactory(typeof(System.Windows.Shapes.Path));mark.SetValue(System.Windows.Shapes.Path.DataProperty,dots);mark.SetValue(Shape.FillProperty,muted);mark.SetValue(FrameworkElement.WidthProperty,12.0);mark.SetValue(FrameworkElement.HeightProperty,18.0);mark.SetValue(Shape.StretchProperty,Stretch.Uniform);mark.SetValue(UIElement.IsHitTestVisibleProperty,false);handle.AppendChild(mark);outline.AppendChild(handle);}
        var toggle=new FrameworkElementFactory(typeof(Button));toggle.SetValue(FrameworkElement.NameProperty,"AccountDisclosure");toggle.SetValue(FrameworkElement.StyleProperty,ButtonStyle("QuietButton"));toggle.SetValue(Control.MinHeightProperty,40.0);toggle.SetValue(FrameworkElement.WidthProperty,44.0);toggle.SetValue(Control.PaddingProperty,new Thickness(0));toggle.SetValue(FrameworkElement.MarginProperty,new Thickness(0));toggle.SetValue(Control.BorderThicknessProperty,new Thickness(0));toggle.SetValue(Control.BackgroundProperty,Brushes.Transparent);toggle.SetValue(DockPanel.DockProperty,Dock.Left);toggle.SetBinding(UIElement.VisibilityProperty,new Binding("[expand]"){Converter=new DisclosureVisibility()});toggle.SetValue(System.Windows.Automation.AutomationProperties.NameProperty,T("طي أو فتح الفروع","Collapse or expand children"));
        var chevron=new FrameworkElementFactory(typeof(System.Windows.Shapes.Path));chevron.SetBinding(System.Windows.Shapes.Path.DataProperty,new Binding("[toggle]"){Converter=new DisclosureGeometry(vm.Arabic)});chevron.SetValue(Shape.StrokeProperty,muted);chevron.SetValue(Shape.StrokeThicknessProperty,2.0);chevron.SetValue(Shape.StrokeStartLineCapProperty,PenLineCap.Round);chevron.SetValue(Shape.StrokeEndLineCapProperty,PenLineCap.Round);chevron.SetValue(Shape.StrokeLineJoinProperty,PenLineJoin.Round);chevron.SetValue(FrameworkElement.WidthProperty,18.0);chevron.SetValue(FrameworkElement.HeightProperty,18.0);chevron.SetValue(Shape.StretchProperty,Stretch.Uniform);chevron.SetValue(UIElement.IsHitTestVisibleProperty,false);toggle.AppendChild(chevron);
        toggle.AddHandler(Button.ClickEvent,new RoutedEventHandler((s,e)=>{if(((Button)s).DataContext is DataRowView row&&Discard()){long id=(long)row["id"];if(!collapsedAccountGroups.Add(id))collapsedAccountGroups.Remove(id);editing=null;Refresh(id);}e.Handled=true;}));outline.AppendChild(toggle);
        var dot=new FrameworkElementFactory(typeof(System.Windows.Shapes.Ellipse));dot.SetValue(FrameworkElement.WidthProperty,6.0);dot.SetValue(FrameworkElement.HeightProperty,6.0);dot.SetValue(FrameworkElement.MarginProperty,new Thickness(19,0,19,0));dot.SetValue(Shape.FillProperty,muted);dot.SetValue(DockPanel.DockProperty,Dock.Left);dot.SetValue(UIElement.IsHitTestVisibleProperty,false);dot.SetBinding(UIElement.VisibilityProperty,new Binding("[expand]"){Converter=new CollapsedWhenTrue()});outline.AppendChild(dot);
        var sub=new FrameworkElementFactory(typeof(TextBlock));sub.SetBinding(TextBlock.TextProperty,new Binding("[sub]"));sub.SetValue(DockPanel.DockProperty,Dock.Right);sub.SetValue(TextBlock.ForegroundProperty,muted);sub.SetValue(TextBlock.FontSizeProperty,TypeSize("Small"));sub.SetValue(FrameworkElement.MarginProperty,new Thickness(12,0,0,0));sub.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);sub.SetValue(TextBlock.TextWrappingProperty,TextWrapping.Wrap);outline.AppendChild(sub);
        var name=new FrameworkElementFactory(typeof(TextBlock));name.SetBinding(TextBlock.TextProperty,new Binding("[name]"));name.SetBinding(FrameworkElement.ToolTipProperty,new Binding("[name]"));name.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);name.SetValue(TextBlock.TextWrappingProperty,TextWrapping.Wrap);name.SetValue(FrameworkElement.MarginProperty,new Thickness(0,5,8,5));var labelStyle=new Style(typeof(TextBlock));var parent=new DataTrigger{Binding=new Binding("[expand]"),Value=true};parent.Setters.Add(new Setter(TextBlock.FontWeightProperty,FontWeights.SemiBold));labelStyle.Triggers.Add(parent);var sectionLabel=new DataTrigger{Binding=new Binding("[section]"),Value=true};sectionLabel.Setters.Add(new Setter(TextBlock.ForegroundProperty,UiTheme.Brush(Resources,"Brush.Secondary")));labelStyle.Triggers.Add(sectionLabel);name.SetValue(FrameworkElement.StyleProperty,labelStyle);outline.AppendChild(name);
        var guide=new FrameworkElementFactory(typeof(Border));guide.SetValue(FrameworkElement.WidthProperty,1.0);guide.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Left);guide.SetValue(Border.BackgroundProperty,UiTheme.Brush(Resources,"Brush.Border"));guide.SetValue(UIElement.OpacityProperty,0.35);guide.SetValue(UIElement.IsHitTestVisibleProperty,false);guide.SetBinding(FrameworkElement.MarginProperty,new Binding("[depth]"){Converter=new GuideMargin()});guide.SetBinding(UIElement.VisibilityProperty,new Binding("[depth]"){Converter=new GuideVisibility()});
        var cell=new FrameworkElementFactory(typeof(System.Windows.Controls.Grid));cell.AppendChild(guide);cell.AppendChild(outline);
        table.Columns[0]=new DataGridTemplateColumn{Header=T("الحساب","Account"),HeaderStyle=table.Columns[0].HeaderStyle,Width=new DataGridLength(3,DataGridLengthUnitType.Star),MinWidth=Math.Max(220,FontSize*11),ClipboardContentBinding=new Binding("[name]"),CellTemplate=new DataTemplate{VisualTree=cell}};
        table.SelectionChanged+=(s,e)=>{if(selecting)return;var next=table.SelectedItem is DataRowView row?(long?)row["id"]:null;if(!Discard()){selecting=true;table.SelectedItem=((DataView)table.ItemsSource).Cast<DataRowView>().FirstOrDefault(r=>(long)r["id"]==selectedAccountId);selecting=false;return;}if(next is long header&&header<0){if(!collapsedAccountGroups.Add(header))collapsedAccountGroups.Remove(header);editing=null;Dispatcher.BeginInvoke(()=>Refresh(selectedAccountId));return;}selectedAccountId=next;Details();};
        var debounce=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(180)};search.TextChanged+=(s,e)=>{debounce.Stop();debounce.Start();};debounce.Tick+=(s,e)=>{debounce.Stop();if(vm.Route is not ("accounts" or "organize-accounts"))return;if(Discard()){editing=null;Refresh(selectedAccountId);}};search.Unloaded+=(s,e)=>debounce.Stop();
        newAccount.Command=new RelayCommand(()=>Guard(()=>{if(Discard()){editing=null;AccountForm(null,null,"accounts");}}));newAccount.ToolTip=T("حساب رئيسي جديد","New top-level account");
        newChild.Command=new RelayCommand(()=>Guard(()=>{if(selectedAccountId is long id&&Discard()){editing=null;AccountForm(null,id,"accounts");}}));newChild.ToolTip=T("حساب فرعي للحساب المحدد","New account under the selected one");
        var commands=new WrapPanel{HorizontalAlignment=HorizontalAlignment.Right};foreach(var button in new[]{compactDetails,newAccount,newChild}){button.Margin=new(8,0,0,0);commands.Children.Add(button);}if(organize){undo.Margin=new(0);commands.Children.Insert(0,undo);}
        var toolbar=new System.Windows.Controls.Grid{Margin=new Thickness(0,0,0,12)};toolbar.ColumnDefinitions.Add(new ColumnDefinition());toolbar.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});toolbar.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});toolbar.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});var heading=Text(T("دليل الحسابات","Accounts"),24,true);heading.FontSize=TypeSize("Title");heading.VerticalAlignment=VerticalAlignment.Center;heading.Margin=new(0);toolbar.Children.Add(heading);System.Windows.Controls.Grid.SetColumn(commands,1);toolbar.Children.Add(commands);body.Children.Add(toolbar);
        toolbar.SizeChanged+=(s,e)=>{bool small=toolbar.ActualWidth<900;System.Windows.Controls.Grid.SetColumn(commands,small?0:1);System.Windows.Controls.Grid.SetRow(commands,small?1:0);System.Windows.Controls.Grid.SetColumnSpan(commands,small?2:1);commands.Margin=small?new Thickness(0,12,0,0):new Thickness(16,0,0,0);};
        var tree=new DockPanel();var filter=new DockPanel();var searchCaption=Text(T("بحث بالاسم أو الكود","Search name or code"),14,true);searchCaption.FontSize=TypeSize("Label");searchCaption.FontWeight=FontWeights.Medium;searchCaption.Margin=new(0,0,12,0);searchCaption.VerticalAlignment=VerticalAlignment.Center;searchCaption.MaxWidth=TypeSize("Body")*11;DockPanel.SetDock(searchCaption,Dock.Left);filter.Children.Add(searchCaption);filter.Children.Add(search);var filterSurface=new Border{Child=filter,Padding=new Thickness(12,8,12,8),BorderBrush=UiTheme.Brush(Resources,"Brush.Divider"),BorderThickness=new Thickness(0,0,0,1)};DockPanel.SetDock(filterSurface,Dock.Top);tree.Children.Add(filterSurface);
        tree.Children.Add(TableSurface(table,table));
        var treeSurface=new Border{Name="AccountTreeSurface",Child=tree,Background=UiTheme.Brush(Resources,"Brush.Surface"),BorderBrush=UiTheme.Brush(Resources,"Brush.Divider"),BorderThickness=new Thickness(1),ClipToBounds=true};table.BorderThickness=new Thickness(0);
        table.Margin=new(0);detail.Margin=new Thickness(0,0,12,8);editorActions.Margin=new(0,0,12,0);
        var editorScroll=new ScrollViewer{Content=detail,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};editorScroll.Resources[typeof(ScrollBar)]=FindResource("FormScrollBar");var editorLayout=new DockPanel();DockPanel.SetDock(editorActions,Dock.Bottom);editorLayout.Children.Add(editorActions);editorLayout.Children.Add(editorScroll);var editorSurface=new Border{Name="AccountInlineEditor",Child=editorLayout,Padding=new Thickness(20),Background=UiTheme.Brush(Resources,"Brush.Surface"),BorderBrush=UiTheme.Brush(Resources,"Brush.Divider"),BorderThickness=new Thickness(1),Margin=new Thickness(16,0,0,0)};
        var content=new System.Windows.Controls.Grid();content.ColumnDefinitions.Add(new ColumnDefinition());content.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(380)});content.Children.Add(treeSurface);System.Windows.Controls.Grid.SetColumn(editorSurface,1);content.Children.Add(editorSurface);bool compact=false;
        content.SizeChanged+=(s,e)=>{double editorWidth=Math.Max(380,FontSize*18+20);compact=content.ActualWidth<editorWidth+380||content.ActualHeight<FontSize*22;content.ColumnDefinitions[1].Width=new GridLength(compact?0:editorWidth);editorSurface.Visibility=compact&&editorDialog==null?Visibility.Collapsed:Visibility.Visible;compactDetails.Visibility=compact?Visibility.Visible:Visibility.Collapsed;};
        void OpenDetails(){if(selectedAccountId==null)return;if(!compact){editName?.Focus();return;}if(editorDialog!=null)return;content.Children.Remove(editorSurface);editorSurface.Visibility=Visibility.Visible;editorSurface.Margin=new(0);var window=new Window{Owner=this,Title=T(organize?"تعديل الحساب":"تفاصيل الحساب",organize?"Edit account":"Account details"),Width=Math.Min(560,ActualWidth-32),Height=Math.Min(640,ActualHeight-32),WindowStartupLocation=WindowStartupLocation.CenterOwner,ResizeMode=ResizeMode.CanResize,Resources=Resources,FontFamily=FontFamily,FontSize=FontSize,FlowDirection=FlowDirection,Foreground=ink,Background=UiTheme.Brush(Resources,"Brush.Surface"),Content=editorSurface};editorDialog=window;window.Closing+=(s,e)=>{if(!Discard()){e.Cancel=true;return;}editing=null;Details();};window.Closed+=(s,e)=>{window.Content=null;editorDialog=null;editorSurface.Margin=new(16,0,0,0);editorSurface.Visibility=compact?Visibility.Collapsed:Visibility.Visible;content.Children.Add(editorSurface);};if(previewDirectory!=null&&previewCaptureName!=null){string capture=previewCaptureName;window.Loaded+=(s,e)=>window.Dispatcher.BeginInvoke(()=>{try{AccountEditorLayoutChecks(window);Capture(window,System.IO.Path.Combine(previewDirectory,(vm.Arabic?"ar":"en")+"-"+capture+".png"));}finally{window.Close();}},System.Windows.Threading.DispatcherPriority.ContextIdle);}window.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape){window.Close();e.Handled=true;}};window.Loaded+=(s,e)=>editName?.Focus();window.ShowDialog();}
        compactDetails.Command=new RelayCommand(()=>Guard(OpenDetails));table.MouseDoubleClick+=(s,e)=>{if(Ancestor<Button>(e.OriginalSource as DependencyObject)==null)Guard(OpenDetails);};table.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.F2){Guard(OpenDetails);e.Handled=true;}};
        var layout=new System.Windows.Controls.Grid{Margin=new Thickness(24,12,24,16)};layout.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});layout.RowDefinitions.Add(new RowDefinition());layout.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});body.Margin=new Thickness(0);contentViewport.Content=null;layout.Children.Add(body);System.Windows.Controls.Grid.SetRow(content,1);layout.Children.Add(content);hint.Margin=new(0,12,0,0);System.Windows.Controls.Grid.SetRow(hint,2);layout.Children.Add(hint);workspaceTable=table;dataWorkspace=layout;
        // The page fills the window exactly; only when the window is too short for a few accounts does it scroll as a whole.
        content.MinHeight=(double)Resources["Row.Height"]*5+TypeSize("Table")*8;var page=new ScrollViewer{Content=layout,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};page.Resources[typeof(ScrollBar)]=FindResource("FormScrollBar");
        void Fill()=>layout.Height=Math.Max(page.ActualHeight-layout.Margin.Top-layout.Margin.Bottom,body.DesiredSize.Height+hint.DesiredSize.Height+content.MinHeight);
        layout.Height=Math.Max(workspaceViewport.ActualHeight-layout.Margin.Top-layout.Margin.Bottom,content.MinHeight+200);page.SizeChanged+=(_,_)=>Fill();body.SizeChanged+=(_,_)=>Fill();hint.SizeChanged+=(_,_)=>Fill();
        workspaceViewport.Children.Clear();workspaceViewport.Children.Add(page);
        if(organize)InstallAccountDragging(table,scope,ValidMove,(id,section)=>entries.TryGetValue(id,out var moving)&&SectionKind(moving.Account.Kind)==SectionKindOf(section),Move,()=>Refresh(selectedAccountId),hint);
        selectedAccountId??=snapshot.FirstOrDefault(x=>x.Account.Kind=="Expense"&&x.Account.ParentId==null)?.Account.Id??snapshot.FirstOrDefault()?.Account.Id;Refresh(selectedAccountId);table.SetValue(System.Windows.Automation.AutomationProperties.HelpTextProperty,T("شجرة الحسابات","Account tree"));table.ToolTip=null;
    }
    delegate bool AccountMoveValidator(long id,long? parent,out string reason);
    void InstallAccountDragging(DataGrid table,Guid scope,AccountMoveValidator valid,Func<long,long,bool> sameType,Action<long,long?> move,Action refresh,TextBlock hint)
    {
        Point start=default;long? dragging=null;DataGridRow? highlighted=null;DateTime lastScroll=DateTime.MinValue,hoverSince=DateTime.MinValue;long? hover=null;
        void Clear(){highlighted?.ClearValue(Control.BackgroundProperty);highlighted?.ClearValue(Control.BorderBrushProperty);highlighted?.ClearValue(Control.BorderThicknessProperty);highlighted=null;}
        AccountDrag? Read(IDataObject data){if(!data.GetDataPresent(AccountDragFormat)||data.GetData(AccountDragFormat) is not string payload)return null;var parts=payload.Split('|');return parts.Length==2&&Guid.TryParse(parts[0],out var origin)&&origin==scope&&long.TryParse(parts[1],out long id)?new(origin,id):null;}
        table.PreviewMouseLeftButtonDown+=(s,e)=>{dragging=null;var handle=Ancestor<Button>(e.OriginalSource as DependencyObject);if(handle?.Name!="AccountDragHandle"||handle.DataContext is not DataRowView row)return;start=e.GetPosition(table);dragging=(long)row["id"];};
        table.PreviewMouseMove+=(s,e)=>{if(e.LeftButton!=MouseButtonState.Pressed){dragging=null;return;}if(dragging is not long id)return;var point=e.GetPosition(table);if(Math.Abs(point.X-start.X)<SystemParameters.MinimumHorizontalDragDistance&&Math.Abs(point.Y-start.Y)<SystemParameters.MinimumVerticalDragDistance)return;dragging=null;try{DragDrop.DoDragDrop(table,new DataObject(AccountDragFormat,scope.ToString("N")+"|"+id),DragDropEffects.Move);}finally{Clear();hover=null;}};
        // A type heading (negative id) means "top level"; any other row is the new parent.
        bool Target(DragEventArgs e,out AccountDrag? drag,out DataGridRow? row,out long? parent,out string reason)
        {
            drag=Read(e.Data);row=Ancestor<DataGridRow>(e.OriginalSource as DependencyObject);parent=null;reason="";
            if(drag==null||row?.Item is not DataRowView value)return false;long target=(long)value["id"];parent=target<0?null:target;
            if(target<0&&!sameType(drag.Id,target)){reason=T("هذا العنوان لنوع حساب آخر","That heading is for a different account type");return false;}
            return valid(drag.Id,parent,out reason);
        }
        void Over(DragEventArgs e)
        {
            Clear();e.Effects=DragDropEffects.None;e.Handled=true;
            if((DateTime.UtcNow-lastScroll).TotalMilliseconds>100){var point=e.GetPosition(table);var scroll=Descendants<ScrollViewer>(table).FirstOrDefault();if(point.Y<70)scroll?.LineUp();else if(point.Y>table.ActualHeight-40)scroll?.LineDown();lastScroll=DateTime.UtcNow;}
            if(!Target(e,out var drag,out var row,out var parent,out string reason)){if(drag!=null&&row!=null&&reason.Length>0)hint.Text=reason;return;}
            e.Effects=DragDropEffects.Move;hint.Text=parent==null?T("اتركه هنا ليصبح حسابًا رئيسيًا","Drop here to make a main account"):T("اتركه هنا ليصبح فرعًا للحساب","Drop here to make a child account");
            long target=(long)((DataRowView)row!.Item)["id"];highlighted=row;row.Background=UiTheme.Brush(Resources,"Brush.Sunken");row.BorderBrush=accent;row.BorderThickness=new Thickness(0,1,0,1);
            if(hover!=target){hover=target;hoverSince=DateTime.UtcNow;}else if(collapsedAccountGroups.Contains(target)&&(DateTime.UtcNow-hoverSince).TotalMilliseconds>650){collapsedAccountGroups.Remove(target);refresh();hoverSince=DateTime.UtcNow;}
        }
        void Drop(DragEventArgs e){Clear();e.Handled=true;if(!Target(e,out var drag,out _,out var parent,out _)||drag==null)return;Guard(()=>move(drag.Id,parent));}
        table.DragOver+=(s,e)=>Over(e);table.Drop+=(s,e)=>Drop(e);table.DragLeave+=(s,e)=>{Clear();hover=null;};
    }
}
