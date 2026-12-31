using System;
using System.IO;
using System.Diagnostics;
using System.Drawing;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Collections.Generic;
using System.IO.Compression;
using System.Security.Cryptography;

partial class BiliSave : Form {
 TextBox url=new TextBox(),folder=new TextBox(),log=new TextBox();
 ComboBox quality=new ComboBox();
 Button go=new Button(),browse=new Button(),open=new Button();
 Label state=new Label();
 string bin=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"BiliSave","bin");
 bool busy;
 void Put(Control c,string title,int x,int y,int w,int h){
  c.Text=title; c.SetBounds(x,y,w,h);Controls.Add(c);
 }
 public BiliSave(){ Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
  Text="BiliSave 1.2.3   /   哔哩哔哩视频下载";Font=new Font("Microsoft YaHei UI",10);
  AutoScaleMode=AutoScaleMode.None;ClientSize=new Size(640,520);
  BackColor=Color.White;StartPosition=FormStartPosition.CenterScreen;
  FormBorderStyle=FormBorderStyle.FixedSingle; MaximizeBox=false;
  Label head=new Label();head.Font=new Font(Font.FontFamily,17,FontStyle.Bold);
  AddScan();Put(head,"BiliSave",24,15,132,38);
  Button edit=new Button(); Put(edit,"本地视频去水印",158,16,146,37);
  edit.Click+=async delegate{
   if(busy)return;
   using(var pick=new OpenFileDialog{Title="选择有权处理的本地视频",Filter="视频|*.mp4;*.mov;*.mkv;*.webm;*.avi;*.m4v;*.flv;*.ts"}){
    if(Directory.Exists(folder.Text))pick.InitialDirectory=folder.Text;
    if(pick.ShowDialog(this)!=DialogResult.OK)return;
    try{busy=true;go.Enabled=edit.Enabled=false;await Task.Run(delegate{Setup(true);});
     using(var win=new CleanVideo(bin,pick.FileName))win.ShowDialog(this);
     state.Text="就绪";
    }catch(Exception ex){MessageBox.Show(ex.GetBaseException().Message);}
    finally{busy=false;go.Enabled=edit.Enabled=true;}
   }
  };
  Put(new Label(),"仅下载你有权保存的视频  ·  无需登录",313,24,310,28);
  Put(new Label(),"视频链接或 BV 号",25,66,250,25);
  Put(url,"",26,93,586,29);
  Put(new Label(),"保存到",25,137,130,25);
  Put(folder,Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos),"BiliSave"),26,164,402,29);
  Put(browse,"浏览…",435,162,82,31);Put(open,"打开目录",524,162,88,31);
  quality.DropDownStyle=ComboBoxStyle.DropDownList;
  quality.Items.AddRange(new object[]{"最高可用画质","最高 1080p","最高 720p","最高 480p"});
  Put(quality,"",26,219,190,32);quality.SelectedIndex=0;
  Put(new Label(),"MP4  ·  当前分 P",235,222,150,26);
  Put(go,"开始下载",435,208,177,46);go.FlatStyle=FlatStyle.Flat;go.BackColor=Color.FromArgb(12,102,153);go.ForeColor=Color.White;
  Put(state,"首次使用会联网下载 yt-dlp 和 FFmpeg，约 220 MB。",25,274,590,28);
  log.Multiline=true;log.ScrollBars=ScrollBars.Vertical;log.ReadOnly=true;log.BackColor=Color.FromArgb(242,246,250);
  Put(log,"支持 www.bilibili.com/video/ 链接和 BV 号。多分 P 视频默认下载第 1 P。",26,305,586,135);
  browse.Click+=delegate{using(var d=new FolderBrowserDialog()){d.SelectedPath=folder.Text;if(d.ShowDialog()==DialogResult.OK)folder.Text=d.SelectedPath;}};
  open.Click+=delegate{try{Process.Start("explorer.exe",Quote(Directory.CreateDirectory(folder.Text).FullName));}catch(Exception e){MessageBox.Show(e.Message);}};
  go.Click+=async delegate{await Run();};AcceptButton=go;
  FormClosing+=delegate(object s,FormClosingEventArgs e){if(busy){e.Cancel=true;MessageBox.Show("正在处理，请等待任务结束。");}};
 }
 public static string Normalize(string input){
  Match m=Regex.Match(input.Trim(),@"^(?:https?://(?:(?:www|m)\.)?bilibili\.com/video/)?(BV[A-Za-z0-9]{10})/?(?:\?([^#\s]*))?(?:#\S*)?$");
  if(!m.Success)throw new Exception("请输入 BV 号或完整视频链接。短链接请先在浏览器打开，再复制地址。");
  Match p=Regex.Match(m.Groups[2].Value,@"(?:^|&)p=([1-9]\d{0,5})(?:&|$)");
  return "https://www.bilibili.com/video/"+m.Groups[1].Value+"/?p="+(p.Success?p.Groups[1].Value:"1");
 }
 static string Quote(string arg){return "\""+arg.Replace("\"","")+"\"";}
 void Line(string s){if(String.IsNullOrEmpty(s))return;BeginInvoke(new Action(delegate{log.AppendText(s+Environment.NewLine);}));}
 void Status(string s){BeginInvoke(new Action(delegate{state.Text=s;}));}
 void Fetch(string repo,string name,string dest){
  using(WebClient client=new WebClient()){
   client.Headers["User-Agent"]="BiliSave/1.2.3";
   string json=client.DownloadString("https://api.github.com/repos/yt-dlp/"+repo+(repo=="FFmpeg-Builds"?"/releases/tags/latest":"/releases/latest"));
   var data=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(json);
   foreach(Dictionary<string,object> asset in (System.Collections.IEnumerable)data["assets"]){
    if((string)asset["name"]!=name)continue;
    string link=(string)asset["browser_download_url"],digest=Convert.ToString(asset["digest"]);
    if(!link.StartsWith("https://github.com/yt-dlp/"+repo+"/releases/download/")||!Regex.IsMatch(digest,"^sha256:[0-9a-f]{64}$"))throw new Exception("无法验证组件来源或摘要。");
    int last=-1;
    client.DownloadProgressChanged+=delegate(object s,DownloadProgressChangedEventArgs e){if(e.ProgressPercentage!=last){last=e.ProgressPercentage;Status(name+"   "+last+"%");}};
    client.DownloadFileTaskAsync(new Uri(link),dest).GetAwaiter().GetResult();
    using(var sha=SHA256.Create())using(var file=File.OpenRead(dest)){
     if("sha256:"+BitConverter.ToString(sha.ComputeHash(file)).Replace("-","").ToLowerInvariant()!=digest)throw new Exception("文件校验失败，请重试。");
    }
    Line(name+"  SHA-256 校验通过");return;
   }
   throw new Exception("未找到组件 "+name);
  }
 }
 void Setup(bool editor=false){
  Directory.CreateDirectory(bin);
  string tmp=Directory.CreateDirectory(Path.Combine(bin,Guid.NewGuid().ToString("N"))).FullName;
  try{
   string exe=Path.Combine(bin,"yt-dlp.exe");
   if(!editor && !File.Exists(exe)){Status("正在获取 yt-dlp…");Fetch("yt-dlp","yt-dlp.exe",tmp+"\\dl");File.Move(tmp+"\\dl",exe);}
   if(!File.Exists(bin+"\\ffmpeg.exe")||!File.Exists(bin+"\\ffprobe.exe")){
    Status("正在获取 FFmpeg…");Fetch("FFmpeg-Builds","ffmpeg-master-latest-win64-gpl.zip",tmp+"\\ff.zip");
    using(var z=ZipFile.OpenRead(tmp+"\\ff.zip")){
     foreach(string n in new[]{"ffmpeg.exe","ffprobe.exe"}){
      foreach(var entry in z.Entries)if(entry.FullName.EndsWith("/bin/"+n)){entry.ExtractToFile(tmp+"\\"+n);File.Copy(tmp+"\\"+n,bin+"\\"+n,true);break;}
      if(!File.Exists(bin+"\\"+n))throw new Exception("组件不完整");
     }
    }
   }
  }finally{Directory.Delete(tmp,true);}
 }
 public static string Args(string u,int q){
  string lim=new[]{"","[height<=1080]","[height<=720]","[height<=480]"}[q];
  return "--ignore-config --no-playlist --no-overwrites --windows-filenames --newline --encoding utf-8 --socket-timeout 20 --retries 3 --merge-output-format mp4 --remux-video mp4 -f "+Quote("bv"+lim+"+ba/b"+lim)+" -o "+Quote("%(title).100B ["+u.Split('/')[4]+"] P"+u.Split('=')[1]+".%(ext)s")+" -- "+Quote(u);
 }
 public int Download(string path,string args){
  using(var p=new Process()){
   p.StartInfo=new ProcessStartInfo(bin+"\\yt-dlp.exe","--ffmpeg-location "+Quote(bin)+" "+args){WorkingDirectory=path,UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8};
   p.OutputDataReceived+=delegate(object s,DataReceivedEventArgs e){Line(e.Data);};
   p.ErrorDataReceived+=delegate(object s,DataReceivedEventArgs e){Line(e.Data);};
   p.Start();p.BeginOutputReadLine();p.BeginErrorReadLine();p.WaitForExit();return p.ExitCode;
  }
 }
 async Task Run(){
  try{
   string u=Normalize(url.Text),args=Args(u,quality.SelectedIndex);
   string path=Directory.CreateDirectory(folder.Text.Trim()).FullName;
   busy=true;go.Enabled=browse.Enabled=folder.Enabled=url.Enabled=quality.Enabled=false;
   log.Clear();Line(u);
   int result=await Task.Run(delegate{Setup();Status("正在下载并合并音视频…");return Download(path,args);});
   var files=Directory.GetFiles(path,"*["+u.Split('/')[4]+"] P"+u.Split('=')[1]+".mp4");
   bool found=files.Length>0;
   state.Text=result==0&&found?"已完成或文件已存在，点击「打开目录」查看。":"未确认下载完成，请查看下方日志。";
   if(result==0&&found&&autoScan.Checked){
    if(files.Length==1)await CheckVideo(files[0]);
    else state.Text="检查不完整：存在多个同编号文件，无法确定本次视频。";
   }
  }catch(Exception e){state.Text="操作失败";Line(e.GetBaseException().Message);}
  finally{busy=false;go.Enabled=browse.Enabled=folder.Enabled=url.Enabled=quality.Enabled=true;}
 }
 [STAThread] static void Main(){ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;Application.EnableVisualStyles();Application.Run(new BiliSave());}
}








