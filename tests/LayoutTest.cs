using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Globalization;
using System.Linq;
namespace Eternal {
    // Render the app's own controls off screen. No Steam or game directory is opened.
    sealed partial class Window {
        internal void Sample(bool russian,int px,string filename) {
            ru=russian; limit=px;root=null;
            RefreshPlan();
            path.Text=@"D:\SteamLibrary\steamapps\common\DOOMEternal";
            const long afterTextures=63684206435L+16435564L;
            long saved=Profile.Read().Sum(p=>p.OriginalSize-p.ReducedSize);
            now.Text=Bytes(afterTextures+saved);
            after.Text=Bytes(afterTextures);
            gain.Text=Bytes(saved);
            video.Text=T("Убрать","Remove");
            video.Enabled=verify.Enabled=restore.Enabled=apply.Enabled=true;
            introNote.Text=T("Пропустить логотипы и освободить 15,7 МиБ.","Skip the logos before the menu to save 15.7 Mb.");
            status.Text=T("Для работы понадобится до 6,44 ГБ свободного места.","You’ll need up to 6.44 GB of free space while the app runs.");
            detail.Text=T("Копий на диске не будет. Вернуть исходные файлы можно через Steam.","No backups are kept. Steam can download the originals again.");
            using var bmp=new Bitmap(ClientSize.Width,ClientSize.Height);
            using var g=Graphics.FromImage(bmp);
            g.Clear(BackColor);
            foreach(var c in Controls.Cast<Control>().Reverse().ToArray()){
                if(c.Width==0 || c.Height==0)continue;
                using var tile=new Bitmap(c.Width,c.Height);
                c.DrawToBitmap(tile,new Rectangle(0,0,c.Width,c.Height));
                g.DrawImageUnscaled(tile,c.Left,c.Top);
            }
            bmp.Save(filename,ImageFormat.Png);
        }
    }
    static class LayoutTest {
        [STAThread] static int Main(){
            try{
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                foreach(bool ru in new[]{true,false}) {
                    CultureInfo.CurrentCulture=new CultureInfo(ru?"ru-RU":"en-US");
                    using var w=new Window();
                    w.Sample(ru,1024,ru?"dist/ru.png":"dist/en.png");
                }
                return 0;
            }catch(Exception ex){Console.WriteLine(ex);return 1;}
        }
    }
}
