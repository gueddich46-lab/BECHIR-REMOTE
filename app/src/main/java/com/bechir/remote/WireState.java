package com.bechir.remote;
import java.io.*;
import java.util.concurrent.TimeUnit;
final class WireState {
 private long lastPong=System.nanoTime(),lastPing=0,rtt=-1;private String result;private Exception failure;
 synchronized void ping(long now){if(lastPing==0)lastPing=now;}
 synchronized void accept(String line,long now)throws IOException{
  if("PONG".equals(line)){lastPong=now;if(lastPing!=0){rtt=TimeUnit.NANOSECONDS.toMillis(Math.max(0,now-lastPing));lastPing=0;}return;}
  if(line.startsWith("RESULT ")){String r=line.substring(7);if(!r.matches("OK|BLOCKED|INVALID|INPUT_ERROR")||result!=null)throw new IOException("Unexpected result");result=r;return;}
  throw new IOException("Unexpected response");
 }
 synchronized void fail(Exception e){failure=e;}
 synchronized void check(long now)throws Exception{if(failure!=null)throw failure;if(now-lastPong>TimeUnit.SECONDS.toNanos(15))throw new IOException("Heartbeat timeout");}
 synchronized String takeResult(){String r=result;result=null;return r;}
 synchronized long pingMillis(){return rtt;}
}
