using System;
using System.IO;
using System.Net;
using System.Text;
using System.Diagnostics;
using System.Linq;
using System.Globalization;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using System.Drawing;
using System.Xml;
using System.Threading.Tasks;
static class Scan {
 public static string Output(string exe,string args){
  using(var p=Process.Start(new ProcessStartInfo(exe,args){UseShellExecute=false,RedirectStandardOutput=true,CreateNoWindow=true})){
   var text=p.StandardOutput.ReadToEndAsync();
   if(!p.WaitForExit(45000)){p.Kill();throw new Exception(I.T("抽帧超时","Frame extraction timed out"));}
   if(p.ExitCode!=0)throw new Exception(I.T("无法读取本地视频，请检查 FFmpeg 或文件格式。","Cannot read video. Check FFmpeg and the file format."));
   return text.Result.Trim();
  }
 }
 public static List<byte[]> Frames(string bin,string path){
  string source=" \""+path+"\"";
  double duration=double.Parse(Output(Path.Combine(bin,"ffprobe.exe"),"-v error -show_entries format=duration -of csv=p=0"+source),CultureInfo.InvariantCulture);
  if(!(duration>0)||double.IsInfinity(duration))throw new Exception(I.T("无法读取视频时长","Cannot read duration"));
  var result=new List<byte[]>();
  var tmp=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"))).FullName;
  try{
   foreach(double f in new[]{0.0,0.04,0.12,0.2,0.31,0.4,0.5,0.59,0.69,0.78,0.88,0.96}){
    var name=Path.Combine(tmp,"frame.jpg");
    Output(Path.Combine(bin,"ffmpeg.exe"),"-v error -nostdin -ss "+(duration*f).ToString("F3",CultureInfo.InvariantCulture)+" -i"+source+" -map 0:V:0 -frames:v 1 -vf scale=800:800:force_original_aspect_ratio=decrease -q:v 3 -update 1 -y \""+name+"\"");
    if(!File.Exists(name))continue;
    var bytes=File.ReadAllBytes(name);File.Delete(name);
    if(bytes.Length>0&&!result.Any(b=>b.SequenceEqual(bytes)))result.Add(bytes);
   }
  }finally{Directory.Delete(tmp,true);}
  if(result.Count==0)throw new Exception(I.T("未能抽取画面","No frames extracted"));
  return result;
 }
 public static string Candidate(string url){
  Uri u;
  if(!Uri.TryCreate(url,UriKind.Absolute,out u)||u.Scheme!="https"||!(u.Host=="tiktok.com"||u.Host.EndsWith(".tiktok.com",StringComparison.OrdinalIgnoreCase)))return null;
  var m=Regex.Match(u.AbsolutePath,@"^/(?:@[\w.-]+/video/|v/|embed/v2/)(\d{8,24})(?:\.html)?/?$");
  return m.Success?"https://"+u.Host+u.AbsolutePath.TrimEnd('/'):null;
 }
 public static string Title(string path){
  string t=Regex.Replace(Path.GetFileNameWithoutExtension(path),@"\s*\[BV\w{10}\]\s*P\d+$","").Trim();
  t=Regex.Replace(t,@"[^\p{L}\p{N}\s]+"," ").Trim();
  if(t.Length<2||Regex.IsMatch(t,@"^(?:BV\w{10}|IMG\s*\d+|\d+)$"))throw new Exception(I.T("文件名缺少可搜索的标题","No searchable title in the filename"));
  return t.Substring(0,Math.Min(t.Length,70));
 }
 static byte[] Get(string url,bool image){
  for(int i=0;i<4;i++){
   var u=new Uri(url);
   if(u.Scheme!="https"||!u.IsDefaultPort||!Regex.IsMatch(u.Host,image?@"(^|\.)(tiktokcdn(?:-us|-eu)?\.com|tiktokcdn-us\.com|tiktok\.com|tiktokv\.com|byteimg\.com|ibytedtos\.com|muscdn\.com|ttwstatic\.com|tiktokcdn-eu\.com|tiktokcdn\.us)$":@"^(www\.bing\.com|html\.duckduckgo\.com|www\.tiktok\.com)$"))throw new Exception(I.T("来源不支持 ","Unsupported host: ")+u.Host);
   var r=(HttpWebRequest)WebRequest.Create(u);
   if(image){r.Referer="https://www.tiktok.com/";r.Accept="image/jpeg,image/png,image/webp,image/*;q=0.8";}r.Timeout=9000;r.ReadWriteTimeout=9000;r.AllowAutoRedirect=false;r.UserAgent="BiliSave/1.2 (Windows; public video search)";
   r.AutomaticDecompression=DecompressionMethods.GZip|DecompressionMethods.Deflate;
   using(var res=(HttpWebResponse)r.GetResponse()){
    if((int)res.StatusCode>=300){url=new Uri(u,res.Headers["Location"]).AbsoluteUri;continue;}
    using(var stream=res.GetResponseStream())using(var b=new MemoryStream()){
     byte[] buf=new byte[16384];int n;
     while((n=stream.Read(buf,0,buf.Length))>0){b.Write(buf,0,n);if(b.Length>6000000)throw new Exception(I.T("响应过大","Response too large"));}
     return b.ToArray();
    }
   }
  }
  throw new Exception(I.T("重定向过多","Too many redirects"));
 }
 public static List<string> Parse(string html,bool rss){
  var links=new List<string>();
  if(rss){
   var xml=new XmlDocument{XmlResolver=null};
   using(var reader=XmlReader.Create(new StringReader(html),new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null}))xml.Load(reader);
   if(xml.SelectSingleNode("/rss/channel")==null)throw new Exception();
   foreach(XmlNode l in xml.SelectNodes("/rss/channel/item/link"))links.Add(l.InnerText);
  }else{
   if(!html.Contains("result__a")&&!html.Contains("no-results"))throw new Exception();
   foreach(Match m in Regex.Matches(html,@"href\s*=\s*[""']([^""']+)[""']",RegexOptions.IgnoreCase)){
    string s=WebUtility.HtmlDecode(m.Groups[1].Value);
    var enc=Regex.Match(s,@"[?&]uddg=([^&]+)");
    links.Add(enc.Success?WebUtility.UrlDecode(enc.Groups[1].Value):s);
   }
  }
  return links.Select(Candidate).Where(x=>x!=null).Distinct().ToList();
 }
 public static ulong Hash(byte[] bytes,bool flip){
  using(var ms=new MemoryStream(bytes))using(var img=Image.FromStream(ms))using(var b=new Bitmap(img,9,8)){
   if(flip)b.RotateFlip(RotateFlipType.RotateNoneFlipX);
   ulong h=0;
   for(int y=0;y<8;y++)for(int x=0;x<8;x++)h=(h<<1)|(b.GetPixel(x,y).GetBrightness()>b.GetPixel(x+1,y).GetBrightness()?1UL:0UL);
   return h;
  }
 }
 static int Bits(ulong n){int count=0;while(n!=0){n&=n-1;count++;}return count;}
 public static int Distance(ulong[] frames,ulong thumb){
  if(Bits(thumb)<6||Bits(thumb)>58)return 65;
  return frames.Where(x=>Bits(x)>=6&&Bits(x)<=58).Select(x=>Bits(x^thumb)).DefaultIfEmpty(65).Min();
 }
 static string Why(Exception e){
  var w=e as WebException;
  if(w==null)return e.Message.Split('\n')[0].Trim();
  var res=w.Response as HttpWebResponse;
  if(res==null)return w.Status.ToString();
  string status="HTTP "+(int)res.StatusCode+" "+res.ResponseUri.Host;
  res.Close();return status;
 }
 public static string Meta(string html){
  foreach(Match tag in Regex.Matches(html,@"<meta\b[^>]{1,12000}>",RegexOptions.IgnoreCase)){
   if(!Regex.IsMatch(tag.Value,@"(?:name|property)\s*=\s*['""](?:og:image(?::secure_url)?|twitter:image(?::src)?)['""]",RegexOptions.IgnoreCase))continue;
   Match m=Regex.Match(tag.Value,@"\bcontent\s*=\s*(['""])(.*?)\1",RegexOptions.IgnoreCase);
   if(m.Success)return WebUtility.HtmlDecode(m.Groups[2].Value);
  }
  throw new Exception(I.T("没有公开封面标签","No public thumbnail tag"));
 }
 static string Embed(string link){
  string json=Encoding.UTF8.GetString(Get("https://www.tiktok.com/oembed?url="+Uri.EscapeDataString(link),false)).TrimStart('\uFEFF',' ','\r','\n');
  if(!json.StartsWith("{"))throw new Exception(I.T("未返回 JSON","Expected JSON"));
  var data=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(json);
  object value;
  if(!data.TryGetValue("thumbnail_url",out value)||string.IsNullOrWhiteSpace(value as string))throw new Exception(I.T("缺少 thumbnail_url","Missing thumbnail_url"));
  return WebUtility.HtmlDecode((string)value);
 }
 static byte[] Tool(string bin,string link,string dir){
  if(!Regex.IsMatch(link,@"^https://www\.tiktok\.com/@[\w.-]+/video/\d{8,24}$"))throw new Exception(I.T("非标准视频链接","Nonstandard video link"));
  var exe=Path.Combine(bin,"yt-dlp.exe");
  var info=new ProcessStartInfo(exe,"--ignore-config --no-playlist --no-progress --no-warnings --socket-timeout 8 --retries 0 --extractor-retries 0 --encoding utf-8 --skip-download --write-thumbnail --convert-thumbnails jpg --ffmpeg-location \""+bin+"\" -o \"cover.%(ext)s\" -- \""+link+"\""){WorkingDirectory=dir,UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,StandardErrorEncoding=Encoding.UTF8};
  using(var p=Process.Start(info)){
   p.BeginOutputReadLine();var er=p.StandardError.ReadToEndAsync();
   if(!p.WaitForExit(35000)){p.Kill();p.WaitForExit();throw new Exception(I.T("封面请求超时","Thumbnail request timed out"));}
   string name=Path.Combine(dir,"cover.jpg");
   if(File.Exists(name))return File.ReadAllBytes(name);
   string reason=Regex.Replace(er.Result,@"https?://\S+","[URL]").Trim().Split('\n')[0];
   if(reason.Length==0)reason=I.T("未提供可用缩略图","No thumbnail available");
   throw new Exception(reason.Substring(0,Math.Min(150,reason.Length)));
  }
 }
 static ulong Decode(string bin,string dir,byte[] bytes){
  if(bytes.Length<32||bytes[0]==60)throw new Exception(I.T("非图片响应","Not an image"));
  try{return Hash(bytes,false);}catch{}
  string fmt;
  if(Encoding.ASCII.GetString(bytes,8,4)=="WEBP")fmt="webp_pipe";
  else if(Encoding.ASCII.GetString(bytes,4,4)=="ftyp")fmt="mov";
  else if(bytes[0]==255)fmt="jpeg_pipe";
  else if(bytes[0]==137)fmt="png_pipe";
  else throw new Exception(I.T("无法识别的封面格式","Unknown thumbnail format"));
  string src=Path.Combine(dir,"in.bin"),dst=Path.Combine(dir,"out.png");
  File.WriteAllBytes(src,bytes);
  try{
   Output(Path.Combine(bin,"ffmpeg.exe"),"-v error -nostdin -protocol_whitelist file -f "+fmt+" -i \""+src+"\" -frames:v 1 -vf scale=320:320 -update 1 -y \""+dst+"\"");
   return Hash(File.ReadAllBytes(dst),false);
  }catch{throw new Exception(I.T("解码失败 ","Decode error: ")+fmt);}
 }
 static int Compare(string bin,string link,ulong[] frames,out string via){
  var errors=new List<string>();
  var dir=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"))).FullName;
  try{
   foreach(var mode in new[]{"oEmbed",I.T("页面标签","Page metadata"),"yt-dlp"}){
    string stage=mode;
    try{
     byte[] bytes;
     if(mode=="yt-dlp")bytes=Tool(bin,link,dir);
     else{
      string src=mode=="oEmbed"?Embed(link):Meta(Encoding.UTF8.GetString(Get(link,false)));
      stage+=I.T(" 图片 "," image ")+new Uri(src).Host;
      bytes=Get(src,true);
     }
     stage=mode+I.T(" 解码"," decode");
     int d=Distance(frames,Decode(bin,dir,bytes));
     if(d>64)throw new Exception(I.T("画面特征不足","Insufficient visual features"));
     via=mode;return d;
    }catch(Exception e){errors.Add(stage+" "+Why(e));}
   }
   throw new Exception(string.Join(" | ",errors));
  }finally{try{Directory.Delete(dir,true);}catch(IOException){}}
 }
 public static List<string> Previous(string file){
  string prefix=Path.GetFileNameWithoutExtension(file)+".TikTok-";
  var files=Directory.EnumerateFiles(Path.GetDirectoryName(Path.GetFullPath(file)),"*.txt").Where(p=>Path.GetFileName(p).StartsWith(prefix,StringComparison.OrdinalIgnoreCase)&&new FileInfo(p).Length<200000).OrderByDescending(p=>p).Take(4);
  var links=new List<string>();
  foreach(var f in files)foreach(Match m in Regex.Matches(File.ReadAllText(f),@"https://www\.tiktok\.com/@[\w.-]+/video/\d{8,24}\b"))links.Add(m.Value);
  return links.Distinct().Take(10).ToList();
 }
 public static string Search(string bin,string file,Action<string> progress){
  string title=Title(file);
  progress(I.T("正在搜索 TikTok 公开页面…","Searching public TikTok pages…"));
  var links=new HashSet<string>();var notes=new List<string>();int sources=0;
  var prior=new List<string>();try{prior=Previous(file);links.UnionWith(prior);notes.Add(I.T("历史候选 ","Previous candidates: ")+prior.Count+I.T(" 条"," total"));}catch{notes.Add(I.T("旧报告读取失败","Could not read previous report"));}
  string[] urls={"https://www.bing.com/search?format=rss&q=","https://html.duckduckgo.com/html/?q="};
  for(int i=0;i<2;i++){
   string source=i==0?"Bing":"DuckDuckGo";
   try{
    var html=Encoding.UTF8.GetString(Get(urls[i]+Uri.EscapeDataString("site:tiktok.com "+title),false));
    var list=Parse(html,i==0);sources++;links.UnionWith(list);notes.Add(source+I.T("  视频链接 ","  Video links: ")+list.Count);
   }catch(Exception e){notes.Add(source+I.T("  搜索不可用 ","  Search unavailable: ")+Why(e));}
  }
  int checkedN=0,hits=0;
  if(links.Count>0){
   progress(I.T("正在本地抽帧…","Extracting frames locally…"));
   ulong[] frames=new ulong[0];
   try{frames=Frames(bin,file).SelectMany(b=>new[]{Hash(b,false),Hash(b,true)}).ToArray();}
   catch(Exception e){notes.Add(I.T("抽帧失败 ","Frame extraction failed: ")+Why(e));}
   int index=0;
   foreach(string link in prior.Concat(links).Distinct().Take(10)){
    progress(I.T("正在比对封面 ","Comparing cover ")+(++index)+" / "+Math.Min(links.Count,10));
    try{
     if(frames.Length==0)throw new Exception(I.T("本地抽帧失败","Local frame extraction failed"));
     if(frames.All(x=>Bits(x)<6||Bits(x)>58))throw new Exception(I.T("本地画面特征不足","Insufficient detail in local frames"));
     string via;int d=Compare(bin,link,frames,out via);
     if(d>64)throw new Exception();
     checkedN++;if(d<=8)hits++;
     notes.Add((d<=8?I.T("疑似相似","Possible match"):I.T("未达到阈值","Below threshold"))+I.T("  指纹差异 ","  Hash distance: ")+d+"/64  "+via+"  "+link);
    }catch(Exception e){notes.Add(I.T("未能比对  ","Could not compare: ")+link+"\r\n    "+Why(e));}
   }
  }
  string status=hits>0?I.T("发现疑似相似封面 ","Possible cover matches: ")+hits+I.T(" 条"," total"):sources==0?I.T("检查失败，公开搜索不可用","Check failed. Public search unavailable"):links.Count==0?I.T("未搜到候选，无法判断","No candidates found. Inconclusive"):checkedN==0?I.T("找到候选，封面比对失败","Could not compare any covers"):I.T("已比对的封面未见明显相似","No similar covers among those compared");
  if(sources<2||checkedN<links.Count)status+=I.T("（检查不完整）"," (incomplete)");
  return status+I.T("\r\n搜索标题  ","\r\nSearch title: ")+title+I.T("\r\n候选 ","\r\nCandidates: ")+links.Count+I.T(" 条，成功比对 ",", compared: ")+checkedN+I.T(" 条\r\n","\r\n")+string.Join("\r\n",notes)+
   I.T("\r\n结果仅供初筛。标题改写、封面不同或搜索未收录都会漏检。相似封面不能证明整段视频重复。","\r\nScreening only. Changed titles, different covers and unindexed videos can be missed. Similar covers do not establish duplication.");
 }
}
partial class BiliSave {
 CheckBox autoScan=new CheckBox();
 void AddScan(){
  autoScan.Checked=true;
  Put(autoScan,I.T("下载后自动查 TikTok","Check TikTok after download"),26,318,338,34);
  var local=new Button();Put(local,I.T("检查本地视频","Check local video"),504,318,188,34);
  Put(new Label(),I.T("仅向公开搜索引擎提交标题，不上传视频或截图。","Search engines receive titles only. Video and frames stay on this PC."),27,355,665,25);
  local.Click+=async delegate{
   if(busy)return;
   using(var d=new OpenFileDialog{Filter=I.T("视频|*.mp4;*.mov;*.mkv;*.webm;*.avi;*.m4v;*.flv;*.ts","Videos|*.mp4;*.mov;*.mkv;*.webm;*.avi;*.m4v;*.flv;*.ts")}){
    if(Directory.Exists(folder.Text))d.InitialDirectory=folder.Text;
    if(d.ShowDialog(this)!=DialogResult.OK)return;
    try{busy=true;go.Enabled=false;log.Clear();await Task.Run(delegate{Setup();});await CheckVideo(d.FileName);}
    catch(Exception ex){state.Text=I.T("检查不完整","Check incomplete");Line(ex.GetBaseException().Message);}
    finally{busy=false;go.Enabled=true;}
   }
  };
 }
 async Task CheckVideo(string file){
  string report;
  try{report=await Task.Run(delegate{return Scan.Search(bin,file,Status);});}
  catch(Exception e){report=I.T("检查不完整\r\n","Check incomplete\r\n")+e.GetBaseException().Message;}
  state.Text=report.Split('\r')[0];Line(report);
  try{
   var dest=Path.ChangeExtension(file,"TikTok-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".txt");
   using(var w=new StreamWriter(new FileStream(dest,FileMode.CreateNew,FileAccess.Write),Encoding.UTF8))w.WriteLine(report);
   Line(dest);
  }catch(Exception e){Line(I.T("报告保存失败：","Could not save report: ")+e.Message);}
 }
}


