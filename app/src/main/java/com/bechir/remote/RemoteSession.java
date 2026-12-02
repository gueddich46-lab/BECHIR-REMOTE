package com.bechir.remote;
import java.io.*;
import java.net.*;
import java.nio.charset.StandardCharsets;
import java.security.MessageDigest;
import java.security.cert.*;
import java.util.concurrent.*;
import javax.net.ssl.*;
final class RemoteSession implements AutoCloseable {
 interface Events{void ready();void ended(String reason);void inputBlocked(boolean blocked);void response(String command,String reply);void health(String message);}
 interface SocketBinder {String bind(Socket socket,InetAddress target)throws IOException;}
 private final SocketBinder binder;private final PairCode pair;private final Events events;private final ArrayBlockingQueue<String> queue=new ArrayBlockingQueue<>(24);private volatile boolean closed,ready;private volatile Socket socket;private Thread worker;
 RemoteSession(PairCode p,Events e,SocketBinder b){pair=p;events=e;binder=b;}
 void start(){worker=new Thread(this::run,"remote-session");worker.start();}
 boolean isReady(){return ready&&!closed;}
 boolean send(String command){if(!isReady())return false;if(!command.startsWith("MOVE "))queue.removeIf(old->old.startsWith("MOVE "));if(queue.offer(command))return true;for(String old:queue){if(old.startsWith("MOVE ")&&queue.remove(old))return queue.offer(command);}return false;}
 private void run(){String reason="انقطع الاتصال",stage="إعداد الاتصال";boolean approved=false;try{
  X509TrustManager trust=new X509TrustManager(){public X509Certificate[] getAcceptedIssuers(){return new X509Certificate[0];}public void checkClientTrusted(X509Certificate[] c,String a)throws CertificateException{throw new CertificateException();}public void checkServerTrusted(X509Certificate[] c,String a)throws CertificateException{try{if(c==null||c.length==0)throw new CertificateException();c[0].checkValidity();byte[] expected=new byte[32];for(int i=0;i<32;i++)expected[i]=(byte)Integer.parseInt(pair.pin.substring(i*2,i*2+2),16);if(!MessageDigest.isEqual(expected,MessageDigest.getInstance("SHA-256").digest(c[0].getEncoded())))throw new CertificateException("Certificate mismatch");}catch(Exception e){throw new CertificateException(e);}}};
  SSLContext ctx=SSLContext.getInstance("TLS");ctx.init(null,new TrustManager[]{trust},null);Socket tcp=new Socket();socket=tcp; if(closed)return;InetAddress target=InetAddress.getByName(pair.host);stage="اختيار شبكة Wi-Fi";String route=binder.bind(tcp,target);stage="TCP — "+route;events.health("جارٍ الاتصال عبر "+route);tcp.connect(new InetSocketAddress(target,pair.port),8000);stage="TLS";events.health("تم الوصول إلى الكمبيوتر • التحقق من التشفير");tcp.setTcpNoDelay(true);tcp.setKeepAlive(true);SSLSocket tls=(SSLSocket)ctx.getSocketFactory().createSocket(tcp,pair.host,pair.port,true);socket=tls;tls.setEnabledProtocols(new String[]{"TLSv1.2"});tls.setSoTimeout(65000);tls.startHandshake();stage="موافقة الكمبيوتر";events.health("تم الاتصال المشفر • انتظار الموافقة");
  BufferedReader in=new BufferedReader(new InputStreamReader(tls.getInputStream(),StandardCharsets.UTF_8));BufferedWriter out=new BufferedWriter(new OutputStreamWriter(tls.getOutputStream(),StandardCharsets.UTF_8));out.write("PAIR "+pair.token+"\n");out.flush();if(!"OK".equals(in.readLine())){reason="رفض الكمبيوتر الاتصال";return;}tls.setSoTimeout(20000);approved=true;stage="الجلسة النشطة";ready=true;events.ready();
  WireState wire=new WireState();
  Thread reader=new Thread(()->{
   try{while(!closed){String reply=in.readLine();if(reply==null)throw new EOFException("PC closed connection");wire.accept(reply,System.nanoTime());}}
   catch(Exception e){wire.fail(e);}
  },"remote-replies");reader.start();
  try{
   long lastPing=0,lastHealth=0;String pending=null;long sentAt=0;boolean blocked=false;
   while(!closed){
    long now=System.nanoTime();wire.check(now);
    String result=wire.takeResult();
    if(result!=null){
     if(pending==null)throw new IOException("Unexpected command result");
     if(blocked!="BLOCKED".equals(result)){blocked="BLOCKED".equals(result);events.inputBlocked(blocked);}
     if(!pending.startsWith("MOVE "))events.response(pending,result);
     pending=null;
    }
    if(pending!=null&&now-sentAt>TimeUnit.SECONDS.toNanos(12))throw new IOException("Windows input timeout");
    if(now-lastPing>=TimeUnit.SECONDS.toNanos(1)){
     wire.ping(now);out.write("PING\n");out.flush();lastPing=now;
    }
    if(now-lastHealth>=TimeUnit.SECONDS.toNanos(1)){
     events.health("رد الشبكة: "+wire.pingMillis()+" ms"+(pending==null?"":" • تنفيذ أمر"));
     lastHealth=now;
    }
    if(pending==null){
     String cmd=queue.poll(15,TimeUnit.MILLISECONDS);
     if(cmd!=null){pending=cmd;sentAt=System.nanoTime();out.write(cmd+"\n");out.flush();}
    }else Thread.sleep(5);
   }
  }finally{close();reader.interrupt();}

 }catch(Exception e){reason=SessionDiagnostic.describe(approved,stage,e);}finally{ready=false;close();events.ended(reason);}}
 public void close(){closed=true;ready=false;queue.clear();Socket s=socket;if(s!=null)try{s.close();}catch(IOException ignored){}if(worker!=null&&worker!=Thread.currentThread())worker.interrupt();}
}
