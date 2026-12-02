package com.bechir.remote;
import java.io.*;
import java.net.*;
public class SessionDiagnosticTest {
 public static void main(String[] args){
  assert SessionDiagnostic.describe(true,"active",new IOException("Heartbeat timeout")).contains("رد الشبكة");
  assert SessionDiagnostic.describe(true,"active",new EOFException()).contains("أثناء الجلسة");
  assert SessionDiagnostic.describe(false,"TCP",new ConnectException()).contains("TCP");
  assert SessionDiagnostic.describe(false,"TLS",new javax.net.ssl.SSLException("test")).contains("TLS");
  System.out.println("Session diagnostics tests passed");
 }
}
