# BECHIR REMOTE 0.2 — test source

Android + Windows 10/11 x64. Use both devices on the same trusted local Wi-Fi or phone hotspot. No internet is required for operation. Internet is needed to download/build dependencies. The Android app includes a touchpad, left/right click, scroll, text and four keys. The PC app is visible, starts only when explicitly requested, displays a two-minute QR and requires manual approval. One phone per session, ephemeral certificate, pinned TLS 1.2 and random 256-bit token. No background service, shell commands, unattended access or internet relay. Stop on either device to end the session. Android also disconnects when backgrounded.

## Build
GitHub Actions builds the Android debug APK and self-contained Windows x64 EXE. Alternatively run gradle assembleDebug with JDK 17, Gradle 8.9 and Android SDK 35, and dotnet publish windows/BechirRemote.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o out on Windows.

## Test
1. Run the PC program as a normal user. Choose the IP corresponding to the trusted local Wi-Fi network, press Start pairing. If Windows asks about firewall access, allow private networks only. Do not port-forward the service.
2. Connect Android to the same network, open BECHIR REMOTE and scan QR.
3. Approve on PC; test movement, buttons and text in Notepad. Elevated apps and secure Windows screens are not controllable by this normal-user prototype.
4. Stop on PC or phone. Test that remote input ceases. Repeat with a new QR. A new code is required on disconnect.

## Status
Test prototype. Physical device tests are required before official release. Debug Android builds and unsigned Windows EXEs may produce installation or SmartScreen warnings. Do not bypass a warning for unknown files.

## 0.2 stability update
The approved input session runs on a worker thread even when the PC window is minimized. Windows input rejection is reported without ending the TLS session; no elevation or security bypass. Both components should be updated together. Test by minimizing to the taskbar, opening Notepad, moving and typing, then restoring the window and stopping the session.

## 0.3 stability
Minimize to a visible notification-area icon (restore/stop menu). Both components show connection errors; PC reports received messages and heartbeat. Ordinary command rejection does not end the session. Text remains in the phone until PC acknowledges it; partial typing is possible if Windows rejects input. Test ordinary Notepad and repeated minimize/restore; no elevated input or lock-screen bypass. Update both components together. Closing PC or leaving the Android app still ends the session.

## 0.4 protocol stability
Use both 0.4 files; protocol BREMOTE2 rejects older QR codes. The Windows input worker and heartbeat reader are separate; one outstanding input, no automatic replay or reconnect. A visible taskbar/tray icon stays available. PC shows heartbeat age and input counters; Android shows round-trip time and stores last disconnect reason locally, without text or token. Close all earlier EXEs before starting 0.4. Normal-user control only. Test minimize, restore, idle, Notepad text and intentional disconnect; physical test still required.

## 0.4.1 targeted connection fix
Prefer the matching local Wi-Fi network for the Android TCP socket, rather than relying on the default route. Preserve the session phase in diagnostics even after closing the socket. PC shows TCP, TLS, QR authorization and approval stages. Keep both devices on the same trusted network and allow the new executable only on private Windows networks if prompted; do not disable the firewall. Compatible BREMOTE2 QR protocol. Physical testing required.
