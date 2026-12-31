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

static class I {
 static readonly string Pref=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"BiliSave","language.txt");
 public static bool English=Read();
 static bool Read(){
  try{if(File.Exists(Pref))return File.ReadAllText(Pref).Trim()=="en";}catch{}
  return System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName!="zh";
 }
 public static string T(string zh,string en){return English?en:zh;}
 public static void Save(){Directory.CreateDirectory(Path.GetDirectoryName(Pref));File.WriteAllText(Pref,English?"en":"zh");}
}
partial class BiliSave : Form {
 Button language=new Button(),stop=new Button(),retry=new Button();
 Button edit=new Button();
 bool stopAfter;
 string[] lastFailed=new string[0];
 const int MaxLog=90000;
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
  LayoutUI();
 }
 void LayoutUI(){
  Text=I.T("BiliSave 1.3.0   /   哔哩哔哩视频下载","BiliSave 1.3.0   /   Bilibili downloader");Font=new Font("Microsoft YaHei UI",10);
  AutoScaleMode=AutoScaleMode.None;ClientSize=new Size(720,611);
  BackColor=Color.White;StartPosition=FormStartPosition.CenterScreen;
  FormBorderStyle=FormBorderStyle.FixedSingle; MaximizeBox=false;
  Label head=new Label();head.Font=new Font(Font.FontFamily,17,FontStyle.Bold);
  AddScan();Put(head,"BiliSave",24,15,132,38);
  Put(edit,I.T("本地视频去水印","Remove watermark"),296,16,198,36);
  edit.Click+=async delegate{
   if(busy)return;
   using(var pick=new OpenFileDialog{Title=I.T("选择有权处理的本地视频","Select a video you have permission to edit"),Filter=I.T("视频|*.mp4;*.mov;*.mkv;*.webm;*.avi;*.m4v;*.flv;*.ts","Videos|*.mp4;*.mov;*.mkv;*.webm;*.avi;*.m4v;*.flv;*.ts")}){
    if(Directory.Exists(folder.Text))pick.InitialDirectory=folder.Text;
    if(pick.ShowDialog(this)!=DialogResult.OK)return;
    try{busy=true;go.Enabled=edit.Enabled=false;await Task.Run(delegate{Setup(true);});
     using(var win=new CleanVideo(bin,pick.FileName))win.ShowDialog(this);
     state.Text=I.T("就绪","Ready");
    }catch(Exception ex){MessageBox.Show(ex.GetBaseException().Message);}
    finally{busy=false;go.Enabled=edit.Enabled=true;}
   }
  };
  Put(language,I.T("English","简体中文"),505,16,187,36);
  Put(new Label(),I.T("视频链接或 BV 号，每行一条","Video URLs or BV IDs, one per line"),26,65,490,25);
  Put(new Label(),I.T("MP4  ·  按顺序下载","MP4  ·  Sequential"),525,65,173,25);
  url.Multiline=true;url.AcceptsReturn=true;url.WordWrap=false;url.ScrollBars=ScrollBars.Both;url.MaxLength=200000;
  Put(url,"",26,92,666,99);
  Put(new Label(),I.T("保存到","Save to"),26,205,91,26);
  Put(folder,Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos),"BiliSave"),112,202,345,28);
  Put(browse,I.T("浏览…","Browse…"),465,199,98,33);Put(open,I.T("打开目录","Open folder"),570,199,122,33);
  quality.DropDownStyle=ComboBoxStyle.DropDownList;
  quality.Items.AddRange(new object[]{I.T("最高可用画质","Best available"),I.T("最高 1080p","Up to 1080p"),I.T("最高 720p","Up to 720p"),I.T("最高 480p","Up to 480p")});
  Put(quality,"",26,259,171,32);quality.SelectedIndex=0;
  Put(retry,I.T("重试失败项","Retry failed"),205,252,128,40);retry.Enabled=false;
  Put(stop,I.T("当前项后停止","Stop after this"),341,252,155,40);stop.Enabled=false;
  Put(go,I.T("开始下载","Download"),504,248,188,48);go.FlatStyle=FlatStyle.Flat;go.BackColor=Color.FromArgb(219,34,101);go.ForeColor=Color.White;
  Put(state,I.T("首次使用会下载 yt-dlp 和 FFmpeg，约 220 MB。","First run downloads yt-dlp and FFmpeg (about 220 MB)."),26,387,669,29);
  log.Multiline=true;log.ScrollBars=ScrollBars.Vertical;log.ReadOnly=true;log.BackColor=Color.FromArgb(242,246,250);
  Put(log,I.T("请仅保存有权下载的视频。默认下载第 1 P，指定分 P 可用 ?p=2。","Only save authorized videos. Part 1 is the default. Use ?p=2 for part 2."),26,416,666,171);
  stop.Click+=delegate{stopAfter=true;stop.Enabled=false;Line(I.T("当前项结束后停止。","Stopping after this item."));};
  retry.Click+=async delegate{if(!busy)await Run(lastFailed);};
  language.Click+=delegate{
   if(busy)return;
   var old=url.Text;var dest=folder.Text;var q=quality.SelectedIndex;var scan=autoScan.Checked;var output=log.Text;
   bool keep=hasLog;
   I.English=!I.English;
   try{I.Save();}catch(Exception e){MessageBox.Show(e.Message);}
   SuspendLayout();
   while(Controls.Count>0)Controls[0].Dispose();
   url=new TextBox();folder=new TextBox();log=new TextBox();quality=new ComboBox();state=new Label();
   browse=new Button();open=new Button();language=new Button();go=new Button();edit=new Button();stop=new Button();retry=new Button();autoScan=new CheckBox();
   LayoutUI();url.Text=old;folder.Text=dest;quality.SelectedIndex=q;autoScan.Checked=scan;
   if(keep){log.Text=output;state.Text=I.T("就绪","Ready");}
   retry.Enabled=lastFailed.Length>0;ResumeLayout(true);
  };
  browse.Click+=delegate{using(var d=new FolderBrowserDialog()){d.SelectedPath=folder.Text;if(d.ShowDialog()==DialogResult.OK)folder.Text=d.SelectedPath;}};
  open.Click+=delegate{try{Process.Start("explorer.exe",Quote(Directory.CreateDirectory(folder.Text).FullName));}catch(Exception e){MessageBox.Show(e.Message);}};
  go.Click+=async delegate{if(!busy)await Run(url.Lines);};
  FormClosing-=PreventClose;FormClosing+=PreventClose;
 }
 void PreventClose(object sender,FormClosingEventArgs args){
  if(busy){args.Cancel=true;MessageBox.Show(I.T("请等待当前任务结束。","Please wait for the current task."));}
 }
 public static string Normalize(string input){
  Match m=Regex.Match(input.Trim(),@"^(?:https?://(?:(?:www|m)\.)?bilibili\.com/video/)?(BV[A-Za-z0-9]{10})/?(?:\?([^#\s]*))?(?:#\S*)?$");
  if(!m.Success)throw new Exception(I.T("请输入 BV 号或完整视频链接。短链接请先在浏览器打开，再复制地址。","Enter a BV ID or full video URL. Open short links first."));
  Match p=Regex.Match(m.Groups[2].Value,@"(?:^|&)p=([1-9]\d{0,5})(?:&|$)");
  if(!p.Success && Regex.IsMatch(m.Groups[2].Value,@"(?:^|&)p="))throw new FormatException();
  return "https://www.bilibili.com/video/"+m.Groups[1].Value+"/?p="+(p.Success?p.Groups[1].Value:"1");
 }
 static string Quote(string arg){return "\""+arg.Replace("\"","")+"\"";}
 bool hasLog;
 void Line(string s){if(String.IsNullOrEmpty(s))return;BeginInvoke(new Action(delegate{hasLog=true;if(log.TextLength>MaxLog)log.Text=log.Text.Substring(log.TextLength-45000);log.AppendText(s+Environment.NewLine);}));}
 void Status(string s){BeginInvoke(new Action(delegate{state.Text=s;}));}
 void Fetch(string repo,string name,string dest){
  using(WebClient client=new WebClient()){
   client.Headers["User-Agent"]="BiliSave/1.3.0";
   string json=client.DownloadString("https://api.github.com/repos/yt-dlp/"+repo+(repo=="FFmpeg-Builds"?"/releases/tags/latest":"/releases/latest"));
   var data=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(json);
   foreach(Dictionary<string,object> asset in (System.Collections.IEnumerable)data["assets"]){
    if((string)asset["name"]!=name)continue;
    string link=(string)asset["browser_download_url"],digest=Convert.ToString(asset["digest"]);
    if(!link.StartsWith("https://github.com/yt-dlp/"+repo+"/releases/download/")||!Regex.IsMatch(digest,"^sha256:[0-9a-f]{64}$"))throw new Exception(I.T("无法验证组件来源或摘要。","Could not verify the component source or checksum."));
    int last=-1;
    client.DownloadProgressChanged+=delegate(object s,DownloadProgressChangedEventArgs e){if(e.ProgressPercentage!=last){last=e.ProgressPercentage;Status(name+"   "+last+"%");}};
    client.DownloadFileTaskAsync(new Uri(link),dest).GetAwaiter().GetResult();
    using(var sha=SHA256.Create())using(var file=File.OpenRead(dest)){
     if("sha256:"+BitConverter.ToString(sha.ComputeHash(file)).Replace("-","").ToLowerInvariant()!=digest)throw new Exception(I.T("文件校验失败，请重试。","Checksum mismatch. Please retry."));
    }
    Line(name+I.T("  SHA-256 校验通过","  SHA-256 verified"));return;
   }
   throw new Exception(I.T("未找到组件 ","Missing component: ")+name);
  }
 }
 void Setup(bool editor=false){
  Directory.CreateDirectory(bin);
  string tmp=Directory.CreateDirectory(Path.Combine(bin,Guid.NewGuid().ToString("N"))).FullName;
  try{
   string exe=Path.Combine(bin,"yt-dlp.exe");
   if(!editor && !File.Exists(exe)){Status(I.T("正在获取 yt-dlp…","Downloading yt-dlp…"));Fetch("yt-dlp","yt-dlp.exe",tmp+"\\dl");File.Move(tmp+"\\dl",exe);}
   if(!File.Exists(bin+"\\ffmpeg.exe")||!File.Exists(bin+"\\ffprobe.exe")){
    Status(I.T("正在获取 FFmpeg…","Downloading FFmpeg…"));Fetch("FFmpeg-Builds","ffmpeg-master-latest-win64-gpl.zip",tmp+"\\ff.zip");
    using(var z=ZipFile.OpenRead(tmp+"\\ff.zip")){
     foreach(string n in new[]{"ffmpeg.exe","ffprobe.exe"}){
      foreach(var entry in z.Entries)if(entry.FullName.EndsWith("/bin/"+n)){entry.ExtractToFile(tmp+"\\"+n);File.Copy(tmp+"\\"+n,bin+"\\"+n,true);break;}
      if(!File.Exists(bin+"\\"+n))throw new Exception(I.T("组件不完整","Missing component files"));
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
 public static List<string> QueueFor(string[] lines,out int duplicates,out List<int> invalid){
  var queue=new List<string>();var seen=new HashSet<string>(StringComparer.Ordinal);
  invalid=new List<int>();duplicates=0;
  for(int i=0;i<lines.Length;i++){
   if(string.IsNullOrWhiteSpace(lines[i]))continue;
   try{
    var normalized=Normalize(lines[i]);
    if(seen.Add(normalized))queue.Add(normalized);else duplicates++;
   }catch{invalid.Add(i+1);}
  }
  return queue;
 }
 async Task Run(string[] lines){
  int dup;List<int> invalid;
  var queue=QueueFor(lines,out dup,out invalid);
  log.Clear();hasLog=true;
  if(invalid.Count>0)Line(I.T("无效行，已跳过：","Skipped invalid lines: ")+string.Join(", ",invalid));
  if(queue.Count==0){state.Text=I.T("请每行填写一个 BV 号或完整视频链接。","Enter a full video URL or BV ID on each line.");return;}
  int q=quality.SelectedIndex,ok=0,index=0;bool scan=autoScan.Checked;
  var failed=new List<string>();stopAfter=false;busy=true;
  go.Enabled=browse.Enabled=folder.Enabled=url.Enabled=quality.Enabled=autoScan.Enabled=retry.Enabled=language.Enabled=edit.Enabled=false;
  stop.Enabled=true;
  try{
   string path=Directory.CreateDirectory(folder.Text.Trim()).FullName;
   state.Text=I.T("正在准备下载组件…","Preparing components…");
   await Task.Run(delegate{Setup();});
   foreach(string u in queue){
    if(stopAfter)break;
    string prefix="["+(++index)+"/"+queue.Count+"] ";
    state.Text=prefix+I.T("正在下载…","Downloading…");Line(prefix+u);
    try{
     int result=await Task.Run(delegate{return Download(path,Args(u,q));});
     string suffix="["+u.Split('/')[4]+"] P"+u.Split('=')[1]+".mp4";
     var files=Array.FindAll(Directory.GetFiles(path,"*"+suffix),f=>f.EndsWith(suffix,StringComparison.Ordinal)&&new FileInfo(f).Length>0);
     if(result!=0||files.Length==0)throw new Exception(I.T("下载未完成","Download incomplete"));
     ok++;Line(prefix+I.T("已保存或已存在：","Saved or already present: ")+Path.GetFileName(files[0]));
     if(scan){
      if(files.Length==1)await CheckVideo(files[0]);
      else Line(I.T("多个同编号文件，跳过查重。","Multiple matching files. Scan skipped."));
     }
    }catch(Exception e){failed.Add(u);Line(prefix+I.T("失败：","Failed: ")+e.GetBaseException().Message);}
   }
   if(index<queue.Count){
    if(object.ReferenceEquals(lines,lastFailed))failed.AddRange(queue.GetRange(index,queue.Count-index));
    else url.Lines=queue.GetRange(index,queue.Count-index).ToArray();
   }
   lastFailed=failed.ToArray();
   state.Text=string.Format(I.T("已完成 {0}   失败 {1}   重复 {2}   无效 {3}   待处理 {4}","Done {0}   Failed {1}   Duplicates {2}   Invalid {3}   Pending {4}"),ok,index-ok,dup,invalid.Count,queue.Count-index);
   Line(state.Text);
   foreach(string failedUrl in failed)Line(I.T("失败项  ","Failed  ")+failedUrl);
  }catch(Exception e){state.Text=I.T("准备失败，任务未完成","Setup failed. Queue incomplete.");Line(e.GetBaseException().Message);}
  finally{
   busy=false;stop.Enabled=false;retry.Enabled=lastFailed.Length>0;
   go.Enabled=browse.Enabled=folder.Enabled=url.Enabled=quality.Enabled=autoScan.Enabled=language.Enabled=edit.Enabled=true;
  }
 }
 [STAThread] static void Main(){ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;Application.EnableVisualStyles();Application.Run(new BiliSave());}
}











