using System.Windows;
using System.Windows.Media;
namespace Hisab;
public static class UiTheme
{
    public static ResourceDictionary Create()
    {
        var resources=new ResourceDictionary{Source=new Uri("/Hisab;component/Theme.xaml",UriKind.Relative)};
        if(SystemParameters.HighContrast)
        {
            void Map(Brush system,params string[] names){foreach(var name in names)resources["Brush."+name]=system;}
            Map(SystemColors.WindowBrush,"Window","Surface","Sunken","Nav","NavHover","Disabled","PrimaryTint","SuccessTint","WarningTint","DangerTint","InfoTint","NeutralTint");
            Map(SystemColors.WindowTextBrush,"Text","Secondary","Border","BorderSoft","Divider","Focus","PrimaryText","NavText","NavMuted","NavLine","NavFocus","Success","Warning","Danger","Info","Neutral");
            Map(SystemColors.HighlightBrush,"Primary","PrimaryHover","PrimaryPressed","Selection","NavSelected");
            Map(SystemColors.HighlightTextBrush,"OnPrimary","SelectionText");
            Map(SystemColors.GrayTextBrush,"DisabledText");
        }
        ApplyScale(resources,20);
        return resources;
    }
    // Every role is a share of the saved text size with a readable floor (DESIGN-SYSTEM.md, section 3).
    public static void ApplyScale(ResourceDictionary resources,double size)
    {
        void Role(string name,double share,double floor)=>resources["Type."+name]=Math.Max(floor,Math.Round(size*share));
        Role("Title",1.3,20);Role("Section",.95,16);Role("Body",.85,14);Role("Table",.8,14);Role("Label",.75,14);Role("Caption",.7,13);Role("Nav",.8,14);
        resources["Control.Height"]=Math.Max(40,size*2);resources["Row.Height"]=Math.Max(36,size*2);resources["Nav.Height"]=Math.Max(36,size*1.9);
    }
    public static double Size(ResourceDictionary resources,string key)=>(double)resources[key];
    public static Brush Brush(ResourceDictionary resources,string key)=>(Brush)resources[key];
    // High contrast keeps the plain surface: these callers do not switch their text to the highlight colour.
    public static Brush SelectionTint(ResourceDictionary resources)=>Brush(resources,SystemParameters.HighContrast?"Brush.Sunken":"Brush.Selection");
}
