using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Net.Security;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Runtime.InteropServices;
using System.Text;
using QRCoder;
using System.Drawing;
using System.Windows.Forms;

static class Program {
 [STAThread] static void Main(){using var single=new Mutex(true,@"Local\BECHIR-REMOTE-04",out bool first);if(!first){MessageBox.Show("BECHIR REMOTE 0.4 is already open. Restore it from the taskbar or its icon near the clock.");return;}ApplicationConfiguration.Initialize();Application.Run(new RemoteForm());}
}
sealed class RemoteForm:Form {
 readonly ComboBox addresses=new(){DropDownStyle=ComboBoxStyle.DropDownList,Width=320};
 readonly Button start=new(){Text="Start pairing",Width=140,Height=36},stop=new(){Text="Disconnect / Stop",Width=140,Height=36,Enabled=false};
 readonly Label status=new(){Text="Stopped — no remote access",AutoSize=true,ForeColor=Color.LightSkyBlue};
 readonly PictureBox qr=new(){Width=300,Height=300,SizeMode=PictureBoxSizeMode.Zoom,BackColor=Color.White,Visible=false};
 readonly Label detail=new(){Text="No active session",AutoSize=true,MaximumSize=new Size(410,0),ForeColor=Color.LightGray}; readonly System.Windows.Forms.Timer uiTimer=new(){Interval=1000}; long lastHeartbeat,received,finished; volatile string lastReply="Waiting"; readonly NotifyIcon tray=new(){Icon=SystemIcons.Application,Text="BECHIR REMOTE — stopped"};
 CancellationTokenSource? session;TcpListener? listener;TcpClient? client;const int Port=47651;
 public RemoteForm(){Text="BECHIR REMOTE • PC 0.4.1";ClientSize=new Size(480,575);MinimumSize=new Size(480,575);BackColor=Color.FromArgb(10,23,41);ForeColor=Color.White;Font=new Font("Segoe UI",11);StartPosition=FormStartPosition.CenterScreen;
 var layout=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,Padding=new Padding(22),AutoScroll=true};Controls.Add(layout);
 layout.Controls.Add(new Label{Text="BECHIR REMOTE",Font=new Font("Segoe UI",24,FontStyle.Bold),ForeColor=Color.LightSkyBlue,AutoSize=true});layout.Controls.Add(new Label{Text="Local, encrypted connection. Select your Wi-Fi IP.",AutoSize=true});layout.Controls.Add(addresses);var buttons=new FlowLayoutPanel{Width=400,Height=45};buttons.Controls.Add(start);buttons.Controls.Add(stop);layout.Controls.Add(buttons);layout.Controls.Add(status);layout.Controls.Add(detail);layout.Controls.Add(qr);layout.Controls.Add(new Label{Text="Scan the QR on your phone, then approve on this PC.\nYou may minimize this window. Stop or close disconnects immediately.\nNo internet, no accounts, no background service.",AutoSize=true});
 Load+=(_,_)=>RefreshAddresses();start.Click+=async (_,_)=>await StartSession();stop.Click+=(_,_)=>Stop();tray.DoubleClick+=(_,_)=>{Show();WindowState=FormWindowState.Normal;Activate();};var menu=new ContextMenuStrip();menu.Items.Add("Restore BECHIR REMOTE",null,(_,_)=>{Show();WindowState=FormWindowState.Normal;Activate();});menu.Items.Add("Stop connection",null,(_,_)=>Stop());tray.ContextMenuStrip=menu;Resize+=(_,_)=>{if(WindowState==FormWindowState.Minimized&&session!=null)tray.Visible=true;};uiTimer.Tick+=(_,_)=>{if(session!=null&&lastHeartbeat>0)detail.Text=$"Heartbeat: {Math.Max(0,(Environment.TickCount64-Interlocked.Read(ref lastHeartbeat))/1000)}s ago | Input: {Interlocked.Read(ref finished)}/{Interlocked.Read(ref received)} | {lastReply}";};uiTimer.Start();FormClosing+=(_,_)=>{Stop();uiTimer.Dispose();tray.Dispose();}; }
 static bool Private(IPAddress a){var b=a.GetAddressBytes();return b.Length==4&&(b[0]==10||b[0]==192&&b[1]==168||b[0]==172&&b[1]>=16&&b[1]<=31||b[0]==169&&b[1]==254);}
 void RefreshAddresses(){addresses.Items.Clear();foreach(var nic in NetworkInterface.GetAllNetworkInterfaces()){if(nic.OperationalStatus!=OperationalStatus.Up||nic.NetworkInterfaceType==NetworkInterfaceType.Loopback)continue;foreach(var x in nic.GetIPProperties().UnicastAddresses){if(Private(x.Address))addresses.Items.Add(new Lan(x.Address,x.IPv4Mask,nic.Name));}}if(addresses.Items.Count>0)addresses.SelectedIndex=0;}
 record Lan(IPAddress IP,IPAddress Mask,string Name){public override string ToString()=>IP+" — "+Name;public bool Contains(IPAddress addr){var a=addr.GetAddressBytes();var b=IP.GetAddressBytes();var m=Mask.GetAddressBytes();return a.Length==4&&Enumerable.Range(0,4).All(i=>(a[i]&m[i])==(b[i]&m[i]));}}
 void ClearQr(){qr.Visible=false;var old=qr.Image;qr.Image=null;old?.Dispose();}
 void Stop(){tray.Visible=false;if(!Visible&&!IsDisposed){Show();WindowState=FormWindowState.Normal;}var old=session;session=null;old?.Cancel();try{client?.Dispose();}catch{}try{listener?.Stop();}catch{}client=null;listener=null;ClearQr();start.Enabled=true;stop.Enabled=false;addresses.Enabled=true;status.Text="Stopped — no remote access";tray.Text="BECHIR REMOTE — stopped";}
 async Task StartSession(){if(session!=null)return;if(addresses.SelectedItem is not Lan lan){RefreshAddresses();status.Text="Connect this PC to Wi-Fi first.";return;}
 using var cts=new CancellationTokenSource();session=cts;var ct=cts.Token;start.Enabled=false;stop.Enabled=true;addresses.Enabled=false;detail.Text="Waiting for phone TCP connection";Interlocked.Exchange(ref lastHeartbeat,0);Interlocked.Exchange(ref received,0);Interlocked.Exchange(ref finished,0);lastReply="Waiting";
 try{using var rsa=RSA.Create(2048);var request=new CertificateRequest("CN=BECHIR REMOTE local",rsa,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);request.CertificateExtensions.Add(new X509BasicConstraintsExtension(false,false,0,true));request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature,true));using var original=request.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-5),DateTimeOffset.UtcNow.AddHours(2));using var cert=new X509Certificate2(original.Export(X509ContentType.Pfx));string pin=Convert.ToHexString(SHA256.HashData(cert.RawData));string token=Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
 var server=new TcpListener(lan.IP,Port);listener=server;server.Start(1);
 using(var generator=new QRCodeGenerator())using(var data=generator.CreateQrCode($"BREMOTE2|{lan.IP}|{Port}|{token}|{pin}",QRCodeGenerator.ECCLevel.M))using(var code=new QRCode(data)){qr.Image=code.GetGraphic(5);qr.Visible=true;}
 status.Text="Scan QR within two minutes";detail.Text="Listening on local Wi-Fi. If no request arrives, check private-network firewall permission.";using var pairingTimeout=CancellationTokenSource.CreateLinkedTokenSource(ct);pairingTimeout.CancelAfter(TimeSpan.FromMinutes(2));
 using var incoming=await server.AcceptTcpClientAsync(pairingTimeout.Token);ct.ThrowIfCancellationRequested();client=incoming;detail.Text="Phone reached TCP — verifying encrypted connection";server.Stop();if(incoming.Client.RemoteEndPoint is not IPEndPoint ep||!Private(ep.Address)||!lan.Contains(ep.Address))throw new IOException("Not on the local network");incoming.NoDelay=true;incoming.Client.SetSocketOption(SocketOptionLevel.Socket,SocketOptionName.KeepAlive,true);
 using var tls=new SslStream(incoming.GetStream(),false);using(var authTimeout=CancellationTokenSource.CreateLinkedTokenSource(ct)){authTimeout.CancelAfter(TimeSpan.FromSeconds(10));await tls.AuthenticateAsServerAsync(new SslServerAuthenticationOptions{ServerCertificate=cert,EnabledSslProtocols=SslProtocols.Tls12,ClientCertificateRequired=false},authTimeout.Token);}
 using var reader=new StreamReader(tls,new UTF8Encoding(false,true),false,4096,true);using var writer=new StreamWriter(tls,new UTF8Encoding(false),4096,true){AutoFlush=true,NewLine="\n"};detail.Text="TLS established — checking QR authorization";string pair=await ReadBounded(reader,80,10,ct);if(!CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(pair),Encoding.ASCII.GetBytes("PAIR "+token)))throw new IOException("Invalid QR token");ClearQr();status.Text="Approval requested";detail.Text="Approve the phone in the confirmation dialog.";
 if(MessageBox.Show(this,"Allow this phone ("+ep.Address+") to control your mouse and keyboard?\nOnly approve your own device.","Approve BECHIR REMOTE",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes||ct.IsCancellationRequested){await writer.WriteLineAsync("NO");return;}await writer.WriteLineAsync("OK");status.Text="Connected: "+ep.Address+" — Stop to disconnect";detail.Text="Approved — waiting for first heartbeat";tray.Text="BECHIR REMOTE — connected";tray.Visible=true;

 // Heartbeats are handled by the network reader, independently of Windows input.
 await Task.Run(async ()=>{
  using var writeGate=new SemaphoreSlim(1,1);
  using var pending=new SemaphoreSlim(1,1);
  using var linked=CancellationTokenSource.CreateLinkedTokenSource(ct);
  var active=linked.Token;
  var commands=System.Threading.Channels.Channel.CreateBounded<string>(1);
  async Task Reply(string value){
   await writeGate.WaitAsync(active).ConfigureAwait(false);
   try{await writer.WriteLineAsync(value.AsMemory(),active).ConfigureAwait(false);}
   finally{writeGate.Release();}
  }
  var inputTask=Task.Run(async ()=>{
   await foreach(var line in commands.Reader.ReadAllAsync(active).ConfigureAwait(false)){
    active.ThrowIfCancellationRequested();
    string reply="OK";
    try{if(!InputControl.Execute(line))reply="INVALID";}
    catch(InputBlockedException){reply="BLOCKED";}
    catch(Exception){reply="INPUT_ERROR";}
    Interlocked.Increment(ref finished);lastReply=reply;
    pending.Release();
    await Reply("RESULT "+reply).ConfigureAwait(false);
   }
  },active);
  try{
   while(!active.IsCancellationRequested){
    // Any worker failure ends this approved session; no unattended reconnect.
    if(inputTask.IsCompleted)await inputTask.ConfigureAwait(false);
    string line=await ReadBounded(reader,8192,20,active).ConfigureAwait(false);
    if(line=="PING"){
     Interlocked.Exchange(ref lastHeartbeat,Environment.TickCount64);
     await Reply("PONG").ConfigureAwait(false);
     continue;
    }
    if(!pending.Wait(0))throw new IOException("Protocol: concurrent input");
    Interlocked.Increment(ref received);
    if(!commands.Writer.TryWrite(line)){pending.Release();throw new IOException("Input queue unavailable");}
   }
  }finally{
   linked.Cancel();commands.Writer.TryComplete();
   // A Windows input call already in progress cannot be cancelled; no new input is accepted.
   try{await inputTask.ConfigureAwait(false);}catch(OperationCanceledException){}
  }
 },ct);
 }catch(OperationCanceledException){if(session==cts){Stop();status.Text="Session timed out — start pairing again.";detail.Text="No heartbeat within 20 seconds, or pairing timed out.";}}catch(Exception ex){if(session==cts){Stop();status.Text="Connection ended: "+ex.Message;detail.Text=ex.GetType().Name;}}finally{if(session==cts)Stop();}}
 static async Task<string> ReadBounded(StreamReader r,int limit,int seconds,CancellationToken token){using var timeout=CancellationTokenSource.CreateLinkedTokenSource(token);timeout.CancelAfter(TimeSpan.FromSeconds(seconds));var s=new StringBuilder();var c=new char[1];while(s.Length<=limit){if(await r.ReadAsync(c.AsMemory(0,1),timeout.Token).ConfigureAwait(false)==0)throw new EndOfStreamException();if(c[0]=='\n')return s.ToString().TrimEnd('\r');s.Append(c[0]);}throw new IOException("Message too long");}
}
sealed class InputBlockedException:Exception {}
static class InputControl {
 [StructLayout(LayoutKind.Sequential)]struct INPUT{public uint type;public Data data;}
 [StructLayout(LayoutKind.Explicit)]struct Data{[FieldOffset(0)]public MOUSE mi;[FieldOffset(0)]public KEY ki;}
 [StructLayout(LayoutKind.Sequential)]struct MOUSE{public int dx,dy;public uint mouseData,flags,time;public UIntPtr extra;}
 [StructLayout(LayoutKind.Sequential)]struct KEY{public ushort vk,scan;public uint flags,time;public UIntPtr extra;}
 [DllImport("user32.dll",SetLastError=true)]static extern uint SendInput(uint count,INPUT[] inputs,int size);
 static bool Send(params INPUT[] a){if(SendInput((uint)a.Length,a,Marshal.SizeOf<INPUT>())!=a.Length)throw new InputBlockedException();return true;}
 static INPUT Mouse(uint flags,int x=0,int y=0,int wheel=0)=>new(){type=0,data=new(){mi=new(){flags=flags,dx=x,dy=y,mouseData=unchecked((uint)wheel)}}};
 static INPUT Key(ushort vk,ushort scan,uint flags)=>new(){type=1,data=new(){ki=new(){vk=vk,scan=scan,flags=flags}}};
 public static bool Execute(string line){if(line=="PING")return true;if(line=="LEFT")return Send(Mouse(2),Mouse(4));if(line=="RIGHT")return Send(Mouse(8),Mouse(16));
 var a=line.Split(' ',3);if(a.Length==3&&a[0]=="MOVE"&&int.TryParse(a[1],out int x)&&int.TryParse(a[2],out int y)&&Math.Abs((long)x)<=300&&Math.Abs((long)y)<=300)return Send(Mouse(1,x,y));if(a.Length==2&&a[0]=="SCROLL"&&int.TryParse(a[1],out int w)&&(w==120||w==-120))return Send(Mouse(0x800,0,0,w));
 if(a.Length==2&&a[0]=="KEY"){ushort k=a[1] switch{"ENTER"=>13,"BACK"=>8,"LEFT"=>37,"RIGHT"=>39,_=>0};return k!=0&&Send(Key(k,0,0),Key(k,0,2));}
 if(a.Length==2&&a[0]=="TEXT"){string t;try{t=new UTF8Encoding(false,true).GetString(Convert.FromBase64String(a[1]));}catch{return false;}if(t.Length>512)return false;var inputs=new List<INPUT>();foreach(char c in t){if(c=='\r')continue;if(c=='\n'){inputs.Add(Key(13,0,0));inputs.Add(Key(13,0,2));}else{inputs.Add(Key(0,c,4));inputs.Add(Key(0,c,6));}}for(int i=0;i<inputs.Count;i+=64){var batch=inputs.Skip(i).Take(64).ToArray();Send(batch);}return true;}return false;}
}
