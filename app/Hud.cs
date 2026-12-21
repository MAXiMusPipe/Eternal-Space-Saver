using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Collections.Generic;
using System.Reflection;
using System.Windows.Forms;

namespace Eternal {
    internal static class Hud {
        static readonly Dictionary<string,Bitmap> art=new Dictionary<string,Bitmap>();
        public static Bitmap Resource(string name) {
            if(art.TryGetValue(name,out var result)) return result;
            using var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
            using var image=Image.FromStream(stream);
            return art[name]=new Bitmap(image);
        }
        public static Color RGB(int c)=>Color.FromArgb((c>>16)&255,(c>>8)&255,c&255);
        static void Fill(Graphics g,int color,int x,int y,int w,int h) {
            using var b=new SolidBrush(RGB(color)); g.FillRectangle(b,x,y,w,h);
        }
        public static void Draw(Graphics g,string id,Rectangle dst) {
            var img=Resource(id);
            if(dst.Size==img.Size){g.DrawImageUnscaled(img,dst.Location);return;}
            var state=g.Save();
            g.InterpolationMode=dst.Width%img.Width==0 && dst.Height%img.Height==0
                ? InterpolationMode.NearestNeighbor : InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode=PixelOffsetMode.Half;
            g.DrawImage(img,dst,0,0,img.Width,img.Height,GraphicsUnit.Pixel);
            g.Restore(state);
        }
        public static void Portrait(Graphics g,int px,Point center,float scale) {
            string name=px==2048?"STFST01":"STFEVL2";
            var size=Resource(name).Size;
            int w=(int)Math.Round(size.Width*scale),h=(int)Math.Round(size.Height*scale);
            Draw(g,name,new Rectangle(center.X-w/2,center.Y-h/2,w,h));
        }
        // The upper part of the health panel is bare metal, without baked-in text.
        public static void Panel(Graphics g,Rectangle area,bool bright=false) {
            var state=g.Save();
            g.InterpolationMode=InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode=PixelOffsetMode.Half;
            g.DrawImage(Resource("STBAR"),area,96,0,112,43,GraphicsUnit.Pixel);
            using var shade=new LinearGradientBrush(area,Color.FromArgb(bright?0:139,16,16,17),
                Color.FromArgb(bright?101:195,9,9,10),90f);
            g.FillRectangle(shade,area);
            g.Restore(state);
        }
        // Pixel versions of the Unicode symbols keep the same palette on older Windows emoji fonts.
        public static void Icon(Graphics g,string key,int x,int y,int side) {
            var state=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(side/16f,side/16f);
            void P(int c,int a,int b,int w,int h)=>Fill(g,c,a,b,w,h);
            const int k=0x171314,white=0xfff9e8;
            switch(key) {
            case "📦":
                P(k,0,3,16,12);P(0xc88338,1,4,14,10);P(0xf3b968,1,4,9,10);P(0xffda8f,1,2,14,3);
                P(0xb67932,9,5,1,9);P(0x955222,5,2,2,6);P(0xffe5a2,6,2,1,5);P(0x73421f,2,11,4,1);
                break;
            case "🗜️":
                P(k,1,1,12,4);P(k,1,2,5,11);P(k,1,10,12,4);
                P(0x979eac,2,2,10,2);P(0x979eac,2,3,3,9);P(0xc9ced4,2,2,2,9);P(white,2,1,10,1);
                P(0x979eac,2,11,11,2);P(0xe9eced,3,11,9,1);P(k,9,7,3,9);P(0xe7e7de,10,7,1,9);
                P(0xf7bb41,8,6,5,2);P(0xf7bb41,7,14,8,1);break;
            case "💾": g.Restore(state); Draw(g,"STDISK",new Rectangle(x,y,side,side));return;
            case "🌐":
                const int blue=0x63c9fc;
                P(blue,5,1,6,1);P(blue,5,14,6,1);P(blue,1,5,1,6);P(blue,14,5,1,6);
                for(int i=0;i<3;i++)foreach(int a in new[]{2+i,13-i})foreach(int b in new[]{4-i,11+i})P(blue,a,b,1,1);
                P(blue,2,5,12,1);P(blue,2,10,12,1);P(blue,5,4,1,8);P(blue,10,4,1,8);
                P(blue,6,2,1,2);P(blue,9,2,1,2);P(blue,6,12,1,2);P(blue,9,12,1,2);break;
            case "✅":
                P(k,0,0,16,16);P(0x357343,1,1,14,14);P(0x55a957,1,1,13,12);P(0x92dc75,1,1,13,1);
                for(int i=0;i<4;i++)P(white,3+i,7+i,2,2);
                for(int i=0;i<7;i++)P(white,6+i,10-i,2,2);break;
            }
            g.Restore(state);
        }


    }

