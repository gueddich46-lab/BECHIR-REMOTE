package com.bechir.remote;
final class PairCode {
 final String host,token,pin; final int port;
 private PairCode(String h,int p,String t,String f){host=h;port=p;token=t;pin=f;}
 static PairCode parse(String value){
  if(value==null||value.length()>180)throw new IllegalArgumentException("QR");
  String[] a=value.split("\\|",-1);
  if(a.length!=5||!a[0].equals("BREMOTE1")||!a[2].equals("47651")||!a[3].matches("[a-fA-F0-9]{64}")||!a[4].matches("[a-fA-F0-9]{64}"))throw new IllegalArgumentException("QR");
  String[] ip=a[1].split("\\.",-1);if(ip.length!=4)throw new IllegalArgumentException("IP");int[] n=new int[4];for(int i=0;i<4;i++){if(!ip[i].matches("[0-9]{1,3}"))throw new IllegalArgumentException("IP");n[i]=Integer.parseInt(ip[i]);if(n[i]>255)throw new IllegalArgumentException("IP");}
  if(!(n[0]==10||n[0]==192&&n[1]==168||n[0]==172&&n[1]>=16&&n[1]<=31||n[0]==169&&n[1]==254))throw new IllegalArgumentException("Local IP required");
  return new PairCode(a[1],47651,a[3],a[4]);
 }
}
