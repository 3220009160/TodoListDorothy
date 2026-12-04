using System;
using System.Globalization;
namespace DesktopTodo
{
    internal struct RgbColor
    {
        internal byte R, G, B;
        internal RgbColor(byte r, byte g, byte b) { R=r; G=g; B=b; }
        internal string Hex { get { return "#"+R.ToString("X2")+G.ToString("X2")+B.ToString("X2"); } }
    }
    internal static class ColorMath
    {
        internal static bool TryParse(string text, out RgbColor color)
        {
            color=new RgbColor(); if(text==null)return false;
            text=text.Trim().TrimStart('#'); uint value;
            if(text.Length!=6 || !UInt32.TryParse(text,NumberStyles.HexNumber,CultureInfo.InvariantCulture,out value))return false;
            color=new RgbColor((byte)(value>>16),(byte)(value>>8),(byte)value);return true;
        }
        internal static RgbColor FromHsv(double h,double s,double v)
        {
            h=(h%360+360)%360; s=Math.Max(0,Math.Min(1,s));v=Math.Max(0,Math.Min(1,v));
            double c=v*s, x=c*(1-Math.Abs(h/60%2-1)), m=v-c, r=0,g=0,b=0;
            if(h<60){r=c;g=x;}else if(h<120){r=x;g=c;}else if(h<180){g=c;b=x;}
            else if(h<240){g=x;b=c;}else if(h<300){r=x;b=c;}else{r=c;b=x;}
            return new RgbColor((byte)Math.Round((r+m)*255),(byte)Math.Round((g+m)*255),(byte)Math.Round((b+m)*255));
        }
        internal static void ToHsv(RgbColor color,out double h,out double s,out double v)
        {
            double r=color.R/255.0,g=color.G/255.0,b=color.B/255.0;
            double max=Math.Max(r,Math.Max(g,b)),min=Math.Min(r,Math.Min(g,b)),d=max-min;
            h=d==0?0:max==r?60*((g-b)/d%6):max==g?60*((b-r)/d+2):60*((r-g)/d+4);
            if(h<0)h+=360;s=max==0?0:d/max;v=max;
        }
    }
}
