package com.bechir.remote;
import java.io.*;
import java.net.*;
import javax.net.ssl.*;
final class SessionDiagnostic {
 private SessionDiagnostic(){}
 static String describe(boolean approved,String stage,Exception e){
  String code=e.getClass().getSimpleName();
  if(!approved){
   if(e instanceof ConnectException)return "لم يصل اتصال TCP إلى البرنامج — "+stage+" ("+code+")";
   if(e instanceof SocketTimeoutException)return "انتهت مهلة الاتصال — "+stage+" ("+code+")";
   if(e instanceof SSLException)return "تعذر التحقق من الاتصال المشفر — "+stage+" ("+code+")";
   return "فشل الاتصال — "+stage+" ("+code+")";
  }
  if("Windows input timeout".equals(e.getMessage()))return "توقف تنفيذ أوامر Windows رغم الاتصال";
  if("Heartbeat timeout".equals(e.getMessage()))return "انقطع رد الشبكة من الكمبيوتر";
  if(e instanceof SocketTimeoutException)return "انتهت مهلة الرد أثناء الجلسة";
  if(e instanceof EOFException)return "أنهى الكمبيوتر الاتصال أثناء الجلسة";
  return "انقطع الاتصال بعد الاقتران ("+code+")";
 }
}
