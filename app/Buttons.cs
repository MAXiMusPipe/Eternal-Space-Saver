using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
namespace Eternal {
    internal static class GitHubLink {
        internal static void Add(Func<int,int,int,int,Action,ActionButton> button,ToolTip hints,
                                 string url,Func<bool> russian,Action<string> warn) {
            var link=button(588,19,85,38,()=>{
                try {
                    using var browser=Process.Start(new ProcessStartInfo(url){UseShellExecute=true});
                } catch(Exception ex) when(ex is Win32Exception || ex is InvalidOperationException) {
                    warn((russian()?"Не удалось открыть браузер. Открой ссылку вручную.":
                        "Could not open the browser. Open this link manually.")+Environment.NewLine+url);
                }
            });
            link.Text="GitHub";
            hints.SetToolTip(link,url);
        }
    }

    internal sealed class ActionButton:Button {
        public bool Selected,Primary;
        public int Pixels=-1;
        public string Symbol="",Hint="";
        public float Zoom=1;
        bool over,pressed;
        public ActionButton(){DoubleBuffered=true;}
        protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);over=true;Invalidate();}
        protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);over=pressed=false;Invalidate();}
        protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);pressed=true;Invalidate();}
        protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);pressed=false;Invalidate();}
        protected override void OnPaint(PaintEventArgs e) {
            var g=e.Graphics;
            int S(int v)=>(int)Math.Round(v*Zoom);
            bool lit=Enabled&&(over||(Focused&&ShowFocusCues));
            Color gold=Hud.RGB(0xffce61);
            Color fg=!Enabled?Hud.RGB(0xa29e99):Selected?gold:Hud.RGB(0xf4f0e7);
            var b=ClientRectangle;
            g.Clear(Hud.RGB(0x171719));
            if(Pixels>=0){
                using var grad=new LinearGradientBrush(b,Selected?Hud.RGB(0x594226):Hud.RGB(lit?0x424349:0x303034),
                    Selected?Hud.RGB(0x281e14):Hud.RGB(0x1c1c1f),90);
                g.FillRectangle(grad,b);
            }else if(Primary&&Enabled) {
                using var red=new LinearGradientBrush(b,Hud.RGB(lit?0xe64026:0xc42a19),Hud.RGB(0x800e0c),90);
                g.FillRectangle(red,b);
            }else if(Enabled) Hud.Panel(g,b);
            else g.Clear(Hud.RGB(0x252528));
            using var border=new Pen(Selected?gold:lit?Hud.RGB(0xd3c3a7):Hud.RGB(Enabled?0x514f4a:0x353537));
            g.DrawRectangle(border,0,0,Width-1,Height-1);
            if(Selected){
                using var brush=new SolidBrush(gold);
                g.FillRectangle(brush,0,Height-S(3),Width,S(3));
            }
            int x=0,w=Width,move=pressed?S(1):0;
            if(Pixels>0) {
                Hud.Portrait(g,Pixels,new Point(Width/2,S(35)+move),Zoom);
            }
            int mainHeight=Hint==""?Height:S(27);
            if(Symbol!=""){
                int dim=S(19),gap=S(6);
                int group=TextRenderer.MeasureText(Text,Font).Width+dim+gap;
                int left=(Width-group)/2;
                bool before=Symbol=="🌐";
                Hud.Icon(g,Symbol,before?left:Width-left-dim,(mainHeight-dim)/2+move,dim);
                if(before)x+=dim+gap;
                w-=dim+gap;
            }
            if(Primary&&Enabled&&!pressed) {
                int skull=S(24);
                int left=(Width-TextRenderer.MeasureText(Text,Font).Width-skull-S(8))/2;
                Hud.Draw(g,"M_SKULL1",new Rectangle(left,(Height-skull)/2,skull,skull));
                x+=skull+S(8); w-=x;
            }
            var bounds=Pixels>0?new Rectangle(0,S(65)+move,w,S(25)):
                new Rectangle(x+move,move,w,mainHeight-S(1));
            const TextFormatFlags style=TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine;
            if(Hint!=""){
                using var small=new Font(Font.FontFamily,11*Zoom,FontStyle.Regular,GraphicsUnit.Pixel);
                TextRenderer.DrawText(g,Hint,small,new Rectangle(move,S(23)+move,Width,S(19)),
                    Enabled?Hud.RGB(0xdad5ca):fg,style|TextFormatFlags.NoPadding);
            }
            var shadow=bounds;shadow.Offset(0,S(1));
            TextRenderer.DrawText(g,Text,Font,shadow,Color.Black,style);
            TextRenderer.DrawText(g,Text,Font,bounds,fg,style);
        }
    }
}
