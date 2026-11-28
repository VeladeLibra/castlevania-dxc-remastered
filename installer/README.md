# Windows installer shortcut helper

This source-only helper can be incorporated into an existing Windows installer
after all installation steps have completed successfully. It does not install or
launch a game, include game assets, modify saves, or alter game unlocks.

## Integration

Compile DesktopShortcut.cs together with the installer. Call the helper from
the non-elevated installing user's context, at the end of a successful install:

    DesktopShortcut.Create(installDirectory, "Jogar.exe", "My Application");

Use the actual installed main launcher and desired shortcut name. The helper
validates the target, sets the working directory and executable icon, and creates
a single desktop .lnk with no launch arguments. It does not replace an unrelated
shortcut. Report failures to the installer UI rather than silently hiding them.
Do not create a separate shortcut that bypasses an application's existing menu.

## Test

In a Windows command prompt with .NET Framework C# compiler available:

    %WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /target:exe /out:%TEMP%\ShortcutTest.exe DesktopShortcut.cs DesktopShortcutTest.cs
    %TEMP%\ShortcutTest.exe

The test uses temporary directories and a dummy executable. It checks target,
working directory, empty arguments, repeatability, existing-link protection and
missing-target handling. It never changes the actual desktop. It is not a
clean-install test of any game.

License: GPL-2.0-or-later (see ../LICENSE).
## ISO-based setup framework (source only)

InstallTransaction.cs and IsoSetupForm.cs provide reusable Windows setup
infrastructure: an ISO file selector, a new destination folder, background
preparation, staged commit, rollback of failed preparation, and one desktop
shortcut to the main launcher. No private path or prepared content is required
by the framework itself. The setup form cannot be instantiated without a
trusted preparation delegate.

A complete product must supply its own verified PrepareFromIso implementation
and validate the exact input image and generated output. The included ISO9660
check is only a format sanity check, not a proof of authenticity or ownership.
The delegate must use only the player's original files and legitimately
redistributable materials, validate its own outputs and report failures. The
framework does not decrypt, extract, generate or include any game assets or
game executables. It does not implement unlocks or a second shortcut.

There is deliberately no standalone setup executable in this source bundle.
The test uses a synthetic ISO descriptor and a dummy launcher; it is NOT a
game installation or RecompLauncher integration.

To compile and test the transaction in Windows cmd from the installer folder:

    %WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /target:exe /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /out:%TEMP%\TransactionTest.exe DesktopShortcut.cs InstallTransaction.cs IsoSetupForm.cs SetupTransactionTest.cs
    %TEMP%\TransactionTest.exe

To compile the reusable framework as a library:

    %WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /target:library /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /out:SetupFramework.dll DesktopShortcut.cs InstallTransaction.cs IsoSetupForm.cs

License: GPL-2.0-or-later.
## Optional trusted original-media check

MediaVerification.cs provides an in-process wrapper around a verified
preparation delegate using independently trusted expected size and SHA-1 or
SHA-256. A mismatch prevents preparation and the installation transaction
removes its temporary stage. MediaVerificationTest.cs exercises the complete
transaction with a synthetic ISO, dummy launcher and temporary shortcut.
It does not install or reproduce a commercial game.

## Tested external preparation adapter
PreparationProcess.cs connects a trusted, already-installed preparation EXE
to InstallTransaction with the following contract:
    approved-preparer.exe --input "<original ISO>" --output "<empty stage>"
The process runs without a shell, receives quoted absolute paths, reports
standard output as status, checks the exit status and times out. The direct
child is terminated on timeout; the trusted preparer must finish and clean
up any workers before returning and must not leave background descendants.
The installation transaction commits only if the expected launcher exists.
Optionally wrap the adapter with MediaVerification before executing it.
Example (host code, not a standalone installer):
    var runner = new PreparationProcess(approvedAbsoluteExe, TimeSpan.FromHours(2));
    var prep = verifier.Wrap(runner.AsDelegate());
    // Pass prep to IsoSetupForm or InstallTransaction.
The program must already be independently trusted and provide a verified
preparation implementation. No actual game preparer is included.

To run the synthetic tests from the installer folder:
    %WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /target:exe /out:%TEMP%\PrepProcessTest.exe DesktopShortcut.cs InstallTransaction.cs MediaVerification.cs PreparationProcess.cs PreparationProcessTest.cs
    %TEMP%\PrepProcessTest.exe
