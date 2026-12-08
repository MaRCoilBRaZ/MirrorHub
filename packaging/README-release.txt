MirrorHub - mirror your Android phone and iPhone/iPad on Windows
=================================================================

INSTALL: run MirrorHub-win-Setup.exe. No administrator rights are needed: MirrorHub goes to
%LocalAppData%\MirrorHub, with shortcuts in the Start menu and on the desktop. To remove it:
Windows Settings -> Apps -> MirrorHub -> Uninstall (your settings stay in %AppData%\MirrorHub).

PORTABLE: extract MirrorHub-win-Portable.zip (right-click -> "Extract All..."), then run MirrorHub.exe
from the extracted folder. Do not open it from inside the zip, keep the whole folder together and put it
somewhere you can write to (not in "Program Files"): updates are saved inside it.

If Windows shows "Windows protected your PC": click "More info" -> "Run anyway"
(the app is not code-signed).

UPDATES
MirrorHub checks for a new version when it starts and once a day. It downloads it in the background
(only the changed files when possible) and installs it when MirrorHub restarts: click "Restart to update",
or it is installed the next time MirrorHub starts. Settings -> Updates turns the automatic check off.

ANDROID
1. On the phone: Settings -> About phone -> tap "Build number" 7 times
   to unlock Developer options, then enable "USB debugging".
2. Connect the phone with a USB cable and accept the authorization prompt on the phone.
   Wireless: use "Pair with QR..." (Android 11+) or "USB -> Wi-Fi".
3. Select the device and click "Start mirroring".
   Audio forwarding needs Android 11+, the camera feature needs Android 12+.

IPHONE / IPAD
1. PC and iPhone on the same Wi-Fi network.
2. In MirrorHub, tab "iPhone / iPad": click "Start receiver". The first time it offers
   to allow the receiver in the Windows firewall: click Yes and accept the admin prompt.
   Your network settings are not changed. Updates keep the same receiver path, so this is needed only once.
3. On the iPhone: Control Center -> Screen Mirroring -> MirrorHub.
   On public Wi-Fi (cafe, hotel) the iPhone asks for a PIN the first time: MirrorHub shows it.

PROBLEMS?
Click "Copy log" (bottom right) and paste it in a message to the developer.

Settings and the log are stored in %AppData%\MirrorHub. More: https://github.com/MaRCoilBRaZ/MirrorHub
