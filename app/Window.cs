using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Diagnostics;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Reflection;
[assembly:AssemblyVersion("1.0.0.7")]
[assembly:AssemblyProduct("Eternal Space Saver")]
namespace Eternal {
    sealed partial class Window:Form {
        [STAThread] static void Main(){
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            if(!Environment.Is64BitProcess) return;
            using var mutex=new Mutex(true,@"Local\EternalSpaceSaverV1",out bool first);
            if(first) Application.Run(new Window());
        }
        static Color C(int hex)=>Color.FromArgb(255,(hex>>16)&255,(hex>>8)&255,hex&255);
        static readonly Color ink=C(0xf2f2ee),muted=C(0xc5c2b9),card=C(0x212329),bg=C(0x141416),
            edge=C(0x333336),accent=C(0xff6449),mint=C(0xffcf54);
        float scale;
        int S(int n)=>(int)Math.Round(n*scale);
        string T(string a,string b)=>ru?a:b;
        bool ru=CultureInfo.CurrentCulture.TwoLetterISOLanguageName=="ru" ||
            CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="ru",busy;
        int limit=1024;
        readonly ToolTip hints=new ToolTip();
        bool remove;
        string root;
        Engine engine;
        CancellationTokenSource stop;
        Label path,caption,tag,tex,texNote,intro,introNote,status,detail,subtitle;
        Meter now,after,gain;
        ActionButton browse,lang,mid,low,video,apply,verify,restore;
        ProgressRail bar;
        readonly System.Windows.Forms.Timer retry=new System.Windows.Forms.Timer{Interval=5000};
        Font F(int size,bool bold=false)=> new Font("Segoe UI",S(size),bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
        U Put<U>(U el,int x,int y,int w,int h) where U:Control {
            el.SetBounds(S(x),S(y),S(w),S(h));
            Controls.Add(el);el.BringToFront();
            return el;
        }
        Label L(int x,int y,int w,int h,int size,Color color,bool bold=false,bool panel=false){
            var l=new Label{AutoSize=false,AutoEllipsis=true,ForeColor=color,BackColor=panel?card:bg,
                Font=F(size,bold),TextAlign=ContentAlignment.MiddleLeft,UseMnemonic=false};
            return Put(l,x,y,w,h);
        }
        ActionButton B(int x,int y,int w,int h,Action click){
            var b=new ActionButton{Zoom=scale,FlatStyle=FlatStyle.Flat,Font=F(14,true),ForeColor=ink,BackColor=edge,Cursor=Cursors.Hand};
            b.FlatAppearance.BorderSize=0;
            b.Click+=(s,e)=>click();
            return Put(b,x,y,w,h);
        }
        void Box(int x,int y,int w,int h,Color color) {
            Put(new Panel{BackColor=color},x,y,w,h);
        }
        void SelectLimit(int n){limit=limit==n?0:n;RefreshPlan();}
        public Window(){
            Text="Eternal Space Saver   /   DOOM Eternal";
            Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            AutoScaleMode=AutoScaleMode.None;
            using(var g=CreateGraphics()) {
                var screen=Screen.FromControl(this).WorkingArea;
                scale=Math.Min(g.DpiX/96f,Math.Min((screen.Width-24)/792f,(screen.Height-56)/620f));
            }
            StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.FixedSingle;
            MaximizeBox=false;BackColor=bg;ClientSize=new Size(S(792),S(620));
            Box(0,0,792,76,Color.Black);
            Put(new PictureBox{Image=Hud.Resource("logo"),BackColor=Color.Black,SizeMode=PictureBoxSizeMode.Zoom},12,2,65,70);
            var title=L(78,9,500,35,25,ink,true);
            title.Text="ETERNAL SPACE SAVER";title.BackColor=Color.Black;
            subtitle=L(79,43,499,22,13,muted);subtitle.BackColor=Color.Black;
            GitHubLink.Add(B,hints,"https://github.com/MAXiMusPipe/Eternal-Space-Saver",()=>ru,Warn);
            lang=B(683,19,85,38,()=>{ru=!ru;RefreshPlan();});lang.Symbol="🌐";
            path=L(24,82,594,36,14,muted);
            browse=B(630,83,138,34,Choose);
            Box(22,126,748,100,Color.Black);
            now=Put(new Meter(scale,"📦"),24,128,247,96);
            after=Put(new Meter(scale,"🗜️"),272,128,247,96);
            gain=Put(new Meter(scale,"💾"),520,128,248,96);
            caption=L(24,234,161,25,12,mint,true);
            Box(172,247,245,1,edge);
            tag=L(423,234,345,25,13,muted);tag.TextAlign=ContentAlignment.MiddleRight;
            var stripe=Color.FromArgb(232,47,35);
            Box(11,282,3,63,stripe);
            Box(11,390,3,45,stripe);
            Box(11,469,3,44,stripe);
            tex=L(24,277,411,30,19,ink,true);
            texNote=L(24,308,411,43,14,muted);
            mid=B(518,267,122,94,()=>SelectLimit(2048));mid.Pixels=2048;
            low=B(646,267,122,94,()=>SelectLimit(1024));low.Pixels=1024;
            Box(24,374,744,1,edge);
            intro=L(24,384,460,29,19,ink,true);
            introNote=L(24,414,487,24,14,muted);
            video=B(646,392,122,40,()=>{remove=!remove;RefreshPlan();});
            Box(24,453,744,1,edge);
            status=L(24,465,744,26,15,ink,true);
            detail=L(24,492,744,23,13,muted);
            bar=Put(new ProgressRail{BackColor=bg},24,519,744,20);
            verify=B(24,550,157,46,()=>Run(true));verify.Symbol="✅";
            restore=B(190,550,244,46,Restore);
            apply=B(474,550,294,46,()=>{if(busy)stop.Cancel();else Run(false);});
            apply.Primary=true;
            retry.Tick+=(s,e)=>{
                if(busy || root==null)return;
                try {if(!Steam.Pending(root)) RefreshPlan();}
                catch(IOException) { /* Steam may be writing its manifest. Retry next tick. */ }
                catch(UnauthorizedAccessException) {retry.Stop();RefreshPlan();}
            };
            Disposed+=(s,e)=>{retry.Dispose();hints.Dispose();};
            FormClosing+=(s,e)=>{if(busy){stop.Cancel();e.Cancel=true;}};
            Shown+=(s,e)=>{
                try{root=Steam.Find().FirstOrDefault();} catch(Exception ex){Warn(ex.Message);}
                RefreshPlan();
            };
        }
        void Warn(string m)=>MessageBox.Show(this,m,Text,MessageBoxButtons.OK,MessageBoxIcon.Warning);
        bool Confirm(string m)=> MessageBox.Show(this,m,Text,MessageBoxButtons.YesNo,MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button2)==DialogResult.Yes;
        void Choose(){
            using var dialog=new OpenFileDialog{Title=T("Выбери DOOMEternalx64vk.exe","Select DOOMEternalx64vk.exe"),
                Filter="DOOM Eternal|DOOMEternalx64vk.exe",FileName="DOOMEternalx64vk.exe"};
            if(dialog.ShowDialog(this)!=DialogResult.OK)return;
            root=Path.GetDirectoryName(dialog.FileName);remove=false;RefreshPlan();
        }
        void Restore(){
            if(Process.GetProcessesByName("EternalOptimizer").Length!=0) {
                Warn(T("Сначала закрой предыдущую версию Eternal Optimizer.","Close the older Eternal Optimizer app first."));
                return;
            }
            if(!Confirm(T("Steam проверит всю игру и может заново скачать десятки гигабайт. Оптимизация текстур и другие моды могут быть отменены. Продолжить?",
                "Steam will check the entire game and may download tens of GB. This can revert optimized textures and other mods. Continue?"))) return;
            try {
                if(Process.GetProcessesByName("DOOMEternalx64vk").Length!=0 || Process.GetProcessesByName("idTechLauncher").Length!=0)
                    throw new IOException(T("Закрой игру и лаунчер.","Close the game and launcher."));
                Process.Start(new ProcessStartInfo("steam://validate/782330"){UseShellExecute=true});
                apply.Enabled=verify.Enabled=restore.Enabled=false;retry.Start();
                status.Text=T("Проверка запрошена. Дождись завершения загрузок в Steam.","Verification requested. Wait for Steam to finish downloading.");
            }catch(Exception ex){Warn(ex.Message);}
        }
        string Bytes(long n)=>n==0?"0 "+T("МиБ","Mb"):n<1073741824?
            (n/1048576d).ToString("0.0")+T(" МиБ"," Mb"):(n/1073741824d).ToString("0.00")+T(" ГБ"," GB");
        void Active(ActionButton b,bool selected){
            b.Selected=selected;b.Invalidate();
        }
        void RefreshPlan(){
            retry.Stop();engine=null;bar.Fraction=0;status.ForeColor=ink;
            lang.Text=ru?"EN":"RU";
            lang.AccessibleName="🌐 "+lang.Text;
            subtitle.Text=T("Уменьши размер DOOM Eternal на диске","Free up disk space in DOOM Eternal") + "    /    STEAM    •    1.0 BETA";
            browse.Text=T("Найти игру","Find game");
            path.Text=root??T("Не нашёл DOOM Eternal в библиотеках Steam.","Couldn't find DOOM Eternal in your Steam libraries.");
            now.Title=T("ИГРА СЕЙЧАС","GAME SIZE");
            after.Title=T("ПОСЛЕ ИЗМЕНЕНИЙ","AFTER CHANGES");
            gain.Title=T("ОСВОБОДИТСЯ","YOU’LL SAVE");
            foreach(var meter in new[]{now,after,gain}) {
                meter.AccessibleName=meter.Title+" "+meter.Symbol;
                meter.Invalidate();
            }
            caption.Text=T("ЧТО ИЗМЕНИТЬ","OPTIONS");tag.Text="Steam   /   Build "+Steam.Build;
            tex.Text=T("Сжатие текстур","Texture compression");
            texNote.Text=limit==0
                ? T("Детализация текстур останется прежней.\nРазмер файлов не изменится.",
                    "Texture detail stays the same.\nFiles keep their current size.")
                : T($"Детализация текстур — до {limit} пикселей.\n",
                    $"Textures up to {limit} pixels on the longest side.\n") +
                    (limit==1024
                        ? T("Больше места, но вблизи детали могут размыться.",
                            "Saves the most space. Fine details may look softer.")
                        : T("Больше мелких деталей, но и места нужно больше.",
                            "Keeps more fine detail and uses more disk space."));
            intro.Text=T("Заставка при запуске","Startup video");
            introNote.Text=T("Можно пропустить логотипы перед главным меню.","Skip the logos before the main menu.");
            mid.Text="2048 px";low.Text="1024 px";
            Active(mid,limit==2048);Active(low,limit==1024);
            verify.Hint=T("Без изменения файлов","Read-only file check");
            verify.AccessibleDescription=T("Сверяет контрольные суммы файлов. Ничего не меняет и не скачивает.","Checks file hashes without changing or downloading anything.");
            hints.SetToolTip(verify,verify.AccessibleDescription);
            foreach(var option in new[]{mid,low,video})
                hints.SetToolTip(option,T("Нажми ещё раз, чтобы отменить выбор.","Click again to deselect."));
            verify.Text=T("Проверить","Verify");verify.AccessibleName=verify.Text+" ✅";restore.Text=T("Восстановить через Steam","Restore via Steam");
            apply.Text=T("Оптимизировать","Optimize");
            apply.BackColor=edge;
            now.Text=after.Text=gain.Text="—";
            Active(video,false);video.Text="—";
            video.Enabled=verify.Enabled=apply.Enabled=false;
            restore.Enabled=root!=null && Steam.LooksLikeGame(root);
            status.Text=T("Нажми «Найти игру» и выбери DOOMEternalx64vk.exe.","Click Find game and choose DOOMEternalx64vk.exe.");
            detail.Text=T("В Steam открой свойства игры и найди раздел «Установленные файлы».","In Steam, open the game’s properties and look under Installed Files.");
            if(root==null)return;
            try {
                if(Steam.Pending(root)) {
                    restore.Enabled=false;apply.Text=T("Ждём Steam","Waiting for Steam");
                    status.ForeColor=mint;
                    status.Text=T("Steam ещё не закончил работу с файлами игры.","Steam is still working on the game files.");
                    detail.Text=T("Проверь загрузки в Steam. Когда игра будет готова, расчёт обновится сам.",
                        "Check your Steam downloads. The estimate will refresh when the game is ready.");
                    retry.Start();
                    return;
                }
                engine=Engine.Scan(root,limit,remove);
                now.Text=Bytes(engine.Total);after.Text=Bytes(engine.Total-engine.Savings);gain.Text=Bytes(engine.Savings);
                long previous=engine.Jobs.Sum(j=>j.Spec.OriginalSize-j.Size);
                if(previous>0)tag.Text=T("На текстурах уже сэкономлено ","Textures already saved ")+Bytes(previous);
                video.Enabled=engine.IntroSize>0;
                video.Text=video.Enabled?T("Убрать","Remove"):T("Убрана","Removed");
                Active(video,remove && video.Enabled);
                if(video.Enabled)introNote.Text=remove?T("Игра пропустит логотипы. Сюжетные ролики останутся.","Skip the logos and keep the story videos."):
                    T("Пропустить логотипы и освободить ","Skip the logos before the menu to save ")+Bytes(engine.IntroSize)+".";
                else introNote.Text=T("Игра запускается без ролика с логотипами.","The startup video is gone. Story videos are unchanged.");
                verify.Enabled=limit!=0||video.Enabled;
                apply.Enabled=engine.Savings>0;
                apply.BackColor=apply.Enabled?accent:edge;
                if(!apply.Enabled)apply.Text=T("Нет изменений","No changes");
                int n=engine.Jobs.Count(j=>j.Plan!=null);
                status.Text=n>0?T($"Для работы понадобится до {Bytes(engine.Need+67108864)} свободного места.",
                    $"You’ll need up to {Bytes(engine.Need+67108864)} of free space while the app runs."):
                    apply.Enabled?T("Уберём только заставку. Текстуры останутся как есть.","Only the startup video will be removed."):
                    T("С этими настройками менять нечего.","Nothing to change with these settings.");
                detail.Text=limit==2048 && engine.Jobs.Any(j=>j.Current==1024)?
                    T("Для возврата с 1024 на 2048 сначала восстанови оригиналы в Steam.","To go from 1024 to 2048, restore the originals in Steam first."):
                    T("Копий на диске не будет. Вернуть исходные файлы можно через Steam.","No backups are kept. Steam can download the originals again.");
                if(!apply.Enabled && previous>0 && limit==1024) {
                    status.ForeColor=mint;
                    status.Text=T("Текстуры уже уменьшены до 1024. Повторно запускать не нужно.","Textures are already at 1024. You’re all set.");
                    detail.Text=T("Хочешь убедиться, что файлы в порядке? Нажми «Проверить». Игра не изменится.","Click Verify to check your files without changing the game.");
                }
            }catch(Exception ex){
                status.ForeColor=accent;status.Text=T("Эта версия игры или её файлы отличаются от проверенных.","The game version or files differ from the supported release.");
                detail.Text=ex.Message;
            }
        }
        async void Run(bool audit) {
            if(busy||engine==null)return;
            if(!audit && Process.GetProcessesByName("EternalOptimizer").Length!=0) {
                Warn(T("Сначала закрой предыдущую версию Eternal Optimizer.","Close the older Eternal Optimizer app first."));
                return;
            }
            if(!audit && !Confirm(T("Закрой игру и лаунчер. Не запускай игру до завершения.\n\n","Close the game and launcher. Keep the game closed until completion.\n\n")+
              (engine.Jobs.Any(j=>j.Plan!=null)?T($"Лимит {limit} пикс. Удаление уровней текстур может ухудшить изображение или вызвать сбои.\n",
                  $"{limit} px limit. Removing texture levels may reduce quality or cause crashes.\n"):"")+
              (remove&&engine.IntroSize>0?T("Будет удалён Boot_Sequence.bk2.\n","Boot_Sequence.bk2 will be removed.\n"):"")+
              T("Без резервных копий. Восстановление через Steam потребует загрузки файлов. Продолжить?",
                "No backups. Steam recovery requires downloading files. Continue?"))) return;
            busy=true;stop=new CancellationTokenSource();
            foreach(var b in Controls.OfType<Button>()) b.Enabled=b==apply;
            apply.Text=T("Остановить","Stop");apply.BackColor=accent;bar.Fraction=0;
            status.Text=audit?T("Проверка файлов…","Verifying files…"):T("Обработка…","Optimizing…");
            var sw=Stopwatch.StartNew();
            long last=-200,work=Math.Max(1,engine.Work(audit));
            string result=null;
            var update=new Progress<Tuple<string,long>>((p)=>{
                if(!busy)return;
                double frac=Math.Min(1,(double)p.Item2/work);
                bar.Fraction=frac;
                string eta=frac>.001 && sw.Elapsed.TotalSeconds>1?
                    T("   •   осталось ~","   •   ETA ~")+TimeSpan.FromSeconds(sw.Elapsed.TotalSeconds*(1-frac)/frac).ToString(@"hh\:mm\:ss"):"";
                status.Text=(audit?T("Проверка","Verifying"):T("Обработка","Optimizing"))+$"   {frac:P0}"+eta;
                detail.Text=p.Item1+(audit?T("   •   Только чтение","   •   Read only"):T("   •   При остановке готовые файлы сохранятся.","   •   Stopping keeps completed files."));
            });
            try {
                await Task.Run(()=>engine.Run(audit,(s,n)=>{
                    if(sw.ElapsedMilliseconds-last<150)return;
                    last=sw.ElapsedMilliseconds;
                    ((IProgress<Tuple<string,long>>)update).Report(Tuple.Create(s,n));
                },stop.Token));
                result=audit?T("Всё в порядке. Проверенные файлы совпадают с эталоном.","All checked files match the expected versions."):
                    T("Готово. Освобождено ","Done. Freed ")+Bytes(engine.Savings);
            } catch(OperationCanceledException) {
                result=T("Остановлено. Готовые файлы сохранены.","Stopped. Completed files kept.");
            } catch(Exception ex) {
                Warn(T("Обработка остановлена. Готовые файлы сохранены. Проверь версию игры, место и состояние Steam.\n\n",
                    "Stopped. Completed files kept. Check the game version, disk space and Steam status.\n\n")+ex.Message);
            } finally {
                busy=false;stop.Dispose();
                foreach(var b in Controls.OfType<Button>())b.Enabled=true;
                RefreshPlan();
                if(result!=null){status.Text=result;status.ForeColor=mint;detail.Text=audit?
                    T("Проверка ничего не меняет в игре.","Verification leaves your game unchanged."):
                    T("Можно закрыть программу и запустить DOOM Eternal.","You can close the app and start DOOM Eternal.");}
            }
        }
    }
}
