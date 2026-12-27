using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Net.NetworkInformation;
using System.Text;
using System.Threading;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using System.Drawing;

[assembly: AssemblyTitle("Багровая луна II")]
[assembly: AssemblyProduct("BloodMoon II")]
[assembly: AssemblyVersion("2.0.0.0")]
[assembly: AssemblyFileVersion("3.0.0.4")]
[assembly: AssemblyInformationalVersion("3.0.0-pvpve.4")]

class ActionReply {
    public double life=2;
    public string json;
}
class Peer {
    public int lastAction;
    public readonly List<ActionReply> replies=new List<ActionReply>(4);
    public bool remote;
    public TcpClient socket;
    public NetworkStream stream;
    public Fighter player;
    public volatile bool closed;
    public int busy,payloadBytes;
    public string notice="";
    public string sentLayout;
    public bool Send(string msg){
        if(closed || Interlocked.Exchange(ref busy,1)!=0)return false;
        try{
            byte[] raw=Encoding.UTF8.GetBytes(msg);
            payloadBytes=raw.Length;
            int n=raw.Length,offset=n<126?2:n<65536?4:10;
            byte[] buf=new byte[offset+n];
            buf[0]=129;buf[1]=(byte)(offset==2?n:126);
            if(offset==10){buf[1]=127;Buffer.BlockCopy(BitConverter.GetBytes(IPAddress.HostToNetworkOrder(n)),0,buf,6,4);}
            if(offset==4){buf[2]=(byte)(n>>8);buf[3]=(byte)n;}
            Buffer.BlockCopy(raw,0,buf,offset,n);
            stream.BeginWrite(buf,0,buf.Length,ar=>{try{stream.EndWrite(ar);}catch{Close();}finally{Interlocked.Exchange(ref busy,0);}},null);
            return true;
        }catch{Close();return false;}
    }
    public void Close(){closed=true;try{socket.Close();}catch{}}
    int Read(){int b=stream.ReadByte();if(b<0)throw new EndOfStreamException();return b;}
    public void Listen(){
        socket.ReceiveTimeout=8000; // Client sends a heartbeat every two seconds.
        JavaScriptSerializer json=new JavaScriptSerializer(){MaxJsonLength=512,RecursionLimit=3};
        int count=0;var sw=Stopwatch.StartNew();
        while(!closed){
            int op=Read(),len=Read();
            if(op!=129 || (len&128)==0)break;
            len&=127;if(len==127)break;if(len==126)len=Read()*256+Read();
            if(len>512)break;
            if(sw.ElapsedMilliseconds>1000){count=0;sw.Restart();}
            if(++count>120)break;
            byte[] mask=new byte[4];for(int i=0;i<4;i++)mask[i]=(byte)Read();
            byte[] buf=new byte[len];for(int i=0;i<len;i++)buf[i]=(byte)(Read()^mask[i%4]);
            var cmd=json.Deserialize<Command>(Encoding.UTF8.GetString(buf));
            if(cmd!=null) lock(Server.game) Server.game.Input(this,cmd);
        }
    }
}
class Command {
    public int kit{get;set;} public int amount{get;set;}
    public int viewX{get;set;} public int viewY{get;set;}
    public Command(){choice=-1;rule=-1;}
    public string op{get;set;} public string name{get;set;} public int hero{get;set;}
    public double x{get;set;} public double y{get;set;} public int choice{get;set;}
    public int level{get;set;} public int time{get;set;}
    public int round{get;set;} public int seq{get;set;}
    public int slot{get;set;} public int version{get;set;} public int drop{get;set;}
    public int offer{get;set;} public int rule{get;set;}
}
class Server {
    public static Game game=new Game();
    static Dictionary<string,byte[]> files=new Dictionary<string,byte[]>();
    static int open,port;
    static int externalRequests,externalSockets;
    static volatile string lastRemote="Ожидание подключения";
    static string localUrl;
    static bool pinned;
    public static bool DeveloperMode {get; private set;}
    static string Status(){
        int clients=0;
        lock(game)foreach(var p in game.peers)if(p.remote&&!p.closed)clients++;
        return "Wi-Fi: "+clients+" онлайн   ·   HTTP: "+externalRequests+"   ·   WebSocket: "+externalSockets;
    }
    static void LaunchBrowser(){try{Process.Start(new ProcessStartInfo(localUrl){UseShellExecute=true});}catch{}}
    static void ShowHost(){
        Application.EnableVisualStyles();
        using(var form=new Form()){
            form.Text="Багровая луна II · Сервер · "+Application.ProductVersion;form.StartPosition=FormStartPosition.CenterScreen;
            form.ClientSize=new Size(508,332);form.FormBorderStyle=FormBorderStyle.FixedSingle;form.MaximizeBox=false;
            form.BackColor=Color.FromArgb(22,14,26);form.ForeColor=Color.Bisque;
            form.Font=new Font("Segoe UI",10);form.Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            var title=new Label{Text="БАГРОВАЯ ЛУНА",Font=new Font("Georgia",18,FontStyle.Bold),Location=new Point(24,18),AutoSize=true};
            var msg=new Label{Text=link==localUrl?"Нет Wi-Fi. Перезапустите после подключения.":pinned?"Сервер работает  ·  Прямое подключение по Wi-Fi":"Сервер работает  ·  Локальная сеть",Location=new Point(26,60),AutoSize=true,ForeColor=Color.Aquamarine};
            var address=new TextBox{ReadOnly=true,Text=link,Font=new Font("Consolas",15),Location=new Point(28,94),Size=new Size(450,38),BackColor=Color.FromArgb(42,27,42),ForeColor=Color.Bisque,BorderStyle=BorderStyle.FixedSingle};
            var openGame=new Button{Text="Открыть игру",Location=new Point(28,141),Size=new Size(213,40),BackColor=Color.FromArgb(155,24,44),FlatStyle=FlatStyle.Flat};
            var copy=new Button{Text="Скопировать ссылку",Location=new Point(251,141),Size=new Size(227,40),FlatStyle=FlatStyle.Flat};
            var status=new Label{Text="Ожидание игроков",Location=new Point(25,200),AutoSize=true};
            var last=new Label{Text="Сервер готов",Location=new Point(25,228),AutoSize=true};
            var note=new Label{Text="Окно можно свернуть. При закрытии сервер остановится.",Location=new Point(25,284),AutoSize=true,ForeColor=Color.LightGray};
            form.Controls.AddRange(new Control[]{title,msg,address,openGame,copy,status,last,note});
            openGame.Click+=(s,e)=>LaunchBrowser();
            copy.Click+=(s,e)=>{try{Clipboard.SetText(link);copy.Text="Ссылка скопирована";}catch{address.Focus();address.SelectAll();}};
            using(var timer=new System.Windows.Forms.Timer{Interval=500}){
                timer.Tick+=(s,e)=>{status.Text=Status();last.Text=Game.statsFailed?"Не удалось записать статистику матча.":lastRemote;};
                timer.Start();form.Shown+=(s,e)=>LaunchBrowser();Application.Run(form);
            }
        }
    }
    public static string link;
    static List<string> hosts=new List<string>();
    static void Write(NetworkStream s,string v){byte[] b=Encoding.ASCII.GetBytes(v);s.Write(b,0,b.Length);}
    static void Serve(TcpClient c){
        Peer p=new Peer(){socket=c};
        try{
            c.NoDelay=true;c.ReceiveTimeout=5000;c.SendTimeout=3000;
            var ip=((IPEndPoint)c.Client.RemoteEndPoint).Address;
            p.remote=!IPAddress.IsLoopback(ip)&&!ip.Equals(((IPEndPoint)c.Client.LocalEndPoint).Address);
            if(p.remote)lastRemote=DateTime.Now.ToString("HH:mm:ss")+"   "+ip+"   TCP";
            var s=p.stream=c.GetStream();
            StringBuilder sb=new StringBuilder();int h=0;
            while(sb.Length<8192){int b=s.ReadByte();if(b<0)return;sb.Append((char)b);h=(h<<8)|b;if(h==0x0d0a0d0a)break;}
            var lines=sb.ToString().Split(new string[]{"\r\n"},StringSplitOptions.None);
            // Use the char[] overload available in .NET Framework.
            var first=lines[0].Split(new char[]{' '});if(first.Length<3||first[0]!="GET")return;
            string path=first[1];
            int query=path.IndexOf('?');if(query>=0)path=path.Substring(0,query);
            string host="",key="",origin="";
            foreach(string l in lines){
                int j=l.IndexOf(':');if(j<=0)continue;
                string v=l.Substring(j+1).Trim();
                switch(l.Substring(0,j).ToLowerInvariant()){
                    case "host":host=v;break;case "sec-websocket-key":key=v;break;case "origin":origin=v;break;
                }
            }
            if(!hosts.Contains(host))return;
            if(path=="/status"&&IPAddress.IsLoopback(ip)){
                var body=Encoding.UTF8.GetBytes(link+" "+pinned+" "+Status()+" "+lastRemote);
                Write(s,"HTTP/1.1 200 OK\r\nContent-Type: text/plain; charset=utf-8\r\nCache-Control: no-store\r\nConnection: close\r\nContent-Length: "+body.Length+"\r\n\r\n");
                s.Write(body,0,body.Length);return;
            }
            if(p.remote){Interlocked.Increment(ref externalRequests);lastRemote=DateTime.Now.ToString("HH:mm:ss")+"   "+ip+"   HTTP";}
            if(path=="/play" && key.Length==24 && origin=="http://"+host){
                string accept;
                using(var sha=SHA1.Create())accept=Convert.ToBase64String(sha.ComputeHash(Encoding.ASCII.GetBytes(key+"258EAFA5-E914-47DA-95CA-C5AB0DC85B11")));
                Write(s,"HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Accept: "+accept+"\r\n\r\n");
                lock(game){if(game.peers.Count>=24)return;game.peers.Add(p);}
                if(p.remote){Interlocked.Increment(ref externalSockets);lastRemote=DateTime.Now.ToString("HH:mm:ss")+"   "+ip+"   Подключено";}
                p.Listen();return;
            }
            if(path=="/")path="/index.html";
            byte[] data;
            if(!files.TryGetValue(path,out data)){Write(s,"HTTP/1.1 404 Not Found\r\nContent-Length: 0\r\n\r\n");return;}
            Write(s,"HTTP/1.1 200 OK\r\nContent-Type: "+(path.EndsWith(".mp3")?"audio/mpeg":(path.EndsWith(".js")?"text/javascript":"text/html")+"; charset=utf-8")+"\r\nX-Frame-Options: DENY\r\nConnection: close\r\nCache-Control: no-store\r\nContent-Length: "+data.Length+"\r\n\r\n");
            s.Write(data,0,data.Length);
        }catch{}finally{p.Close();lock(game)game.Disconnect(p);Interlocked.Decrement(ref open);}
    }
    static void Accept(TcpListener listener,IPAddress mask){
        for(;;){
            var c=listener.AcceptTcpClient();
            byte[] from=((IPEndPoint)c.Client.RemoteEndPoint).Address.GetAddressBytes(),to=((IPEndPoint)c.Client.LocalEndPoint).Address.GetAddressBytes(),m=mask.GetAddressBytes();
            bool valid=true;for(int i=0;i<4;i++)if((from[i]&m[i])!=(to[i]&m[i]))valid=false;
            if(!valid||Interlocked.Increment(ref open)>54){if(valid)Interlocked.Decrement(ref open);c.Close();continue;}
            ThreadPool.QueueUserWorkItem(x=>Serve((TcpClient)x),c);
        }
    }
    // Let a desktop host discover the actual listener after binding. Keep the
    // same /play endpoint, origin check and network restrictions for all clients.
    static bool AttachDesktop(string[] args,int index){
        int pid;
        if(index+2>=args.Length||!int.TryParse(args[index+1],out pid))return false;
        string nonce=args[index+2];
        if(!System.Text.RegularExpressions.Regex.IsMatch(nonce,"^[0-9a-f]{32}$"))return false;
        try{
            var parent=Process.GetProcessById(pid);
            new Thread(()=>{
                parent.WaitForExit();
                Environment.Exit(0);
            }){IsBackground=true}.Start();
            string path=Path.Combine(Path.GetTempPath(),"bloodmoon-"+nonce);
            using(var file=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            using(var writer=new StreamWriter(file))writer.Write(port);
            return true;
        }catch(Exception){return false;}
    }
    [STAThread]
    static void Main(string[] args){
        bool test=Array.IndexOf(args,"--test")>=0;
        int desktop=Array.IndexOf(args,"--desktop");
        bool headless=Array.IndexOf(args,"--headless")>=0||test||desktop>=0;
        DeveloperMode=desktop>=0&&Array.IndexOf(args,"--local")>=0&&Array.IndexOf(args,"--developer")>=0;
        Game.test=test;
        int at=Array.IndexOf(args,"--seed"),value;
        if(at>=0&&at+1<args.Length&&int.TryParse(args[at+1],out value))Game.fixedSeed=value;
        if(Array.IndexOf(args,"--stats")>=0)
            Game.statsPath=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"BloodMoon-II.jsonl");
        var asm=Assembly.GetExecutingAssembly();
        foreach(string name in asm.GetManifestResourceNames())using(var s=asm.GetManifestResourceStream(name)){
            var mem=new MemoryStream();s.CopyTo(mem);files.Add("/"+name,mem.ToArray());
        }
        var ips=new List<IPAddress>{IPAddress.Loopback};var masks=new List<IPAddress>{IPAddress.Parse("255.0.0.0")};
        int index=0;
        if(!test&&Array.IndexOf(args,"--local")<0)foreach(var nic in NetworkInterface.GetAllNetworkInterfaces()){
            if(nic.OperationalStatus!=OperationalStatus.Up)continue;
            foreach(var u in nic.GetIPProperties().UnicastAddresses){
                if(u.Address.AddressFamily!=AddressFamily.InterNetwork)continue;
                byte[] a=u.Address.GetAddressBytes();
                if((a[0]==192&&a[1]==168)||(a[0]==172&&a[1]>=16&&a[1]<=31)||a[0]==10){
                    bool wifi=nic.NetworkInterfaceType==NetworkInterfaceType.Wireless80211;
                    if(!wifi&&nic.NetworkInterfaceType!=NetworkInterfaceType.Ethernet)continue;
                    if(ips.Count>1&&!wifi)continue;
                    if(ips.Count>1){ips.RemoveAt(1);masks.RemoveAt(1);}
                    ips.Add(u.Address);masks.Add(u.IPv4Mask);
                    index=wifi?nic.GetIPProperties().GetIPv4Properties().Index:0;
                }
            }
        }
        TcpListener local=null;
        for(port=test?9734:8787;port<9800;port++){
            try{local=new TcpListener(ips[0],port);local.Start();break;}catch(SocketException){local=null;}
        }
        if(local==null)return;
        ThreadPool.SetMinThreads(40,40);
        var listeners=new List<TcpListener>{local};hosts.Add("localhost:"+port);hosts.Add("127.0.0.1:"+port);
        for(int i=1;i<ips.Count;i++){
            try{
                var l=new TcpListener(ips[i],port);
                if(index>0){
                    // Windows IP_UNICAST_IF uses a network-order index on set.
                    try{l.Server.SetSocketOption(SocketOptionLevel.IP,(SocketOptionName)31,IPAddress.HostToNetworkOrder(index));pinned=true;}catch(SocketException){}
                }
                l.Start();listeners.Add(l);hosts.Add(ips[i]+":"+port);
            }catch{ips.RemoveAt(i);masks.RemoveAt(i);i--;}
        }
        link="http://"+ips[ips.Count>1?1:0]+":"+port;
        for(int i=0;i<listeners.Count;i++){int j=i;new Thread(()=>Accept(listeners[j],masks[j])){IsBackground=true}.Start();}
        localUrl="http://127.0.0.1:"+port;
        if(desktop>=0&&!AttachDesktop(args,desktop))return;
        if(headless){RunGame();return;}
        new Thread(RunGame){IsBackground=true}.Start();
        ShowHost();
    }
    static void RunGame(){
        var clock=Stopwatch.StartNew();double next=0;int frame=0;
        for(;;){
            double now=clock.Elapsed.TotalMilliseconds;
            if(now<next){Thread.Sleep(2);continue;}
            if(now-next>250)next=now;
            next+=1000.0/40;
            lock(game){
                double start=clock.Elapsed.TotalMilliseconds;
                game.CheckConnections(.025);
                game.Update(.025);
                if(++frame%2==0 && game.peers.Count>0 && (game.Battle||frame%10==0))game.Broadcast();
                if(Game.statsPath!=null)game.RecordTick(clock.Elapsed.TotalMilliseconds-start);
            }
        }
    }
}
