# Building Story Pilot

For a source checkout, extract the [Windows release](https://github.com/Dimos11/Save-Pilot_GTA-6-mission-changer/releases/tag/v1.0.0-beta.1) to a fresh directory first. Copy the checkout’s engine and source folders over the matching folders in that directory, retaining the bundled runtime, engine/storypresets.zip and engine/storygraph/storyflow.json.

Open PowerShell in the extracted folder containing Story Pilot.exe on 64-bit Windows with .NET Framework 4.8. The Python and JavaScript source is under engine. Keep engine and runtime beside the executable.

~~~powershell
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /target:winexe /optimize+ /win32icon:source\pilot.ico /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Web.Extensions.dll /out:StoryPilot-rebuilt.exe source\StoryPilot.cs
Start-Process .\StoryPilot-rebuilt.exe -ArgumentList '--check' -Wait -PassThru | Select-Object ExitCode
~~~

Exit code 0 means the mission picker loaded 93 entries. This check does not edit a save.
