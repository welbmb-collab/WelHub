@echo off
cd /d "%~dp0"
set "WINMD="
for /d %%G in ("%ProgramFiles(x86)%\Windows Kits\10\UnionMetadata\10.*") do if exist "%%G\Windows.winmd" set "WINMD=%%G\Windows.winmd"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:exe /main:PreviewEntry /platform:x64 /optimize+ /win32manifest:app.manifest /win32icon:w0.ico /resource:w0.ico /resource:w1.ico /resource:w2.ico /out:Render.exe RenderTest.cs Hub.cs Design.cs Tray.cs UsbInfo.cs Monitor.cs Updates.cs /r:System.IO.Compression.dll Bench.cs Presence.cs Controller.cs ToolsPage.cs Widgets.cs /resource:Gold.png Cycle.cs Bluetooth.cs Extra.cs Looks.cs Panel.cs SettingsGrid.cs Battery.cs GameSirBattery.cs TestPrefs.cs /r:System.Runtime.Serialization.dll Receiver.cs MouseRead.cs /r:"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\System.Runtime.dll" /r:"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\System.Runtime.WindowsRuntime.dll" /r:"%WINMD%" UsbPanel.cs /lib:"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\WPF" /r:UIAutomationClient.dll /r:UIAutomationTypes.dll /r:WindowsBase.dll Controls.cs /resource:devices.png Community.cs Discover.cs


































