package com.bechir.remote;
import java.io.IOException;
import java.util.concurrent.TimeUnit;
public class WireStateTest{
 public static void main(String[] args)throws Exception{
  WireState w=new WireState();long n=System.nanoTime();w.ping(n);w.accept("PONG",n+1000000);assert w.pingMillis()==1;assert w.takeResult()==null;
  w.accept("RESULT BLOCKED",n);w.accept("PONG",n+2000000);assert "BLOCKED".equals(w.takeResult());assert w.takeResult()==null;w.check(n+3000000);
  try{w.check(n+TimeUnit.SECONDS.toNanos(16));throw new AssertionError("timeout accepted");}catch(IOException expected){}
  w.accept("RESULT OK",n);try{w.accept("RESULT OK",n);throw new AssertionError("duplicate accepted");}catch(IOException expected){}
  System.out.println("WireState tests passed");
 }
}
