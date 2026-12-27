using System.Windows;
using System.Windows.Media;
namespace Hisab;
public static class UiTheme
{
    public static ResourceDictionary Create()
    {
        var resources=new ResourceDictionary{Source=new Uri("/Hisab;component/Theme.xaml",UriKind.Relative)};
        resources["Font.Ui"]=new FontFamily(new Uri("pack://application:,,,/Hisab;component/"),"./Assets/Fonts/#IBM Plex Sans Arabic, Segoe UI");
        if(SystemParameters.HighContrast)
        {
            foreach(var key in new[]{"Brush.Window","Brush.Surface","Brush.Sunken","Brush.Head","Brush.Nav","Brush.NavHover","Brush.Success.Tint","Brush.Warning.Tint","Brush.Danger.Tint","Brush.Info.Tint","Brush.Neutral.Tint"})resources[key]=SystemColors.WindowBrush;
            foreach(var key in new[]{"Brush.Text","Brush.Secondary","Brush.NavText","Brush.NavMuted","Brush.Border","Brush.Divider","Brush.FieldEdge","Brush.Rule","Brush.Focus","Brush.NavFocus","Brush.Success","Brush.Warning","Brush.Danger","Brush.Info","Brush.Neutral"})resources[key]=SystemColors.WindowTextBrush;
            foreach(var key in new[]{"Brush.Primary","Brush.Primary.Hover","Brush.Primary.Pressed","Brush.Selection"})resources[key]=SystemColors.HighlightBrush;
            foreach(var key in new[]{"Brush.OnPrimary","Brush.SelectionText"})resources[key]=SystemColors.HighlightTextBrush;
            // The open tab carries Brush.Text, so it stays on the window colour.
            resources["Brush.NavSelected"]=SystemColors.WindowBrush;
        }
        Scale(resources,20);
        return resources;
    }
    // Every size is a ratio of the text size the user saved (14 to 28), with a floor that keeps it readable and clickable.
    public static void Scale(ResourceDictionary resources,double size)
    {
        foreach(var (key,ratio,floor) in new[]{("Type.Title",1.3,19.0),("Type.Heading",1.1,17.0),("Type.Section",.95,16.0),("Type.Body",.8,14.0),("Type.Table",.78,14.0),("Type.Label",.75,14.0),("Type.Small",.68,13.0),("Control.Height",2.0,40.0),("Row.Height",2.0,36.0)})resources[key]=Math.Max(floor,size*ratio);
    }
    public static Brush Brush(ResourceDictionary resources,string key)=>(Brush)resources[key];
    public static Brush SelectionTint(ResourceDictionary resources)=>Brush(resources,"Brush.Selection");
}
