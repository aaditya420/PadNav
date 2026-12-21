# UIAccess build (controller works in UAC prompts)

By default no app can click a UAC prompt: it opens on the secure desktop, and even off the secure
desktop it runs above admin integrity, so `SendInput` from PadNav is ignored. A **UIAccess** build
(the permission the On-Screen Keyboard uses) can drive it, given four things:

1. Built with `-p:PadNavUiAccess=true` (selects `src/PadNav/app.uiaccess.manifest`).
2. `PadNav.exe` signed by a certificate in `LocalMachine\Root`.
3. Installed under `C:\Program Files`.
4. UAC prompts on the normal desktop: `PromptOnSecureDesktop = 0` under
   `HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System`.

If 1 is done without 2 and 3, Windows refuses to start the exe ("A referral was returned from the
server"). That's why release builds, which are unsigned, keep the plain manifest.

A uiAccess exe also can't be started with plain `CreateProcess` (error 740 / `0x800702E4`), so the
logon task launches it via `rundll32 shell32.dll,ShellExec_RunDLL` (see `Autostart.TaskXml`).

## Local build + sign

```powershell
$pub = "$env:TEMP\padnav-uia\publish"
dotnet publish src\PadNav\PadNav.csproj -c Release -r win-x64 --self-contained true -o $pub -p:PadNavUiAccess=true
$cert = Get-ChildItem Cert:\CurrentUser\My -CodeSigningCert | ? Subject -eq 'CN=PadNav Local Code Signing'
Set-AuthenticodeSignature "$pub\PadNav.exe" -Certificate $cert -HashAlgorithm SHA256
# then, elevated: deploy-padnav.ps1 -Source $pub
```

The signing key is a non-exportable self-signed certificate in the current user's store. Its public
cert is trusted machine-wide, so anyone who gets that key could sign code this PC trusts. Keep it
local and remove it (from `CurrentUser\My`, `LocalMachine\Root` and `LocalMachine\TrustedPublisher`)
if you stop using this build.
