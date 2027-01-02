# Lucarne

A keyboard-first Remote Desktop (RDP) connection manager for Windows 10/11.
Tabs, sessions you can pull out into their own window, groups, fuzzy search, a `Ctrl+K`
command palette, import from `.rdp` files and from the machines `mstsc` remembers, and a
credential vault backed by Windows DPAPI — built on the native Remote Desktop ActiveX
control, so the RDP protocol itself is Microsoft's, not ours. The interface is available
in English and French.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/images/main-window-dark.png">
  <img src="docs/images/main-window-light.png" width="900" alt="Lucarne: workspaces, favorites and groups on the left, three session tabs on the right, one of them counting down to its next reconnection attempt">
</picture>

*The servers in these pictures are invented.*

Lucarne was formerly called RemoteDeck. It is not affiliated with remotedeckapp.com.

> See [`CHANGELOG.md`](CHANGELOG.md) for what each release contains.
>
> Automated tests cover `Lucarne.Core` and the repository's own conventions. The
> WPF layer has no test project, so what you see on screen is verified by hand against
> [`docs/manual-checklist.md`](docs/manual-checklist.md) — read that list before
> trusting a feature in production.

## Install

Download `Lucarne.exe` from the
[latest release](https://github.com/dasimon/lucarne/releases/latest) and run it. It is one
self-contained file for 64-bit Windows 10 20H2+ or Windows 11: no installer, and no .NET to
install first. It is not code-signed, so Windows warns on first launch:
[SmartScreen](#smartscreen) says what to check before running it. Later versions are offered
[from inside Lucarne](#built-in-update).

## Build

Building needs the .NET 10 SDK, and one tool from the Windows SDK, described below.

    dotnet build Lucarne.sln
    dotnet run --project tests/Lucarne.Core.Tests

**Not `dotnet test`.** The test project runs on xUnit v3, which builds it as a
*Microsoft.Testing.Platform* application — an executable that runs its own tests, with no
external runner. Running it is the documented way, and there is only one test project, so
the line above replaces the solution-wide invocation exactly.

`dotnet test` additionally does not work here: on .NET SDK 10.0.400 with
Microsoft.Testing.Platform 2.3.3 it passes `--server` with no value, the test application
rejects it, and the run ends with exit code 5 and zero tests. `global.json` already declares
the MTP runner, so if a later SDK fixes that integration, `dotnet test` starts working with
no change to this repository.

Lucarne talks to the Remote Desktop ActiveX control through a COM interop
assembly that is **generated at build time** and never committed: the build runs
`TlbImp.exe` over `%SystemRoot%\System32\mstscax.dll` and drops
`Interop.MSTSCLib.dll` into `obj/`. `TlbImp.exe` ships with the Windows SDK, so you
need the **Windows SDK or the .NET Framework 4.8 Developer Pack** installed in
addition to the .NET 10 SDK. (A plain `<COMReference>` would be the idiomatic way
to express this, but its MSBuild task exists only in .NET Framework MSBuild and
fails under `dotnet build` with `error MSB4803`.) The build looks for the tool
under `%ProgramFiles(x86)%\Microsoft SDKs\Windows\v10.0A\bin\NETFX 4.8 Tools`;
if yours lives elsewhere, point at it explicitly:

    dotnet build Lucarne.sln -p:TlbImpPath="C:\path\to\TlbImp.exe"

## Usage

### First launch

Lucarne creates `%APPDATA%\Lucarne\` on first start and opens on an empty
connection pane.

1. Press `Ctrl+N` and fill in at least a name and a host. Everything else —
   port, group, display mode, redirections — has a working default.
2. To connect without being prompted for a password, create a credential first
   (*Manage credentials*), then pick it in the connection editor. A connection
   with no credential still works: the Remote Desktop control raises its own
   CredSSP prompt.
3. Select a connection and press `Enter`.

Already using Remote Desktop Connection? Skip step 1 and **import** what you have —
see below.

### Command palette

`Ctrl+K` opens a palette over everything, including a live remote desktop; so does the list
button in the session bar, next to the diagnostics and credentials ones. Type a
couple of letters and press `Enter`.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/images/command-palette-dark.png">
  <img src="docs/images/command-palette-light.png" width="560" alt="The command palette with “sql” typed: two connections, a workspace and two open sessions match">
</picture>

One list holds four kinds of entry:

- **Commands** — *New connection*, *Import connections…*, *Export the configuration…*,
  *Import a configuration…*, *Manage credentials…*, *About Lucarne*, *Toggle connection
  pane*, *Close current session*, *Reconnect current tab*, and — depending on where you
  opened the palette from — *Detach current session* or *Reattach this session to the main
  window*. With a connection selected in the pane: *Duplicate*, *Edit* and *Delete
  connection*. The two settings are here too: *Reopen last session at startup* and *Check
  for updates automatically*.
- **Workspaces** — save the open sessions as one, then open, update or delete it.
- **Open sessions** — jump straight to a session you already have.
- **Every saved connection** — including the ones the search box is currently
  filtering out. Choosing one connects it, or brings its tab forward if it is
  already open.

Matching is fuzzy and ignores case and accents, and the characters your query hit are
highlighted. `↑`/`↓` move, `Enter` runs, `Escape` closes, a single click on a row runs
it, and clicking outside closes the palette.

### Importing existing connections

*Import connections…* (from the palette) reads two sources:

- **A folder of `.rdp` files** — every file with a `full address` becomes a proposed
  connection: host and port, user name, domain, resolution, clipboard, printer, drive,
  audio and WebAuthn redirection (`redirectwebauthn`, on when the file says nothing, as
  in Remote Desktop Connection), server authentication level. Anything Lucarne does not map
  is counted and reported as `n unsupported entries ignored`, never guessed.
- **The machines `mstsc` remembers** — `HKCU\Software\Microsoft\Terminal Server
  Client\Servers`. Those carry a host name and sometimes a user name, nothing else.

Nothing is written until you click *Import*. Each proposed row is dated against what
you already have, on host and port: **New** (ticked), **Already imported** (unticked,
and it names the connection it matches) or **Duplicate of …** for a repeat inside the
same batch. That status is advice, not a veto — tick a duplicate deliberately and it
is imported.

**No password is ever imported, and no credential is ever created.** The encrypted
blob in an `.rdp` file belongs to another Windows profile and is discarded without
being read. A user name found in a source is shown to you in the preview and is *not*
written into the connection — create the credential yourself and pick it in the
editor.

### Moving your configuration to another machine

`Ctrl+K` → *Export the configuration…* writes one `.json` file: every connection with its
group and options, the workspaces, and the credentials **without their passwords** — a
label, a user name and a domain. Window positions and the other entries of
`settings.json` stay behind: they describe this machine's screens.

`Ctrl+K` → *Import a configuration…* reads such a file and says what it would do before
doing anything: how many connections and workspaces are new, how many are already here
and left as they are, which credentials the new ones used, and how many carry a setting
the import leaves out. Then:

- a connection already present — same name, host and port — is not added again, so
  importing the same file twice adds nothing;
- a workspace whose name is taken is left alone, never replaced;
- **no credential is attached**, even when one here has the same label: a file can come
  from anyone, and it must not decide which host receives a saved password. Check each
  new connection's address, then assign its credential in the editor. Passwords do not
  travel either (Windows seals each one to the account and machine that saved it);
- server authentication turned off, every drive shared and *Raise it without asking* are
  not imported. Turn them back on in the editor, for the connections that need them.

### Signing in with a web account (Entra)

Tick **Use web account (experimental)** on a connection and the session authenticates against Entra ID
instead of with a user name and password, the way `mstsc.exe` does. A credential
attached to such a connection is ignored: no domain and no password reach the control.

The optional **Account (UPN)** field beside it names *which* account. It is handed over
as a hint and nothing more, and it earns its place when Windows has no account cached
yet, or has several and one has to be chosen. Once Windows knows your account the
sign-in is silent whether the field is filled or not — it is the Windows account broker,
not Lucarne, that holds the token, and Lucarne never sees it.

Importing a `.rdp` file with `enablerdsaadauth:i:1` fills the field from the UPN Remote
Desktop Connection remembers for that host.

### WebAuthn redirection

When a page in the remote session asks for a passkey, *WebAuthn (Windows Hello or security
keys)* has this PC answer: Windows Hello, a security key plugged in here, or a QR code shown
here for a phone nearby. It is in the connection editor under *Redirections* and is on by
default, as in Remote Desktop Connection, including for connections saved before it existed.
Turn it off and the request stays on the remote PC.

The Remote Desktop control has no setting for this. Lucarne does what `mstsc` does and asks
the control to load `WebAuthn.dll` from the Windows system folder, a use Microsoft does not
document. If Windows refuses it, or the DLL is absent, the log says so under `[webauthn]` and
the session connects without it. The remote machine's *Do not allow WebAuthn redirection*
policy still applies.

### Connections behind a VPN

A connection can name the Windows VPN profile it needs. Before opening the session
Lucarne checks whether that tunnel is up, and if it is not it says so and offers to
raise it — rather than letting the connection fail with a cryptic error about a host it
cannot find. The profile field is a drop-down you can also type into: it lists the
profiles the machine knows, and a name it does not offer still works.

Saying yes raises the tunnel **silently** — no console window, nothing to dismiss — and
the session opens by itself once it is really up. A connection attempt alone is not
consent to change your machine's network state, so the question is the default.

Tick **Raise it without asking** under the profile and that connection skips the
question: the tunnel goes up as soon as you connect, reconnect or open a workspace, with
a notice naming it. The box is off for every connection until you tick it, and it covers
only what you start. A session whose tunnel drops mid-way **still stops** rather than
bringing the tunnel back behind your back — it may have been taken down on purpose.

**The pane shows the tunnel before you connect.** A connection that names a profile carries a
small *VPN* tag: muted while the tunnel is up, and in the warning colour with a warning sign
while it is down; hover it for the profile's name. It follows the tunnel as Windows reports it —
cut or raise the VPN from anywhere and the tag changes within a few seconds, with no polling.

**It stores no VPN secret and never will.** It dials with the credential you saved in
the Windows profile itself. Windows does not hand that password out — it returns a
handle to it, and the handle is all Lucarne ever holds. A profile with nothing saved
is therefore not dialled at all: connect it once from Windows with *Remember my sign-in
info* ticked, and Lucarne can raise it from then on.

Opening a **workspace** never asks. Its sessions open in series, and stopping that series
on a question would turn one dialog into six: a connection with the box ticked has its
tunnel raised first, any other opens as it always did.

### Sessions

Each connection you open gets its **own tab**, and every session stays live in the
background: switching tabs never disconnects anything. A connection has at most one
tab — connecting it again just brings its tab forward. The dot on each tab is its
state: green connected, amber reconnecting, red failed.

Close a tab with `Ctrl+W`, the cross, or a middle-click. Closing the window closes
every session properly first — the app waits for the servers to acknowledge, so
sessions are left *disconnected*, never as zombies.

**Detached windows — one session per monitor.** A session can leave the tab strip and
live in its own window. **Double-click a tab**, or **drag it more than 40 px downwards**
out of the strip, and it becomes a window under your cursor; `Ctrl+Shift+D` and the palette
(*Detach current session*) do the same thing without the mouse. To bring it back,
**double-click the window's caption strip**, drag that strip onto the tab strip — a drop
band lights up — or use its **Reattach** button, `Ctrl+Shift+D`, or the palette. Nothing
reconnects on the way:
moving a session between the main window and its own window is a re-parenting, not a new
connection, so the desktop you were looking at is still there.

A detached session is still one of your sessions — it is in the command palette and in
the session count, it just is not in the visible strip. The window's **cross closes the
session**, the same way `Ctrl+W` does; and closing the main window closes the
application, detached windows included, still waiting for each server to acknowledge
(5 seconds per session, 30 overall).

**Full screen.** `F11`, `Ctrl+Alt+Pause`, or the button in the caption strip puts a
detached window in full screen on the monitor it sits on: the caption strip and the
InfoBar go away and the remote desktop is edge to edge. Two windows on two monitors give
you two full-screen remote desktops at once.

Move the pointer to the top of the screen and a **connection bar** slides in, the way
`mstsc`'s does: the session's name and host, *Reattach*, *Leave full screen*, and a cross.
It also stays up for three seconds when full screen is entered, so two sessions on two
monitors say which is which. The bar is a window of its own, floating over the remote
desktop — it never takes a pixel from the session, which matters in *Dynamic* mode, where
shrinking the surface would renegotiate the remote resolution and make the picture jump
every time you brushed the top edge.

**The other sessions are on that bar too**, one chip each, with their status dot. Click one
and you go straight to it — a detached session is brought forward in its own window,
keeping the full screen it was in; a docked one is activated and the main window raised.
The session you came from stays exactly as it was, full screen and connected: this is
navigation, not a move, so nothing is re-parented and nothing reconnects. With a single
session open, no chips appear.

The window **leaves full screen on its own the moment the session stops being connected**,
so the reason, *Reconnect* and *Copy diagnostics* are on screen when they matter. After a
reconnection it stays windowed; press `F11` when you want it back. Full screen can only be
entered on a connected session.

Where a detached window was — position, size and whether it was full screen — is
remembered per connection in `settings.json`, and reapplied the next time you detach that
connection. A window that was minimised is not recorded. If the monitor it was on is
gone, the window is placed on one that is actually connected rather than off-screen.
On a desktop mixing display scaling factors the placement is approximate: screen
coordinates are converted with the main window's DPI scale, so what is guaranteed is a
window you can reach, not pixel accuracy.

**Workspaces.** A workspace is a named set of the sessions you already have open —
arranged, detached, full screen — so the whole thing comes back with one command
instead of by hand every morning. Open the palette (`Ctrl+K`) → *Save layout as…*,
give it a name, and leave *Connect the sessions when the workspace opens* ticked unless
you only want the windows placed, not connected. There is no separate editor for a workspace: saving
over an existing name replaces it, after a confirmation, and that replacement is how
a workspace changes.

Open one from the palette, *Open workspace "PROD"*. **Opening a workspace never
closes anything.** A connection that is not running yet is opened; one that already
is stays connected and is only moved to where the workspace remembers it — nothing
reconnects. Open two workspaces in a row and the screen can end up holding more
sessions than either one describes on its own: that is the trade Lucarne makes so
that opening a workspace can never end a live session behind your back.

Its connections open **one after another, not all at once** — six RDP negotiations
fired together on a network that has only just come up produce six failures that are
nobody's fault. A failure stays with its own session: it shows its own reason, with
*Reconnect* and *Copy diagnostics*, exactly as a connection opened by hand would, and
the rest keep opening. A refused password inside a workspace is still never retried.

*One after another* means the next connection is not even issued until the previous
session has answered — connected, dropped or failed. A machine that answers nothing at
all holds the workspace for five seconds, the same budget a session gets to answer the
close protocol, and then the next one starts anyway. So a six-machine workspace takes
longer to be complete than firing six connections at once would: that wait is what is
being bought.

One limitation worth knowing, and it only concerns a session that is **already** full
screen: a workspace that wants it full screen leaves it where it is rather than moving
it to the monitor it recorded. Doing it properly would mean leaving full screen, moving
the window, and re-entering full screen: two full-screen transitions and two
remote-resolution renegotiations just to relocate a picture that is already on screen.
Mounting the same workspace on a machine that is not running yet is unaffected — the
session is opened, detached to the recorded rectangle, and put full screen there as soon
as it is connected. So opening "INCIDENT" puts its full-screen session on the recorded
monitor whenever it opens that session itself; when that session is already full screen
on another monitor, it stays there, still connected and untouched.

Deleting a connection removes it from every workspace that lists it; deleting a
workspace removes only the workspace, never the connections it names — both ask for
confirmation first. A workspace whose connections have all been deleted this way
stays listed, since it is still the name you chose, but opening it shows "Nothing to
open" instead of doing anything.

Workspaces live in `connections.db`, alongside your connections. Separately, a
setting — **off by default**, toggled from the palette — snapshots the sessions you
had open at a clean shutdown and reopens them the next time Lucarne starts;
launching the app must never connect to anything you did not ask for, which is why it
starts off. Killing the process instead of closing normally leaves the previous
snapshot alone rather than replacing it with nothing. That snapshot lives in
`settings.json`, not in a workspace.

**Automatic reconnection.** When a session drops on a network failure — a timeout or
a lost socket — Lucarne reconnects on its own: five attempts, waiting 2 s, 5 s,
10 s, 30 s then 60 s, with a visible countdown you can cancel at any time. It
deliberately does **not** retry anything else: a refused password is never retried
(that is how an Active Directory account gets locked out), and neither is an
unresolvable host name, a certificate failure or a licensing failure. Those stop at
the first attempt with the reason spelled out, a *Reconnect* button and *Copy
diagnostics*.

**A server that restarts.** When the server itself ends the session to restart, Lucarne
waits for it instead: the tab says since when, and a Windows notification tells you once
Remote Desktop has answered for a whole minute. A click on the notification, or on its
icon next to the clock, opens the session; nothing reopens by itself. Still no answer
after 30 minutes, and you are told that too, once. The wait sends no credential, pauses
while the VPN the connection needs is down, and ends after a day, with *Stop waiting*, or
when Lucarne closes. A server that is shut down is not waited for.

**Dynamic resolution.** Connections in *Dynamic* display mode resize the remote
desktop to match the window: resize or maximise, and after a short pause the remote
resolution follows, sharp, instead of being stretched. Against a server that refuses
it, the session falls back to scaling the image and says so in the log.

**All monitors.** A connection in *All monitors* display mode gives its session every local
monitor, as `mstsc /multimon` does: the remote desktop sees one monitor per local one, with the
same layout, so a maximized window fills one monitor. It opens detached, in full screen over every
monitor, once the remote desktop is up. The layout is fixed at connection time: a monitor plugged in
or out during the session counts from the next connection. Out of full screen the whole desktop is
shown shrunk into the window. Monitors at different scaling factors are not handled. A `.rdp` file
with `use multimon:i:1` imports in this mode.

Connections, credentials and workspaces live in `%APPDATA%\Lucarne\connections.db`.
Before a version of Lucarne upgrades that file to a newer schema, it copies it to
`connections.v<old version>.bak` beside it — the way back, since an older Lucarne refuses a
database a newer one has upgraded. To go back, close Lucarne and copy the `.bak` over
`connections.db`. If the copy cannot be written, the upgrade does not happen: the connection pane
stays unavailable for that run and says why, and the file is left exactly as it was.
Window and pane layout — pane width, collapsed state, window size and position, where
each detached session window was, and the last-session-restore switch and its snapshot
— lives beside it in **`%APPDATA%\Lucarne\settings.json`**, deliberately outside the
migrated database. Deleting that file only costs you the layout, plus the restore
switch reverting to off and its snapshot disappearing with it: nothing in it is content
you composed or a secret, and the app falls back to its defaults without complaining.

### Keyboard

| Shortcut | Action | Works while the remote desktop has focus |
|---|---|---|
| `Ctrl+K` | Command palette — connections, open tabs and commands in one list | **yes** |
| `Ctrl+Tab` / `Ctrl+Shift+Tab` | Next / previous session tab (cycles; the session you leave stays connected) | **yes** |
| `Ctrl+W` | Close the active session tab — or, in a detached window, that session. From inside a connected remote desktop, press it twice within 3 seconds: once is too easy to type for the remote browser or editor | **yes** |
| `Ctrl+Shift+D` | Detach the active session into its own window — or reattach it, pressed from the detached window | **yes** |
| `Ctrl+B` | Collapse or restore the connection pane | **yes** |
| `F11` / `Ctrl+Alt+Pause` | Full screen on and off, in a detached window | **yes** |
| `Ctrl+N` | New connection | no — goes to the remote session |
| `Ctrl+F` | Focus the search box (expands the pane if it is collapsed) | no — goes to the remote session |
| `Enter` | Connect the selected connection | no |
| `F2` | Edit the selected connection | no |
| `Delete` | Delete the selected connection — press twice; the first press only arms it, and the confirmation expires after 5 seconds | no |

**Lucarne inside a Lucarne.** When the remote machine runs Lucarne too — a jump
host, an admin workstation — the shortcuts marked *yes* above are caught by the Lucarne
you are sitting at and never reach the one over there. Tick *Send Lucarne's shortcuts to
this remote desktop* in that connection's editor (*Advanced*): while its remote desktop has
the keyboard, they all go through to it, except `Ctrl+Alt+Pause`, which stays here as the
way out of full screen.

Shortcuts go to the **active window**. In a detached session window, `Ctrl+W` closes that
session, `Ctrl+K` opens the palette over it, `Ctrl+Shift+D` reattaches it and `F11`
toggles its full screen; `Ctrl+Tab`, `Ctrl+Shift+Tab` and `Ctrl+B` have nothing to act on
there, so they are left to the remote desktop instead of being swallowed.

**Mouse.** A **double-click** on a connection connects it — the primary action, the same one
`Enter` runs, and the same convention every other connection manager follows. On a connection
that already has a tab it brings that tab forward, and reconnects it when its session has ended
or failed — through the same VPN check as a first connect. Configuring a
connection is the *secondary* action, so it lives where Windows has always put it: **right-click
→ Edit…**. The row menu also carries *Connect*, *Duplicate…*, a *Favorite* toggle, and *Delete* —
which arms the same two-step confirmation the `Delete` key does, rather than deleting outright.
*Duplicate…* opens the editor on a copy named *… (copy)*, with every setting and the same
credential, but not the favourite star; nothing is saved until you press Save. The palette offers
it too while a connection is selected. Right-click
in the empty space below the last row instead and you get *New connection* and *Import
connections…*, the two actions that need nothing selected.

Right-clicking a row **selects it first**. The menu always acts on what you aimed at, never on
whatever was selected before.

Search is fuzzy and ignores case and accents; it matches on name, host and group
name, sorts favorites first, and highlights the characters your query hit.

**Which shortcuts cross into a session, and why.** A remote session is another
computer, and its applications own your muscle memory there. So Lucarne takes only
the keys that act **on the session itself or on its own window chrome** — switch,
close, detach, full screen, the pane, and the palette that gets you out of any of it.
The keys that act on the **connection list** are left alone: `Ctrl+N`, `Ctrl+F`, `F2`,
`Delete` and `Enter` reach the remote application, because pressing `Ctrl+F` in a
remote editor should find text there, not focus a search box hidden behind the
session. They work whenever Lucarne's own interface has the keyboard — the pane,
the search box, a dialog. To reach a connection from inside a session, use `Ctrl+K`,
which always opens the palette.

Only the first group is taken by the low-level keyboard hook, which is the one
mechanism that sees a key while the remote desktop has focus.

**Shortcuts and text fields.** So that typing never feels broken, `Ctrl+Tab`,
`Ctrl+Shift+Tab`, `Ctrl+W` and `Ctrl+B` are **left to the text field that has the
keyboard focus** — a text box, a password box or an editable combo box. Everywhere
else they do what the table says. `Ctrl+K` is the exception: it always opens the
palette, from inside a text field included.

If a security policy blocks the low-level keyboard hook, application shortcuts
cannot be intercepted while the remote desktop has focus. `Ctrl+Alt+Left` /
`Ctrl+Alt+Right` still hand the focus back to Lucarne — the control raises
that one itself, hook or no hook.

### Language

The interface ships in **English and French** and follows your Windows display
language — there is nothing to configure. To check the other one without changing
Windows, set `LUCARNE_UI_CULTURE` before starting (`en-US`, `fr-FR`); an
unrecognised value is ignored and the system language is kept.

Two things stay in English whatever the interface language: the log file, which is
meant for diagnosis and bug reports, and the disconnect reasons and validation
messages, which come from the core library. A French interface therefore shows a
French sentence around an English reason. Translating them is a v2 job.

### Settings, and where they are not

Lucarne has **no settings window**. Almost everything it remembers is set by using
it — the pane's width by dragging its edge, whether it is collapsed by `Ctrl+B`, the
window's size and position by moving it — and comes back because it was observed, not
because it was configured.

Two settings are not like that, and both are switched from the palette (`Ctrl+K`):

- ***Reopen last session at startup***, off until you turn it on. It has no other surface,
  so the application says so at every launch it is on, and whether it reopened anything.
- ***Check for updates automatically***, on until you turn it off; see
  [Built-in update](#built-in-update).

Three timings are **fixed and not configurable**: the reconnection schedule (five
attempts, 2 s, 5 s, 10 s, 30 s, 60 s), the close protocol's budget (5 s per session,
30 s overall), and how long opening a workspace waits for one session before starting
the next (5 s). If one of them turns out to be wrong for a real network, that is when a
settings window earns its place — not before.

### Environment variables

Both are diagnostic tools rather than configuration, and neither is needed for ordinary
use.

| Variable | Effect |
|---|---|
| `LUCARNE_UI_CULTURE` | Forces the interface language for one run (`en-US`, `fr-FR`). Unrecognised values are ignored and the Windows display language is kept. |
| `LUCARNE_PROBE_SHORTCUTS` | Selects which of the four keyboard-interception mechanisms is used. |

`LUCARNE_PROBE_SHORTCUTS` is a leftover from the lot 0 probe and should normally be
left unset. Its default, `LowLevelKeyboardHook`, is the **only** mechanism the probe
found to intercept anything while the remote desktop holds the keyboard; the three
thread-scoped alternatives arm without error and then see no keystrokes at all. Setting
it to one of those is a way to silently lose every application shortcut. An unknown
value falls back to the default and says so in the log.

## Credentials

A credential (user name, optional domain, password) is saved once and reused by
any number of connections. The password is encrypted with Windows DPAPI in
`CurrentUser` scope, with 32 bytes of per-credential entropy regenerated on every
save, and stored as a blob in `%APPDATA%\Lucarne\connections.db`. It never
exists as a managed string: it is lent to the Remote Desktop control as a native
`BSTR` for the duration of one call, then zeroed.

Two secrets Lucarne deliberately does **not** keep. A web-account session's token
belongs to the Windows account broker — Lucarne passes a UPN as a hint and nothing
else. A VPN profile's password belongs to the Windows profile — when Lucarne raises a
tunnel it dials with the *handle* Windows returns in place of that password, sixteen
asterisks exchanged for the real secret inside Windows. Neither ever reaches
`connections.db`, and neither is ever asked for.

## Security

Lucarne stores credentials encrypted with Windows DPAPI, bound to your
Windows user session. See [`SECURITY.md`](SECURITY.md) for the threat model —
including what DPAPI does **not** protect against.

## SmartScreen

Release binaries are not code-signed. Windows SmartScreen will warn on first
launch: choose *More info* → *Run anyway*. Signing will be reconsidered once
the project has users.

What you can check instead, before running it. Each release carries a `SHA256SUMS`
file beside the executable:

    (Get-FileHash Lucarne.exe -Algorithm SHA256).Hash

and a provenance attestation, which proves the file was built by this repository's
release workflow from the tagged commit:

    gh attestation verify Lucarne.exe --repo dasimon/lucarne

### Built-in update

Lucarne can look for a newer release itself, so that an unsigned executable does not
have to be fetched and checked by hand each time. It talks to GitHub, and only GitHub.

- **What it asks.** Ten seconds after the window opens, then every hour, it reads the
  latest release of `dasimon/lucarne` from the GitHub API. Only a tag of the form
  `vMAJOR.MINOR.PATCH` that is higher than the running version is offered, as a banner at
  the bottom of the connection pane. With the pane folded, the session bar shows *Update
  available*, which unfolds it. *About* → *Check for updates* asks on demand.
  A build that was not stamped by the release workflow (a local build) asks nothing.
- **What it checks.** It downloads `Lucarne.exe` and the `SHA256SUMS` file of that release
  over HTTPS, from GitHub's own hosts only, with a size cap on each. The executable is
  installed only if its SHA-256 matches `SHA256SUMS` **and**, when GitHub states one, the
  digest GitHub computed for the asset. Otherwise nothing is touched. It does not verify the
  provenance attestation: that remains the `gh attestation verify` above.
- **What it does.** It replaces the executable in place and starts the new version, keeping
  the previous one beside it as `Lucarne.exe.old`: removed at the next launch in a folder
  you can write to, at the next Windows restart in a protected one. If the folder is
  protected (`C:\Program Files`, say), Windows asks for administrator rights for that one
  step; if you refuse, the verified file is saved to your *Downloads* folder instead and the
  folder opens. Your open sessions are closed for the restart, and reopened if *Reopen last
  session at startup* is on. If you opened a session while the elevation prompt was up,
  Lucarne asks again, and the new version otherwise starts when you close Lucarne.
- **When it refuses.** While another Lucarne is running from the same executable (on a
  shared computer, possibly another user's), since Windows cannot replace a file in use.
- **How to turn it off.** Command palette (`Ctrl+K`) → *Check for updates automatically*. The
  setting is per user and stops the automatic checks only; *About* → *Check for updates* still
  works.

## License

MIT — see `LICENSE`.
