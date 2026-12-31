using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Globalization;
class CleanVideo:Form{
 PictureBox view=new PictureBox();
 Label info=new Label();
 NumericUpDown seconds=new NumericUpDown();
 Button frame=new Button(),compare=new Button(),save=new Button();
 string bin,input;
 Rectangle area;
 Point start;
 bool dragging,busy,clean;
 Bitmap original;
 public CleanVideo(string dir,string path){ Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
  bin=dir;input=path;Text=I.T("固定水印修复   /   ","Watermark removal   /   ")+Path.GetFileName(path);
  Font=new Font("Microsoft YaHei UI",10);AutoScaleMode=AutoScaleMode.None;
  StartPosition=FormStartPosition.CenterParent;BackColor=Color.White;
  ClientSize=new Size(Math.Min(960,Screen.PrimaryScreen.WorkingArea.Width-50),Math.Min(670,Screen.PrimaryScreen.WorkingArea.Height-75));
  MinimumSize=new Size(720,430);
  var top=new FlowLayoutPanel{Dock=DockStyle.Top,Height=52,Padding=new Padding(8,8,0,0)};
  var low=new Panel{Dock=DockStyle.Bottom,Height=60};
  seconds.Maximum=86400;seconds.DecimalPlaces=1;seconds.Increment=0.5M;seconds.Width=85;
  top.Controls.Add(new Label{Text=I.T("时间（秒）","Time (s)"),AutoSize=true,Padding=new Padding(0,4,0,0)});
  top.Controls.Add(seconds);
  foreach(var b in new[]{frame,compare,save}){b.Width=122;b.Height=32;top.Controls.Add(b);}
  frame.Text=I.T("加载此帧","Load frame");compare.Text=I.T("预览修复","Preview");save.Text=I.T("导出 MP4","Export MP4");save.BackColor=Color.FromArgb(13,105,152);save.ForeColor=Color.White;save.FlatStyle=FlatStyle.Flat;
  info.Dock=DockStyle.Fill;info.Padding=new Padding(12,7,8,0);low.Controls.Add(info);
  view.Dock=DockStyle.Fill;view.BackColor=Color.FromArgb(24,30,38);view.SizeMode=PictureBoxSizeMode.Zoom;view.Cursor=Cursors.Cross;
  Controls.Add(view);Controls.Add(top);Controls.Add(low);
  Shown+=async delegate{await Render(false);};
  frame.Click+=async delegate{await Render(false);};
  compare.Click+=async delegate{if(clean){ShowOriginal();Hint();}else await Render(true);};
  save.Click+=async delegate{await Export();};
  view.MouseDown+=delegate(object s,MouseEventArgs e){
   if(busy||original==null||e.Button!=MouseButtons.Left||!BoundsOfImage().Contains(e.Location))return;
   ShowOriginal();start=Map(e.Location);area=Rectangle.Empty;dragging=view.Capture=true;view.Invalidate();Hint();
  };
  view.MouseMove+=delegate(object s,MouseEventArgs e){
   if(!dragging)return;Point p=Map(e.Location);
   area=new Rectangle(Math.Min(start.X,p.X),Math.Min(start.Y,p.Y),Math.Abs(start.X-p.X),Math.Abs(start.Y-p.Y));view.Invalidate();
  };
  view.MouseUp+=delegate{dragging=view.Capture=false;Hint();};
  view.Paint+=delegate(object s,PaintEventArgs e){
   if(original==null||area.IsEmpty||clean)return;
   Rectangle r=BoundsOfImage();float x=(float)r.Width/original.Width,y=(float)r.Height/original.Height;
   using(var pen=new Pen(Color.Cyan,2))e.Graphics.DrawRectangle(pen,r.X+area.X*x,r.Y+area.Y*y,area.Width*x,area.Height*y);
  };
  FormClosing+=delegate(object s,FormClosingEventArgs e){if(busy){e.Cancel=true;info.Text=I.T("处理尚未完成，请稍候。","Processing. Please wait.");}};
  FormClosed+=delegate{ShowOriginal();if(original!=null)original.Dispose();};
 }
 public static Rectangle Fit(Size v,Size a){
  double k=Math.Min((double)v.Width/a.Width,(double)v.Height/a.Height);
  int w=(int)(a.Width*k),h=(int)(a.Height*k);
  return new Rectangle((v.Width-w)/2,(v.Height-h)/2,w,h);
 }
 Rectangle BoundsOfImage(){return Fit(view.ClientSize,original.Size);}
 Point Map(Point p){
  Rectangle r=BoundsOfImage();
  return new Point(Math.Max(0,Math.Min(original.Width,(p.X-r.X)*original.Width/r.Width)),Math.Max(0,Math.Min(original.Height,(p.Y-r.Y)*original.Height/r.Height)));
 }
 void Hint(){
  frame.Enabled=seconds.Enabled=!busy;compare.Enabled=save.Enabled=!busy&&area.Width>=6&&area.Height>=6;
  compare.Text=clean?I.T("查看原图","Original"):I.T("预览修复","Preview");
  info.Text=clean?I.T("修复预览。点击「查看原图」对比，或直接拖动重新框选。","Preview. Click Original to compare or drag to select another area."):
   (save.Enabled?I.T("已选 ","Selected ")+area.Width+" × "+area.Height+I.T(" 像素。导出时会处理整段视频的同一位置。"," px. The same area will be processed throughout the video."):I.T("在画面上拖动框选固定水印，每边多留几像素。可输入秒数后点击「加载此帧」。","Drag over a fixed watermark with a small margin. Enter a time and click Load frame to check another frame."));
 }
 void Lock(string text){busy=true;Hint();info.Text=text;}
 void ShowOriginal(){
  var old=view.Image;view.Image=original;if(old!=null&&old!=original)old.Dispose();clean=false;view.Invalidate();
 }
 public static string Filter(Rectangle a){
  return "format=yuv444p,pad=iw+8:ih+8:4:4,fillborders=left=4:right=4:top=4:bottom=4:mode=smear,delogo=x="+(a.X+4)+":y="+(a.Y+4)+":w="+a.Width+":h="+a.Height+",crop=iw-8:ih-8:4:4";
 }
 static string Q(string s){return "\""+s+"\"";}
 void Execute(string args){
  var psi=new ProcessStartInfo(Path.Combine(bin,"ffmpeg.exe"),"-nostdin -hide_banner -loglevel error -n "+args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardError=true,StandardErrorEncoding=System.Text.Encoding.UTF8};
  using(var p=Process.Start(psi)){string err=p.StandardError.ReadToEnd();p.WaitForExit();if(p.ExitCode!=0)throw new Exception(err.Length>700?err.Substring(0,700):err);}
 }
 async Task Render(bool fix){
  string tmp=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")+".png");
  string t=seconds.Value.ToString(CultureInfo.InvariantCulture);
  Lock(I.T("正在加载画面…","Loading frame…"));
  try{
   string args="-ss "+t+" -i "+Q(input)+" -map 0:V:0 -frames:v 1 "+(fix?"-vf "+Q(Filter(area)):"")+" -update 1 "+Q(tmp);
   await Task.Run(delegate{Execute(args);});
   if(!File.Exists(tmp))throw new Exception(I.T("此时间没有画面，请选择更早的时间。","No frame at that time. Try an earlier time."));
   Bitmap img;using(var f=new Bitmap(tmp))img=new Bitmap(f);
   ShowOriginal();
   if(!fix){if(original!=null){if(original.Size!=img.Size)area=Rectangle.Empty;original.Dispose();}original=img;}
   clean=fix;view.Image=img;
  }catch(Exception ex){MessageBox.Show(this,ex.Message,I.T("无法加载画面","Frame unavailable"));}
  finally{busy=false;Hint();if(File.Exists(tmp))File.Delete(tmp);}
 }
 public string ExportArgs(string tmp){    return "-i "+Q(input)+" -map 0:V:0 -map 0:a:0? -vf "+Q(Filter(area)+",pad=ceil(iw/2)*2:ceil(ih/2)*2,format=yuv420p")+" -c:v libx264 -preset veryfast -crf 17 -c:a aac -b:a 192k -movflags +faststart "+Q(tmp);}
 async Task Export(){
  using(var dlg=new SaveFileDialog{Filter=I.T("MP4 视频|*.mp4","MP4 video|*.mp4"),InitialDirectory=Path.GetDirectoryName(input),FileName=Path.GetFileNameWithoutExtension(input)+I.T("_去水印.mp4","_clean.mp4"),OverwritePrompt=false}){
   if(dlg.ShowDialog(this)!=DialogResult.OK)return;
   string dst=dlg.FileName;
   if(File.Exists(dst)){MessageBox.Show(I.T("为保护已有文件，请使用新的文件名。","Please choose a new filename. Existing files will be preserved."));return;}
   string tmp=Path.Combine(Path.GetDirectoryName(dst),Guid.NewGuid().ToString("N")+".mp4");
   Lock(I.T("正在编码整段视频，请等待完成。原文件将保留。","Encoding video. The original file will be kept."));
   try{
    string args=ExportArgs(tmp);
    await Task.Run(delegate{Execute(args);});
    if(!File.Exists(tmp)||new FileInfo(tmp).Length==0)throw new Exception(I.T("没有生成有效的输出文件。","No valid output file was created."));
    File.Move(tmp,dst);
    if(MessageBox.Show(this,I.T("已保存到 ","Saved to ")+dst+I.T("\n打开所在文件夹？","\nOpen the containing folder?"),I.T("导出完成","Export completed"),MessageBoxButtons.YesNo)==DialogResult.Yes)Process.Start("explorer.exe","/select,"+Q(dst));
   }catch(Exception ex){MessageBox.Show(this,ex.Message,I.T("导出失败","Export failed"));}
   finally{busy=false;Hint();if(File.Exists(tmp))File.Delete(tmp);}
  }
 }
}



