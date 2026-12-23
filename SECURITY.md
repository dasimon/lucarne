# Security Policy

## Supported versions

Lucarne is pre-1.0. There are no maintained release branches: only the current
`main` receives fixes. Report against the latest commit on `main`.

## How credentials are stored

Credentials live in the SQLite database at
`%APPDATA%\Lucarne\connections.db`. Each credential row holds a `UserName`, an
encrypted secret blob, and 32 bytes of entropy.

- The secret is encrypted with **Windows DPAPI**, `DataProtectionScope.CurrentUser`
  (`ProtectedData.Protect`). The key material is derived from your Windows user
  profile and is held by Windows, not by Lucarne.
- A **32-byte entropy value** is drawn from `RandomNumberGenerator` and passed to
  DPAPI as the optional entropy. It is regenerated on **every save**, and stored
  next to the blob. It does not replace DPAPI, it adds to it: two credentials
  sharing the same password produce different blobs.
- **There is no encryption key in the binary.** Lucarne ships no secret of its
  own, so a stolen copy of the executable grants nothing.
- **The secret never exists as a managed string.** On save it is read from the
  WPF `PasswordBox` as a `SecureString`, converted to a native `BSTR`, and handed
  to the vault; on connect it goes DPAPI blob → UTF-8 bytes → native `BSTR`, which
  is *lent* to the Remote Desktop control for the duration of one call and then
  zeroed and freed in a `finally`. Every intermediate `byte[]`/`char[]` is cleared
  with `CryptographicOperations.ZeroMemory` or `Array.Clear`.
  `ICredentialVault` exposes no member that accepts or returns a `string` for a
  secret — the API is `Seal(Credential, nint)` and `UseSecret(Credential, Action<nint>)`.
  Source: `src/Lucarne.Core/Security/`.
