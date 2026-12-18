using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("DaveMap · 潜水员戴夫地图安装器")]
[assembly: AssemblyProduct("DaveMap IL2CPP")]
[assembly: AssemblyVersion("1.4.3.1")]
[assembly: AssemblyFileVersion("1.4.3.1")]
[assembly: AssemblyCopyright("DaveMap IL2CPP contributors · MIT")]

namespace DaveMapSetup
{
    static class Program
    {
        [STAThread] static void Main()
        {
            System.Net.ServicePointManager.SecurityProtocol = System.Net.SecurityProtocolType.Tls12;
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new Window());
        }
    }

    sealed class Sonar : Panel
    {
        public Sonar() { DoubleBuffered = true; }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.ScaleTransform(Width / 628f, Height / 128f);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using(var bg = new LinearGradientBrush(new Rectangle(0,0,630,130), Color.FromArgb(6,28,49), Color.FromArgb(7,66,80), 5f))
                g.FillRectangle(bg,0,0,630,130);
            using(var grid = new Pen(Color.FromArgb(54,91,208,212),1))
            using(var aqua = new SolidBrush(Color.FromArgb(99,239,209)))
            using(var gold = new SolidBrush(Color.FromArgb(255,194,88)))
            using(var edge = new Pen(aqua,2))
            {
                int cx=521, cy=68;
                for(int r=25;r<175;r+=24) g.DrawEllipse(grid,cx-r,cy-r,2*r,2*r);
                g.DrawLine(grid,340,cy,630,cy);
                g.DrawLine(grid,cx,0,cx,128);
                g.TranslateTransform(cx,cy);
                for(int a=0;a<60;a++){g.DrawLine(a%5==0?edge:grid,0,-49,0,a%5==0?-43:-46);g.RotateTransform(6);}
                g.RotateTransform(29);
                g.FillPolygon(aqua,new[]{new Point(0,-24),new Point(14,16),new Point(0,9),new Point(-14,16)});
                g.RotateTransform(-29);
                g.FillEllipse(gold,-72,15,7,7);
                g.FillEllipse(aqua,52,-36,5,5);
                g.FillEllipse(aqua,-39,-53,5,5);
                g.TranslateTransform(-cx,-cy);
                using(var brand = new Font("Segoe UI",12,FontStyle.Bold,GraphicsUnit.Pixel))
                using(var h = new Font("Microsoft YaHei UI",25,FontStyle.Bold,GraphicsUnit.Pixel))
                using(var small = new Font("Segoe UI",13,GraphicsUnit.Pixel))
                using(var fog = new SolidBrush(Color.FromArgb(200,227,237)))
                {
                    g.DrawString("DAVEMAP    /    IL2CPP",brand,aqua,30,19);
                    g.DrawString("潜水员戴夫 · 地图与变速",h,Brushes.White,28,44);
                    g.DrawString("Windows x64      /      v1.0.6.2132      /      MOD 1.4.3.1",small,fog,30,91);
                }
            }
        }
    }

    public sealed class Window : Form
    {
        static readonly Color Ink=Color.FromArgb(15,40,60), Teal=Color.FromArgb(0,110,104), Muted=Color.FromArgb(69,94,112);
        readonly Button browse, install, remove;
        readonly Label state;
        readonly TextBox path;
        bool busy;
        string folder;
        public Window()
        {
            Text="DaveMap  ·  安装与管理";
            Icon=Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location);
            Font=new Font("Microsoft YaHei UI",9.75f);
            BackColor=Color.White;
            AutoScaleDimensions=new SizeF(96,96);
            AutoScaleMode=AutoScaleMode.Dpi;
            StartPosition=FormStartPosition.CenterScreen;
            FormBorderStyle=FormBorderStyle.FixedSingle;
            MaximizeBox=false;
            ClientSize=new Size(628,466);
            Controls.Add(new Sonar{Bounds=new Rectangle(0,0,628,128)});
            LabelAt("游戏安装目录",30,151,565,26,Ink,true);
            var box=new Panel{Bounds=new Rectangle(32,184,455,40),BackColor=Color.FromArgb(241,246,249)};
            Controls.Add(box);
            path=new TextBox{Bounds=new Rectangle(10,10,435,22),ReadOnly=true,BorderStyle=BorderStyle.None,BackColor=box.BackColor,ForeColor=Ink,TabStop=false};
            box.Controls.Add(path);
            browse=ButtonAt("选择游戏",498,184,98,40,false);
            state=LabelAt("",30,233,563,47,Muted,false);
            Controls.Add(new Panel{Bounds=new Rectangle(32,283,564,1),BackColor=Color.FromArgb(220,231,236)});
            LabelAt("M   展开地图       滚轮   缩放       按住中键   拖动       F6   变速",30,299,570,27,Ink,true);
            LabelAt("首次安装可能从 BepInEx 官方站下载约 33 MB。首次启动游戏时生成接口文件，请耐心等待。卸载插件会保留前置组件和个人设置。",30,333,565,54,Muted,false);
            remove=ButtonAt("卸载插件",32,399,124,42,false);
            install=ButtonAt("安装插件",405,399,191,42,true);
            install.EnabledChanged+=(s,e)=>install.BackColor=install.Enabled?Teal:Color.FromArgb(226,236,240);
            install.Enabled=remove.Enabled=false;
            browse.Click+=(s,e)=>SelectGame();
            install.Click+=async(s,e)=>await Run(false);
            remove.Click+=async(s,e)=>await Run(true);
            FormClosing+=(s,e)=>{ if(busy) e.Cancel=true; };
            path.Text="选择游戏文件夹中的 DaveTheDiver.exe";
            Status("请选择游戏主程序，安装器会自动检查版本。",Muted);
            Shown+=(s,e)=> {
                foreach(var p in Candidates()) {
                    if(!String.IsNullOrEmpty(p) && File.Exists(Path.Combine(p,"DaveTheDiver.exe"))) {
                        Inspect(p); break;
                    }
                }
            };
        }

        static string[] Candidates()
        {
            string steam="";
            try { steam=(string)Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath",""); } catch {}
            return new [] {AppDomain.CurrentDomain.BaseDirectory, String.IsNullOrEmpty(steam) ? "" :
                Path.Combine(steam.Replace('/','\\'),@"steamapps\common\Dave the Diver")};
        }
        Label LabelAt(string text,int x,int y,int w,int h, Color c,bool bold)
        {
            var l=new Label{Text=text, UseMnemonic=false, Bounds=new Rectangle(x,y,w,h),ForeColor=c,
                Font=new Font(Font, bold?FontStyle.Bold:FontStyle.Regular)};
            Controls.Add(l);return l;
        }
        Button ButtonAt(string text,int x,int y,int w,int h,bool primary)
        {
            var b=new Button{Text=text,FlatStyle=FlatStyle.Flat,Bounds=new Rectangle(x,y,w,h),
                ForeColor=primary?Color.White:Ink, BackColor=primary?Teal:Color.FromArgb(230,239,242),
                Cursor=Cursors.Hand,Font=new Font(Font,FontStyle.Bold)};
            b.FlatAppearance.BorderSize=0;
            Controls.Add(b);return b;
        }
        void Status(string msg,Color c){state.Text=msg;state.ForeColor=c;}
        void SelectGame()
        {
            using(var dlg=new OpenFileDialog{Filter="潜水员戴夫 (DaveTheDiver.exe)|DaveTheDiver.exe",Title="选择 DaveTheDiver.exe",RestoreDirectory=true}) {
                if(dlg.ShowDialog(this)==DialogResult.OK) Inspect(Path.GetDirectoryName(dlg.FileName));
            }
        }
        void Inspect(string location)
        {
            folder=location;
            path.Text=folder;
            path.SelectionStart=path.Text.Length;
            path.ScrollToCaret();
            install.Enabled=false;
            remove.Enabled=Engine.CanRemove(folder);
            try {
                string info=Engine.Check(folder);
                Status(info,Teal);
                bool current = Engine.IsCurrent(folder);
                install.Text=current?"已安装当前版本":(remove.Enabled?"备份并更新插件":"安装地图插件");
                install.Enabled=!current;
            } catch(Exception ex){ Status(ex.Message,Color.Firebrick); }
        }
        async Task Run(bool deleting)
        {
            if(busy || String.IsNullOrEmpty(folder))return;
            if(deleting && MessageBox.Show(this,"卸载地图与变速插件？将保留游戏存档、插件设置和 BepInEx。","卸载确认",
                MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes) return;
            busy=true; browse.Enabled=install.Enabled=remove.Enabled=false;
            UseWaitCursor=true;
            string result;bool ok=false;
            try {
                await Task.Run(delegate {
                    if(deleting) Engine.Uninstall(folder);
                    else Engine.Install(folder,AppDomain.CurrentDomain.BaseDirectory,
                        line=>BeginInvoke(new Action(()=>Status(line,Muted))));
                });
                result=deleting?"已卸载地图插件，设置和前置组件已保留。":"安装完成。进入潜水区域后按 M 展开地图。";
                ok=true;
            } catch(Exception ex){ result=ex.Message; }
            finally{ UseWaitCursor=false; busy=false; browse.Enabled=true; Inspect(folder); }
            Status(result,ok?Teal:Color.Firebrick);
            if(!ok) MessageBox.Show(this,result,"未完成操作",MessageBoxButtons.OK,MessageBoxIcon.Warning);
        }
    }
}
