# SixPad

An independent Windows x64 controller tester. See up to six SDL input streams, check buttons and axes, and test reconnects without launching a game. Virtual devices exist only in the test process.

## Start here

Install the [.NET 10 SDK for Windows x64](https://dotnet.microsoft.com/download/dotnet/10.0). Download the current main branch as source, extract it into a new writable folder and run these commands in PowerShell.

```powershell
.\Build.cmd
.\app\SixPad.exe
```

Use a fresh folder to avoid mixing in files from earlier versions. This edition replaces the retired launcher. It has no game integration, game files, system input forwarding or driver installation.

## Test your controllers

Press a button on each pad. Check that only the intended row responds, then hold buttons on all pads at once. Left and right on the D-pad change the local grouping. A virtual duplicate can appear as a separate stream.

| Key | Action |
| --- | --- |
| R | Reset the test |
| S | Save snapshot.txt beside the app |
| Esc | Close |

Reports contain local device names, instance IDs and input values. Review them before sharing.

## Test without hardware

```powershell
dotnet app/SixPad.dll --self-test --render
Get-Content app/self-test.txt
```

The simulation checks simultaneous button isolation, four stick axes, two triggers, grouping, held inputs, unplugging, replacement and cleanup. The rendered dashboard is saved as app/preview.png. These checks cover SixPad only.

## Contributing

Read the [contributor copyright policy](CONTRIBUTING.md) and [legal disclaimer](LEGAL.md) before posting. Keep examples synthetic. Never upload proprietary game material, including in issue attachments.

Original code is [MIT licensed](LICENSE). Third-party notices are preserved in [src/vendor](src/vendor).