- Log files (`%APPDATA%\Lucarne\logs\`) never hold a secret. They do hold connection
  names, host names, user names and UPNs, and RDP error codes with their text — the things a
  support conversation needs. The file rolls to `probe-l0.log.1` past 1 MB, so at most two exist.

## Server identity

The Remote Desktop control verifies the server's certificate according to its
`AuthenticationLevel`, and **left to itself that level is 0** — no authentication of the server,
measured on 2026-09-05. Lucarne therefore sets it on every connection: 2 by default, "attempt
authentication and prompt on failure", the same as `mstsc.exe`; 1, "required", or 0, "none", only
when the user chose so in the editor. NLA (CredSSP) is always on.

Import treats a `.rdp` file as untrusted input, since one can arrive by mail: it does not carry
over `authentication level:i:0` nor `drivestoredirect`, and says so in the preview. Either can
still be turned on in the editor, for a server that needs it.

What this is not: certificate pinning. The interop cannot honour it — the generated assembly
exposes no member that hands out the server certificate (the `[R5]` probe at every launch records
that). The database used to carry an `AcceptedCertThumbprint` column reserved for it, which nothing
ever read or wrote; schema V6 drops it. The control's own warning dialog is the only
server-identity check, and a user who clicks through it has accepted the server for that session.

## Secrets Lucarne deliberately does not hold

Two things a user might reasonably expect to find in the vault are not there, and the
reasoning is the same in both cases: Windows already holds them, and a second copy would
be a second thing to lose.

- **A web-account (Entra) token.** A connection with *Use web account* authenticates
  through the Windows account broker; the token never passes through Lucarne. What
  the connection may carry is a UPN — an account *name*, handed to the control as a hint.
  A credential attached to such a connection is ignored on connect: no domain and no
  password reach the control.
- **A VPN profile's password.** Lucarne stores the profile's *name*, nothing else.
  Raising a tunnel calls `RasDial` with the credential the user saved in the Windows
  profile — and Windows does not hand that password out. `RasGetCredentials` returns a
  *handle* to it (sixteen asterisks, per its documentation), which `RasDial` exchanges
  for the real secret internally. The handle is all that ever exists in Lucarne's
  memory; the buffer holding it is zeroed before and after use, and the probe log records
  outcomes and RAS codes only. A profile with **no** saved credential is not dialled at
  all, because dialling would mean asking for a password Lucarne has promised never to
  want.

## Configuration files

*Export the configuration* writes no secret: a credential leaves as its label, user name
and domain, and its DPAPI blob and entropy are never read for it. The file does hold host
names, ports, user names, UPNs, VPN profile names and connection notes — a map of what
you connect to. Keep it where you would keep that list.

Import treats a configuration file as untrusted input, like a `.rdp` file: it attaches no
local credential to the connections it adds, even when the file names one by its exact
label, and does not carry over server authentication turned off, drive sharing or
*Raise it without asking*. The confirmation, shown before anything is written, lists the
credentials the file named and counts the connections that lose such a setting.

## Threat model — what this covers

- **The database file taken on its own.** `connections.db` copied to another
  machine, or read by another user, is unusable: DPAPI CurrentUser blobs cannot be
  decrypted outside your Windows profile.
- **Backups.** Same reasoning — a file-level backup of `%APPDATA%` carries no
  usable secret.
- **Other Windows accounts on the same machine.** A different (non-administrator)
  user cannot decrypt your blobs, even with read access to the file.

## What this does NOT cover

These limits are stated rather than left implicit.

- **Malware running inside your unlocked Windows session.** Code running as you
  can call `ProtectedData.Unprotect` exactly as Lucarne does. No local
  credential store protects against this — not Lucarne's, not any other.
- **Local administrators**, who can act on your profile and your processes.
- **Access to the process memory.** While a session is being opened, the secret is
  in memory in cleartext. The zeroing above shortens that window, it does not
  remove it.
- **The Remote Desktop control necessarily receives the plaintext password**, as
  any RDP client must, in order to authenticate to the remote host. Once handed
  over, the secret is under Microsoft's `mstscax` control, not ours.
- **A VPN profile whose credential Windows has saved can be dialled by anything
  running as you** — that is what saving it means, and it is true of `rasdial`, of the
  network flyout, and of Lucarne alike. Lucarne adds no capability here: it asks
  Windows to use a credential Windows already agreed to reuse, and only when the user
  answers a dialog or has ticked *Raise it without asking* on that connection. Even then it
  dials only on a connect, a reconnect or a workspace the user started, never from the
  retry loop, and every such dial is written to `probe-l0.log`. The box is stored in
  `connections.db` beside the profile name: anyone able to write that file could tick it,
  which lets them raise a tunnel you could already raise — nothing more.

## Other notes

**Low-level keyboard hook.** Lucarne installs a process-wide low-level keyboard
hook (`SetWindowsHookEx` with `WH_KEYBOARD_LL`). This is required, not optional:
when the Remote Desktop ActiveX control has focus it consumes keystrokes before
they reach the application's message loop, so thread-scoped mechanisms never see
them, and application shortcuts (`Ctrl+K`, `Ctrl+Tab`) would be impossible.

What the hook does: for each key-down event, while our own process owns the
foreground window, it reads the virtual-key code and decides whether that one key
is an application shortcut to swallow. What it does not do: it does not record,
store, buffer, or transmit keystrokes; keys that are not application shortcuts are
passed on untouched via `CallNextHookEx`. Source:
`src/Lucarne.App/Rdp/ShortcutInterceptor.cs`.

A security policy (EDR, GPO) may forbid installing such a hook. Lucarne then
runs without application shortcuts while the remote session has focus; the control's
own `Ctrl+Alt+Left` / `Ctrl+Alt+Right` still returns focus to the application.

## Reporting a vulnerability

Use **GitHub private vulnerability reporting** on the repository:
<https://github.com/dasimon/lucarne/security/advisories/new>.

Please do **not** open a public issue for a security bug. Include the affected
commit, what you observed, and how to reproduce it. This is a spare-time project:
expect an acknowledgement within a few days rather than within hours.