    internal sealed class Meter:Control {
        public string Title="",Symbol;
        readonly float zoom;
        public Meter(float z,string symbol){
            DoubleBuffered=true;zoom=z;Symbol=symbol;
            Font=new Font("Segoe UI",14*z,FontStyle.Bold,GraphicsUnit.Pixel);
        }
        protected override void OnTextChanged(EventArgs e){base.OnTextChanged(e);Invalidate();}
        protected override void OnPaint(PaintEventArgs e) {
            var g=e.Graphics;
            int S(int i)=>(int)Math.Round(i*zoom);
            Hud.Panel(g,ClientRectangle,true);
            string[] parts=Text.Split(' ');
            string value=parts[0];
            string suffix=parts.Length>1?parts[1]:"";
            using var unit=new Font("Consolas",18*zoom,FontStyle.Bold,GraphicsUnit.Pixel);
            int uw=TextRenderer.MeasureText(suffix,unit).Width;
            string Sprite(char c)=>char.IsDigit(c)?"STTNUM"+c:c=='—'?"STTMINUS":"STCFN046";
            int units=0;
            foreach(char c in value) units+=Hud.Resource(Sprite(c)).Width+(c=='.'||c==','?4:0);
            float ratio=Math.Min(1.25f*zoom,(float)(Width-uw-S(28))/Math.Max(1,units));
            int x=(Width-(int)(units*ratio)-uw-S(6))/2;
            int baseline=S(54);
            foreach(char c in value) {
                string id=Sprite(c);
                var img=Hud.Resource(id);
                int w=(int)Math.Round(img.Width*ratio),h=(int)Math.Round(img.Height*ratio);
                int inset=id=="STCFN046"?(int)Math.Round(2*ratio):0;
                Hud.Draw(g,id,new Rectangle(x+inset,baseline-h,w,h));
                x+=w+2*inset;
            }
            void Caption(string text,Font f,int left,int y,Color color) {
                TextRenderer.DrawText(g,text,f,new Point(left+1,y+2),Color.Black);
                TextRenderer.DrawText(g,text,f,new Point(left,y),color);
            }
            Caption(suffix,unit,x+S(6),S(31),Hud.RGB(0xffdc6e));
            int tw=TextRenderer.MeasureText(Title,Font).Width;
            int tx=(Width-tw-S(24))/2;
            Caption(Title,Font,tx,S(63),Hud.RGB(0xfff8eb));
            Hud.Icon(g,Symbol,tx+tw+S(4),S(64),S(18));
        }
    }

    internal sealed class ProgressRail:Control {
        double fraction;
        public double Fraction { get=>fraction; set{fraction=value;Invalidate();} }
        public ProgressRail(){DoubleBuffered=true;}
        protected override void OnPaint(PaintEventArgs e) {
            var g=e.Graphics;
            if(fraction<=0) {
                g.Clear(BackColor);
                using var line=new Pen(Hud.RGB(0x383738));
                g.DrawLine(line,0,Height/2,Width,Height/2);
                return;
            }
            int w=Height/2;
            Hud.Draw(g,"M_THERML",new Rectangle(0,0,w,Height));
            Hud.Draw(g,"M_THERMR",new Rectangle(Width-w,0,w,Height));
            for(int i=w;i<Width-w;i+=w)
                Hud.Draw(g,"M_THERMM",new Rectangle(i,0,Math.Min(w,Width-w-i),Height));
            Hud.Draw(g,"M_THERMO",new Rectangle(w+(int)((Width-3*w)*fraction),0,w,Height));
        }
    }
}
