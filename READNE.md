```markdown

\# KeepAlive — Windows Bluetooth A2DP Keep-Alive Tool



Purpose

\- Play a continuous very low-amplitude white noise stream to keep Bluetooth A2DP sinks alive.



Requirements

\- Windows 10/11 (or later)

\- .NET 6 SDK to build (or use the published self-contained exe that does not require .NET installed)



Files

\- Program.cs — main program (tray app, supports device name and amplitude arguments)

\- KeepAlive.csproj — project file

\- KeepAlive.ico — application/tray icon (embed \& copy configured in csproj)

\- publish-selfcontained.bat / publish-selfcontained.ps1 — publish scripts



Quick build \& publish

1\. Place all files (Program.cs, KeepAlive.csproj, KeepAlive.ico, publish script) in one folder.

2\. Open a command prompt or PowerShell and change to that folder:

&nbsp;  cd /d "C:\\path\\to\\project"

3\. Run the publish script (or run the commands):

&nbsp;  dotnet clean

&nbsp;  dotnet restore

&nbsp;  dotnet publish -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true /p:PublishTrimmed=false /p:IncludeNativeLibrariesForSelfExtract=true -o publish

4\. After publishing, run the single-file exe in the publish folder:

&nbsp;  cd publish

&nbsp;  .\\KeepAlive.exe "OptionalDeviceNameSubstring" 0.0001



Usage

\- KeepAlive.exe \[deviceNameSubstring] \[amplitude]

&nbsp; - deviceNameSubstring: optional substring used to match an output device name (e.g., "AirPods")

&nbsp; - amplitude: optional float, default 0.0001 (increase to 0.0005 or 0.001 if device still disconnects)



Tray behavior

\- On start the app runs without a visible console and minimizes to the system tray.

\- Right-click tray icon → Show Console → shows the console window (useful for logs).

\- Right-click tray icon → Exit → exits the program.



Icon

\- KeepAlive.ico is embedded and also copied to output so both single-file and folder publish modes can find it.

\- For best results include multiple sizes in the ICO (16x16, 32x32, 48x48, 256x256).



Troubleshooting

\- If the exe exits immediately, run it from a command prompt to see console output:

&nbsp; cd publish

&nbsp; .\\KeepAlive.exe > run-output.txt 2>\&1

\- If you see EntryPoint or P/Invoke issues, ensure the NativeMethods signatures match your Windows version (the shipped code uses kernel32.dll for console functions).

\- If antivirus blocks the single-file exe, try publishing without single-file or add an exclusion.



Notes

\- The project targets net6.0-windows. If you use a newer SDK that warns about net6.0 EOL, either install a stable .NET SDK matching net6 or update the TargetFramework to a newer supported TFM (e.g., net8.0-windows) and test.

```

