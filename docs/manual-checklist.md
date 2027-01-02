# Manual verification checklist

Run before tagging a release. Items are grouped by the lot that introduced them.
Automated tests cover `Lucarne.Core`; everything below touches COM, WPF, real
hardware or a real server, and cannot be automated reliably.

**What no longer needs a human.** `tests/Lucarne.Core.Tests/Conventions/` now asserts
things about the repository itself, and the boxes they replaced have been removed:

- **Resources** — every key exists in `Strings.resx`, `Strings.fr.resx` *and*
  `Strings.Designer.cs`, with the property name and the `GetString` argument matching the
  key; no orphan on either side; the same `{0}`/`{1}` placeholders in both languages; no
  empty value. That file is versioned rather than generated, so a key added to the two
  resx files and forgotten in the designer used to fail **silently at runtime**, and only a
  careful reader stood in the way.
- **Markup** — no user-visible text left as a literal in any XAML, and no `{x:Static
  res:Strings.…}` pointing at a key that no longer exists.
- **Artwork** — `Lucarne.ico` and `Lucarne-32.png` are committed, and the icon really
  carries its nine sizes.

So where a box below says "no missing string" or "no hard-coded English", that half is now
proven; what remains yours is whether the French **reads** well and fits its control.

## Lot 0 — control hosting

### Control selection

- [ ] App starts on a machine with `mstscax.dll`; the InfoBar names the control version.
- [ ] App starts on a machine **without** the newest control (or with the CLSID list
      temporarily reordered): an older version is picked, no crash.
- [ ] **Registered-but-not-creatable fallback.** On the reference machine (Windows 11
      10.0.26200) the version-13 CLSID `3f859aa3-c2d4-4faa-b0e4-fd0c9c4e5e3a` has a
      complete `InprocServer32` key yet `CoGetClassObject` returns `0x80040111`
      (`CLASS_E_CLASSNOTAVAILABLE`). Confirm the log contains
      `[R4] CLSID … is registered but not creatable` **and** that the app then hosts
      version 12 (`1df7c823-b2d4-4b54-975a-f2ac5d7cf8b8`) instead of throwing.
      Registry presence alone must never be treated as usable.

### Session

- [x] Connect with valid credentials: remote desktop renders inside the window.
- [x] Connect to a nonexistent host: InfoBar shows an error with reason code and
      Windows description; no MessageBox.
- [ ] Wrong password: no crash; `OnLogonError` or CredSSP prompt.
- [ ] Close the window while connected: on the server, `query session` shows the
      session as Disc (not Active), and no duplicate session exists.
- [ ] Disconnect reason **1** (`disconnectReasonLocalNotError`) is **not** shown as an
      error. It is the code the control raises for our own `RequestClose`, and
      `GetErrorDescription(1, 0)` returns a misleading "internal error" text that must
      not reach the user. Same rule as reason 3 (`disconnectReasonByServer`).

### Display

- [ ] **Mixed DPI — still unverified.** The lot 0 probe machine was single-DPI
      (`[R3] Window DPI scale X=1,00 Y=1,00`), so this was never observed. Move the
      window between monitors with different scaling factors (e.g. 100 % and 150 %)
      and confirm the remote desktop stays crisp and the chrome does not misalign.
      Until someone ticks this box, PerMonitorV2 is assumed, not proven.
- [ ] The remote desktop does **not** resize with the window in lot 0 — this is
      expected. Dynamic resolution ships in lot 4 (design D6); re-verify there.

### Keyboard

- [x] `Ctrl+K` and `Ctrl+Tab` are intercepted while the remote desktop has focus, and
      the keystrokes do **not** reach the remote session. The working mechanism is the
      low-level hook (`WH_KEYBOARD_LL`, `ShortcutInterceptor.Mechanism.LowLevelKeyboardHook`);
      the three thread-scoped mechanisms (`WpfThreadFilter`, `WinFormsMessageFilter`,
      thread `WH_KEYBOARD`) arm without error but intercept nothing — do not accept
      "the hook is armed" as evidence, check the `[R6] … intercepted` log line.
- [ ] While the app is foreground, the shortcuts are swallowed **everywhere**, text
      boxes included. Until lot 5 filters on the focused control, confirm this is still
      the known behaviour and not a new regression.
- [ ] **`Ctrl+N` and `Ctrl+F` reach the remote application**, not Lucarne, while the
      remote desktop has focus — they act on the connection list and are deliberately not
      in the hook's set. Press `Ctrl+F` in a remote editor: its own Find must open. Both
      still work as the table says whenever Lucarne's own interface has the keyboard.
      *This is what the README's table now states; it used to imply the opposite, and a
      keystroke landing in a remote editor is how that was found (2026-09-10).*
- [ ] In an environment where a low-level hook cannot be installed (EDR, group policy),
      `Ctrl+Alt+Left` / `Ctrl+Alt+Right` still release focus from the control through
      the native `OnFocusReleased` event — the user is never trapped in the session.

### Window chrome

- [ ] Title bar drag, double-click maximise and system buttons work with the RDP
      control visible.
- [ ] Mica renders on the title bar and the left pane on Windows 11; the RDP surface
      is opaque (expected).
- [ ] The password field is a **native WPF `PasswordBox`** (required for
      `SecurePassword`); it has no placeholder text and inputs do not stretch with the
      window. Known lot 0 ergonomics, **fixed in lot 3** — see the lot 3 section below,
      which supersedes this item.

## Lot 3 — connection pane

### Editor

- [x] `Ctrl+N` opens the connection editor. Saving with an empty name, an empty host, a
      host containing a space, or a port outside 1–65535 is **refused**, and every reason
      is listed at once in the editor's InfoBar — no `MessageBox`, no partial save.
- [ ] With the display mode set to *Dynamic* or *All monitors*, the fixed width/height fields
      are hidden and their content never blocks saving. Picking the *Scaled* or *Fixed* tile
      shows them, and a size below 640×480 (or above 8192) is refused. Fold *Display*, enter a
      bad size, save: the section unfolds by itself next to the error.
- [ ] The display-mode tiles and the redirection toggles work from the keyboard alone: `Tab`
      reaches them, the arrow keys move between tiles, `Space` flips a redirection.
- [ ] Each folded section says what it holds on its second line (account, mode and size,
      redirected devices, advanced settings), and the line follows every change at once.
- [ ] Unfold every section on a 1366×768 screen (or 1080p at 150 %): the window moves up as
      it grows, never past the bottom of the work area, and *Save* stays reachable.
- [ ] A saved connection reappears in the pane immediately, in the right group, or under
      *★ Favorites* if the header's star was on. The row itself carries no star.
- [ ] **Names before addresses.** Drag the splitter from wide to its minimum: the address is
      trimmed, then disappears, before the name loses a letter, and the row's tooltip still gives
      it. Open a session: the state pill takes the address's room first, not the name's.
- [ ] **Quiet buttons.** The icon buttons of the session bar, the tabs' cross, a detached window's
      caption and the full-screen bar have no outline at rest and a ground under the pointer, in
      both themes.
- [ ] **Group colours.** Every row of a group carries the same coloured badge, the group's
      header shows the same colour as a square, and the editor's badge takes it as the group is
      typed. *Favorites* and *Ungrouped* headers have no square; a connection with no group has
      a grey badge. Restart Lucarne: every group keeps its colour. Switch Windows to the
      light theme: badges and squares still stand out, initials still read.
- [ ] **Badges tell machines apart**: names that share a beginning (`CONTOSO-VM-WIN01`,
      `CONTOSO-VM-WIN03`) get different badges (`W1`, `W3`).
- [ ] Open a session on a connection that has a group: its tab shows the group's square after
      the state dot. A connection with no group shows no square and the caption does not move.

### Connecting from the list

- [x] Select a connection **with** a credential attached and press `Enter`: the session
      opens without any prompt, and the log shows `Password supplied from credential …`.
- [x] Select a connection **with no credential** (or one whose credential was deleted):
      Lucarne puts **no** password and the control raises its own **CredSSP prompt**.
      Typing the password there must connect. Lucarne itself has no manual password
      entry any more.
- [ ] Connect a second connection while one is live: the InfoBar announces the current
      session is closing, and the new one opens once it is closed. Only one session at a
      time in lot 3.

### Search

- [ ] Type an unaccented query for an accented name (`repl` for `Répliqué`, `SEDE` for
      `Sédé…`): the row still matches, in either case. Same for an accented query on an
      unaccented name.
- [ ] The matching characters are **highlighted in the accent colour**, and the highlight
      lands on the right letters of the *original* text, accents included.
- [ ] The query matches on name, host **and** group name.
- [ ] **Favorites come first**, even when a non-favorite scores higher on the query.
- [ ] Typing fast filters once at the pause, not once per keystroke (120 ms debounce);
      the list never flickers and the selection behaves.
- [ ] A query matching nothing shows the empty state, which names the shortcuts.

### Keyboard

- [ ] `Ctrl+F` focuses the search box and selects its content, **and un-collapses the
      pane first** if it was collapsed.
- [ ] `F2` opens the editor on the selected connection — from the list and from the
      search box.
- [ ] `Delete` on a selected row **arms** the deletion (warning InfoBar, "Press Delete
      again to confirm"); a second `Delete` on the same row deletes it.
- [ ] Arming a row and then pressing `Delete` on a **different** row only re-arms the new
      one — nothing is deleted.
- [ ] Wait **5 s** after arming: the InfoBar closes on its own and the next `Delete` arms
      again instead of deleting.
- [ ] `Delete` inside the **search box** deletes characters; it never arms a deletion.
- [ ] `Ctrl+B` collapses and restores the pane **while the RDP control has focus**
      (low-level hook path) and with the focus in the WPF chrome (`InputBinding`
      path). It must never fire twice for one press.

### Layout persistence

- [ ] Drag the splitter to a new width, collapse/expand the pane, move and resize the
      window, then close and restart: the pane width, the collapsed state and the window
      bounds come back. `%APPDATA%\Lucarne\settings.json` holds them.
- [ ] Save the geometry on a second monitor, unplug it, restart: the window opens
      **centred on the remaining desktop**, not off-screen.
- [ ] Corrupt `settings.json` by hand (truncate it mid-object), restart: the app starts
      on the default layout, with no error dialog.

### Degraded mode

- [ ] Make `%APPDATA%\Lucarne\connections.db` unreadable (lock it, or point the app at
      a directory it cannot write): the app still starts, the pane is replaced by its
      "unavailable" message, the InfoBar says the database is unavailable, and `Ctrl+N`,
      `F2`, `Delete` and *Manage credentials* answer with a warning instead of throwing.

### Theme

- [ ] Switch Windows between **light and dark** with the credential editor open: the
      restyled `PasswordBox` follows — border, background, focus underline and the
      placeholder text all change with the theme and stay legible in both.
- [ ] The placeholder disappears as soon as one character is typed and comes back when
      the field is cleared; it aligns with the text of the `ui:TextBox` above it.

## Lot 4 — sessions

None of these boxes is ticked yet: lot 4 shipped its code on 2026-08-30, its human
probe has not been run. The lot is not closed until this section is.

### Tabs

- [ ] Connect three connections in a row: **three tabs**, each with its own remote
      desktop. The lot 3 item "only one session at a time" no longer applies — it is
      superseded here.
- [ ] Connecting a connection that **already has a tab** brings that tab forward
      instead of opening a second one.
- [ ] `Ctrl+Tab` and `Ctrl+Shift+Tab` cycle through the tabs — including **while the
      remote desktop has focus** (low-level hook path) — and the session being left
      **does not disconnect**: come back to it and the desktop is still there, no
      reconnection, no black frame. This is the D12 rule (`Hidden`, never `Collapsed`).
- [ ] The status dot follows the state: **green** connected, **amber** interrupted or
      reconnecting, **red** failed, neutral otherwise.
- [ ] Drag a tab onto another position: the order changes and the sessions survive it.

### Session scene (2026-11-04)

- [x] A tab whose session is **disconnected, failed, interrupted or connecting** shows the
      scene over the session area — badge with the row's initials on the group's hue,
      name, host and port, the state with its dot — and **never the control's white
      blank**. Checked on 2026-11-04 on a failed tab, dark theme, docked.
- [x] The scene reads in the **light theme**: text and badge on the lifted surface, the
      hairline visible against the window. Reported fine on 2026-11-05.
- [x] **Reconnect** on the scene behaves exactly as the bar's *Reconnect* (VPN gate
      included); **Cancel** takes its place during a countdown; both are gone while the
      window is closing its sessions. Reconnect checked on 2026-11-05 from the scene: the
      first build threw "The RDP control has not been created yet (no window handle)",
      fixed by forcing the handle before `CreateControl()`.
- [x] Once connected, the desktop **replaces the scene** at the size the area had — no
      renegotiated resolution, no black frame — and the scene comes back on the next
      disconnect with the reason under the state. Reported fine on 2026-11-05.
- [x] A **detached window** shows the same scene in its own area, and full screen leaves
      on a drop as before. Reported fine on 2026-11-05.
- [x] The session bar reads **name, host:port, pill** for the active tab, and the bar's
      own sentence (`Connecting…`, `Closing…`) where the pill has no word. Seen on 2026-11-05.
- [x] **Closing the window with two connected sessions**, three times over: every pass ends
      with `All sessions closed` in the probe log and the window goes. Three passes on
      2026-11-05 at 10:17, each session's control destroyed in under 150 ms. On 2026-11-05 the
      second session of a pass froze the application inside the control's teardown, the host
      having been hidden the turn before; the host is now left alone from *Closing* on.

### Dynamic resolution (D6)

- [ ] On a connection in **Dynamic** display mode, resize the window (or drag the
      splitter): after a short pause the **remote resolution changes** — the remote
      desktop is redrawn crisp at the new size, it is not stretched. Dragging the window
      edge continuously produces **one** resolution change at the end, not a hundred.
- [ ] Shrinking the pane almost shut never asks for a desktop below **640×480**.
- [ ] Against a server that refuses `UpdateSessionDisplaySettings` (older host), the
      session falls back to **SmartSizing** — the image is scaled, blurry but complete —
      the log carries `fallback to SmartSizing` once, and no further resize is attempted
      for that session.
- [ ] In **Fixed** and **Scaled** modes the remote resolution does **not** follow the
      window (expected: only Dynamic does).

### Reconnection

- [ ] With a session connected, **cut the network** (disable the adapter, or unplug):
      the tab goes **amber**, the InfoBar counts down (`retry in 2 s`, then 5, 10, 30,
      60) and names the attempt number out of 5.
- [ ] **Restore the network during the countdown**: the session comes back on its own,
      the tab is green again and the attempt counter is back to 0.
- [ ] Leave the network down for the whole budget (~107 s over five attempts): the tab
      ends **red / `Failed`**, the countdown is gone, and *Reconnect* is offered.
- [ ] Press **Cancel** during a countdown: the retry is abandoned immediately, the tab
      is red, and *Reconnect* replaces *Cancel* (the two are never on screen together).
- [ ] Press **Reconnect** on a failed tab: it reconnects with a **fresh budget** and,
      for a connection with a credential, **without prompting for a password** — the
      vault lends the secret again for every attempt. The log shows
      `Password supplied from credential …` once per attempt.
- [ ] **Expire or disable the account**, then let the session drop: the tab goes red
      **immediately**, with **no retry at all**, and the InfoBar names the cause
      (logon failed / account locked out / password expired). Reconnecting in a loop on
      a refused credential is the one behaviour that must never happen — check the log
      shows no `attempt n/5` line for that code.
- [ ] Point a connection at a **nonexistent host name**: no automatic retry either
      (name resolution is not a transient network failure), red tab, "DNS name lookup
      failed" or "Host not found".
- [ ] **Copy diagnostics** puts a readable block in the clipboard: connection, host,
      display mode, control version, state, attempts, disconnect code, category,
      meaning, extended reason, Windows wording, SmartSizing status, UTC timestamp.

### A server that restarts

- [ ] **Restart a server** from its session, then work in another application: the tab goes
      amber and says *Restarting for n min*; once the server is up, a Windows notification
      says it is back and the tab says *Back at hh:mm*. The time is the first answer, about a
      minute before the notification.
- [ ] **Click the notification**: Lucarne comes forward on that tab and the session opens.
- [ ] Let the notification go, then **click its icon** next to the clock: same result. (A click
      in the notification centre does nothing: Windows sends none for this kind of notification.)
- [ ] **Two servers** restarted together: each notification opens its own.
- [ ] A **detached** session: its own window comes forward.
- [ ] A session in **full screen** when the other server comes back: note whether the
      notification shows, and that the taskbar button is flashing on the way out.
- [ ] *Stop waiting*: the tab says *Disconnected*, and nothing is announced later.
- [ ] *Reconnect*, or closing the tab, after the notification: its icon goes.
- [ ] **Drop the VPN** the connection needs during the wait: the tab says it is waiting for it,
      and goes on once the tunnel is back. Lucarne does not raise it.
- [ ] **Shut a server down** instead: *Disconnected*, no wait, no notification.

### Closing

- [ ] `Ctrl+W` closes the active tab; the neighbouring tab becomes active and its
      session is untouched.
- [ ] **Middle-click** on a tab closes it, the way a browser does.
- [ ] Closing the last tab brings back the empty state; the app does not close.
- [ ] With **two sessions live**, close the window: the InfoBar announces the sessions
      are closing, the window stays up until they are, then closes. On each server,
      `query session` shows the session as **Disc** (not Active) and **no duplicate**
      session exists. Reconnect afterwards: still one session, no zombie.
- [ ] Pressing `Ctrl+W` twice quickly, or clicking the cross while a close is running,
      does not close two tabs or throw.
- [ ] Should the window freeze while closing: about ten seconds later the process ends on its
      own, the log saying `UI thread silent for 10s during shutdown`; after an update, the new
      version starts.
- [ ] **Slow restart after an update.** In the log, `restarting` then `restarted … in N ms`; when
      N passes ten seconds, the watchdog line comes in between and the new version still starts,
      on its own. (2026-11-11, 1.2.2 to 1.2.3: the watchdog ended the process during a launch of
      about fifteen seconds, and nothing started.) (The Remote Desktop control can deadlock inside its own `WM_DESTROY`:
      on 2026-11-10, an update's restart, then one shutdown out of five with three sessions
      live. Destroying it a second after its disconnection did not prevent it — one freeze in
      fifteen shutdowns, ended by this watchdog at 23:54:15 UTC.)

### Known limitations to confirm (not regressions)

- [x] ~~`Ctrl+W` typed inside a **text box** still closes the active tab~~ — **fixed in
      lot 5**. The hook now asks the shell before swallowing a keystroke.
      This is checked in the "Lot 5 — palette, import, language" section below, not here.

## Lot 5 — palette, import, language

None of these boxes is ticked yet: lot 5 shipped its code on 2026-08-31, its human probe
has not been run. The lot is not closed until this section is, and neither are the five
success criteria of the design.

### Command palette (`Ctrl+K`)

- [ ] `Ctrl+K` opens the palette **while the remote desktop has focus** (low-level hook
      path) as well as from the connection pane. The palette appears centred on the main
      window and does **not** float above other applications.
- [ ] The list button in the session bar, tooltip *Commands (Ctrl+K)*, opens the same palette,
      with the pane folded or not, with or without a session.
- [ ] With no query, the list shows, in that order: the six commands (*New connection*,
      *Import connections…*, *Manage credentials*, *Toggle the pane*, *Close session*,
      *Reconnect*), then one row per **open session tab**, then the saved connections
      alphabetically. Every saved connection is listed, **even those the pane's search box
      is currently filtering out**.
- [ ] Type **two letters** of a connection name: it is on top, and the matched characters
      are **highlighted** in the title and in the subtitle. Accents and case are ignored —
      `ser` finds *Serveur*, `SER` and `sér` find it too.
- [ ] Type a word that matches nothing: the list is empty, an explanatory line replaces
      it, and `Enter` does **not** close the palette (you are mid-query).
- [ ] `↓` and `↑` move the selection, and moving past the last drawn row **scrolls** it
      into view.
- [ ] `Enter` runs the selected row: a connection opens its tab (or brings its existing
      tab forward), a command runs, a tab row switches to that tab.
- [ ] `Escape` closes the palette and does nothing else. Clicking **outside** the palette
      closes it too — and it does **not** close itself the instant it opens.
- [ ] A **single click** on a row runs it, without needing a second click. A click on the
      scrollbar, in the list's padding, or anywhere that is not a row does **nothing**.
- [ ] Typing `disconnect` still finds the *Close session* row (the word lives in its
      subtitle; there is deliberately no second *Disconnect* entry).
- [ ] With no database available (degraded mode), the palette still opens and offers the
      commands alone, without throwing.

### Import (`Ctrl+K` → *Import connections…*)

- [ ] **Folder of `.rdp` files**: pick a folder, and every `.rdp` carrying a
      `full address` shows up — name from the file name, address, source, status. A file
      with no `full address` produces no row.
- [ ] A file using `full address:s:host:3390` shows **port 3390**; one using
      `server port:i:3390` shows **3389** and counts that entry as ignored (`server port`
      is deliberately not read).
- [ ] A file with unknown or malformed entries carries **one** warning of the form
      `4 unsupported entries ignored` in its tooltip — not four separate ones.
- [ ] A file containing `password 51:b:…` imports cleanly and **no warning mentions a
      password**. Check the log too: the blob must appear nowhere.
- [ ] A file carrying `username:s:` shows the user name as a **warning in the preview**;
      after import, open the connection editor: the user name is **not** in the notes and
      **no credential** was created (the credential field is empty). Open *Manage
      credentials*: the list is unchanged.
- [ ] **Registry source**: *From the mstsc registry* lists the hosts Remote Desktop
      Connection remembers, port 3389, no credential. On a machine that never used
      `mstsc`, it says the preview is empty — it does not report an error.
- [ ] **Duplicates**: import a folder twice. The second time every row is *Already
      imported*, names the saved connection it matches, and is **unticked**. Two files
      pointing at the same host and port in one batch: the second is *Duplicate of « X »*
      and unticked.
- [ ] **Tick a duplicate by hand and import**: it *is* imported (the status is advice,
      not a veto) and the second copy appears in the pane.
- [ ] *Select all new* ticks only the new rows; *Clear* unticks everything.
- [ ] Nothing is written before *Import* is clicked: browse both sources, close the
      window, and the connection pane is unchanged.
- [ ] After a successful import the connections appear in the pane and connect normally
      (the Remote Desktop control raises its own CredSSP prompt, since there is no
      credential).

### Keyboard hook and text inputs

- [ ] In the pane's **search box**, `Ctrl+W` no longer closes the active tab, `Ctrl+B` no
      longer collapses the pane, and `Ctrl+Tab` moves the focus instead of switching tabs.
      Same in the connection editor's text fields and in a password field.
- [ ] With the focus **anywhere else** (the connection list, the tab strip, the remote
      desktop), `Ctrl+W`, `Ctrl+B` and `Ctrl+Tab` behave exactly as in lot 4.
- [ ] `Ctrl+K` opens the palette **even from inside a text box** — it is never handed
      back to the input.
- [ ] With the connection editor or the credentials window in front, `Ctrl+W` does **not**
      close the session hidden behind it (the shell ignores shortcuts while it is not the
      active window).

### Language

- [ ] On a French Windows, the application starts **in French** with no configuration.
- [ ] `set LUCARNE_UI_CULTURE=en-US` then start: the interface is in English.
      `LUCARNE_UI_CULTURE=zz` starts normally in the system language and says so in
      the log — it must never prevent startup.
- [ ] French pass over the **four modal windows** — *Connection editor*, *Credentials*,
      *Credential editor*, *Import*: every label, button, title, placeholder, tooltip and
      status message **reads** like French someone would write. *"No missing string" and "no
      leftover English" are now proven by the convention tests — what is left here is whether
      the wording is any good.*
- [ ] **Watch for truncation**: the connection editor's combo boxes are fixed at **300 px**
      and its display-mode tiles share the width four ways; the credential editor's label
      column is fixed at **110 px**. French labels are longer than English ones — check that
      none is cut off or ellipsised at those widths, at the default window size and after a
      resize.
- [ ] Also check the import window's column headers (200/200/180/180 px) and its summary
      line, and the palette's placeholder and empty-state lines.
- [ ] **Known and expected**: disconnect reasons and validation messages come from
      `Lucarne.Core` and stay **in English** inside the French interface — the shell
      wraps them in a French sentence but does not translate them. Confirm this is
      the known behaviour, not a missing translation.
- [ ] Plurals read correctly in French for 0, 1 and several items (import tallies,
      reconnection attempts).

## Detached session windows

None of these boxes is ticked yet: the feature shipped its code on 2026-09-01, its human
probe has not been run. It is not closed until this section is. Two monitors are needed
for most of it; `TEST-VM` is the reference target.

### Detaching and reattaching

- [ ] **Drag a tab out.** Press a tab and pull it **more than 40 px downwards**, out of the
      strip: the drag stops being a reorder and a window appears under the cursor with that
      session in it. Pulling sideways within the strip still **reorders**, as in lot 4 —
      the two gestures must not be confused.
- [ ] The detached session **is still a session**: `Ctrl+K` lists it, the InfoBar's session
      count includes it, and the tab strip simply no longer draws its tab. With the only
      tab detached, the main window shows the empty state, not a black rectangle.
- [ ] `Ctrl+Shift+D` on the active docked session detaches it too — **including while the
      remote desktop has focus** (low-level hook path). Same from the palette
      (*Detach current session*), which is offered only when the active tab is docked.
- [ ] **Detach a second connection** and move its window to the **second monitor**. Both
      remote desktops keep rendering, and the main window keeps working behind them.
- [ ] **Reattach by dragging**: grab the detached window by its caption strip and move it
      over the main window's tab strip. A drop band lights up under the cursor; release,
      and the session goes back to a tab, still connected, no black frame. With every tab
      detached the strip is 0 px tall — check the band still appears and can be aimed at.
- [ ] Reattach the other window with its **Reattach** button, then detach again and
      reattach with `Ctrl+Shift+D` (from inside the detached window) and from the palette
      (*Reattach this session to the main window*). All four paths give the same result,
      and none of them leaves an empty window behind.
- [ ] The session survives every trip: no reconnection line in the log, no CredSSP prompt,
      the desktop is the same one throughout.

### Full screen

- [ ] `F11` on a detached window: the caption strip **and the InfoBar disappear** and the
      remote desktop is edge to edge. Do it on **both** windows: **two remote desktops in
      full screen on two monitors at once**, while the main window still works.
- [ ] Move the pointer to the top of a full-screen window: **nothing is revealed** — no
      caption, no InfoBar. This is deliberate (a reveal band was implemented and removed:
      resizing the host renegotiates the remote resolution in *Dynamic* mode, so the
      picture jumped whenever the pointer brushed the top edge). The window size must not
      change at all for as long as full screen lasts.
- [ ] `Ctrl+Alt+Pause` inside the remote desktop toggles full screen the same way (it goes
      through the control's `ContainerHandledFullScreen`), and so does the caption strip's
      **Full screen** button. `F11` leaves it again.
- [ ] **Full screen ends by itself when the session stops being connected.** With a window
      in full screen, cut the network: the window comes out of full screen on its own, and
      the caption strip and InfoBar are back with the reason, *Reconnect* and *Copy
      diagnostics* on screen. When the session reconnects it **stays windowed** — there is
      deliberately no automatic return to full screen; `F11` puts it back.
- [ ] Full screen can only be **entered on a connected session**: press `F11` on a failed
      or reconnecting detached window and nothing happens (the log says so). It must never
      produce a chrome-less window with no way back.

### Dynamic resolution and DPI

- [ ] On a *Dynamic* connection, **resize a detached window**: after a short pause the
      remote resolution follows, crisp, exactly as it does in a tab. This is the point the
      design turns on — the session must measure **its own** window, not the main one.
- [ ] **Mixed DPI.** Drag a detached window between two monitors at different scaling
      factors (e.g. 100 % and 150 %): the remote desktop stays crisp and the caption strip
      does not misalign. Known limit, not a defect: remembered geometry is converted with
      the **main window's** DPI scale, so on a mixed-DPI desktop a reopened window lands
      approximately, not to the pixel. The guarantee is a window you can reach.

### Closing

- [ ] `Ctrl+W` inside a detached window closes **that session** cleanly, and the window
      with it. The **cross** of the window does the same thing — it is a session close
      (the close protocol), not just a window close.
- [ ] Clicking the cross twice quickly, or pressing `Ctrl+W` while the close is already
      running, does not close two sessions or throw.
- [ ] **Close the application with two detached windows open.** The main window announces
      the sessions are closing and stays up until they are; the detached windows close with
      them and the process exits (`ShutdownMode.OnMainWindowClose` — the detached windows
      have no `Owner` on purpose). On `TEST-VM`, `query session` shows each session as
      **Disc**, not Active, and **no duplicate** session exists. Reconnect afterwards:
      still one session per user, no zombie.
- [ ] Budget check: the ceiling is now **5 s per session, 30 s overall** (it was 15 s in
      lot 4). With several sessions closing slowly, the application must not exit before
      the protocol has had its 30 s, nor hang beyond it.

### Remembered geometry

- [ ] Detach a connection, move and resize its window, close it, then detach the **same
      connection** again: the window **comes back to the same place and size**.
      `%APPDATA%\Lucarne\settings.json` carries a `detachedWindows` entry for it.
- [ ] The geometry is written on all three paths: closing the detached window, **reattaching
      it**, and closing the application with the window still open. Check the file after
      each.
- [ ] **Minimise** a detached window and close the application: the minimised window is
      **not** persisted — the previous entry stays as it was, and reopening does not produce
      a window stuck in a corner.
- [ ] Detach a full-screen window and reopen it: the `fullScreen` flag comes back, and it is
      only re-applied to a session that is actually connected.
- [ ] **Unplug the second monitor**, then detach a connection whose remembered geometry was
      on it: the window opens **on a monitor that is really there**, fully visible, never
      off-screen. Same rule as the main window's geometry in lot 3.
- [ ] Corrupt the `detachedWindows` section by hand (set it to `null`, or truncate the
      file), restart and detach: the app starts and detaches on the default placement, with
      no error dialog.

## Application icon

- [ ] **Explorer** shows the deck icon on `Lucarne.exe` — in the extra-large view (the
      256 px frame, the only one stored as a PNG) and in the details view (16 px). Never the
      default .NET icon.
- [ ] **Taskbar and Alt-Tab** show it, and the three stacked cards are still told apart at
      that size rather than reading as one blue blob.
- [ ] **Main window**: the icon sits at the left of the title bar, before *Lucarne*.
- [ ] **A detached session window** carries the same icon at the left of its 32 px strip,
      before the status dot — and the strip still drags the window: the icon must not
      swallow the gesture.
- [ ] Switch Windows between light and dark: the icon is unchanged. It is a fixed colour and
      does **not** follow the accent, unlike the rest of the interface — expected, not a bug.
*(The box that used to sit here — regenerated icon files committed after editing
`tools/icon/New-LucarneIcon.ps1` — is now `ShippedAssetTests`, which fails the build if
either file is missing or the icon has lost a size. The convention it guarded still stands:
CI publishes what is versioned and never generates artwork.)*

## Session navigation — double-click and the full-screen selector

None of this is covered by automated tests: it all lives in `Lucarne.App`, which has no
test project. These boxes are the only verification.

### Double-click to detach and to reattach

- [ ] **Double-click a docked tab**: it leaves for a window of its own, placed where that
      connection was last seen or under the pointer. The remote desktop is the same one —
      it must **not** flash, blank or reconnect.
- [ ] The **single** click still only activates. Click tabs back and forth quickly but
      deliberately on *different* tabs: nothing detaches. Only two clicks on the *same* tab
      inside the double-click time do.
- [ ] **A sideways drag still reorders** and a 40 px downward drag still detaches. Neither
      gesture was replaced.
- [ ] **Double-click the caption strip** of a detached window: it goes back into the tab
      strip. Again, no reconnection.
- [ ] **Dragging the caption strip still moves the window** — the double-click must not have
      cost the drag.
- [ ] Press the **cross** on a detached window, then double-click its caption strip while the
      close protocol is still running: nothing happens. The session must not be moved back
      into the shell mid-close.

### The full-screen session selector

- [ ] With **two or more sessions**, put one full screen (`F11`) and bring the pointer to the
      top edge: the bar slides in and shows **a chip per other session**, each with its
      status dot and the connection's name; the host is in its tooltip.
- [ ] With **one session only**, no chips appear and the bar looks exactly as it did.
- [ ] **Click the chip of a docked session**: the main window comes forward with that tab
      active. The full-screen window stays full screen and connected behind it.
- [ ] **Click the chip of a session detached and full screen on another monitor**: that
      window comes forward, still full screen. Nothing is re-parented on either side.
- [ ] After a click, the bar **retracts on its own** — no `Topmost` strip left floating over
      the main window.
- [ ] Open and close a session while a bar is up: the chips follow, without a flicker of the
      full-screen surface.
- [ ] A chip whose session is reconnecting shows the **amber** dot, and turns green again on
      its own — the chips read state live, they are not a snapshot.
- [ ] Press a chip and slide the pointer off it before releasing: nothing happens.
- [ ] Light and dark: the chips' border, hover and text follow the theme like the rest.

## Workspaces

- [ ] Capture a workspace of three sessions, two of them detached on two monitors, then
      close everything and reopen it: all three come back, each in its place.
- [ ] A workspace holding a full-screen session, mounted cold (that connection not
      running): the window comes up full screen on the recorded monitor once the session
      is connected, not merely detached and windowed.
- [ ] Open a workspace while two of its sessions are already running: **nothing is closed
      or reconnected**, and the two live sessions are only moved.
- [ ] A docked session that the workspace wants detached: it is detached. The reverse
      reattaches it.
- [ ] Save under a name that already exists: the confirmation appears, and declining
      leaves the workspace unchanged.
- [ ] Delete a connection that belongs to a workspace: it disappears from the workspace,
      the workspace stays, and the other connections are untouched.
- [x] A workspace whose connections have all been deleted: it stays listed, and opening
      it shows "Nothing to open" instead of opening anything.
- [ ] Unplug the monitor a workspace window was on, then open the workspace: the window
      lands on a monitor that is actually connected and reachable — approximate on mixed
      scaling factors, which is expected.
- [x] `AutoConnect` unticked: the tabs appear without any session starting, and stay that
      way. Selecting a tab shows a session that is *Not connected* and starts nothing;
      *Reconnect* is what connects it.
- [ ] Connections open **in series**: on a workspace of four, each dot turns green — or
      red — before the next connection is even issued, never all four negotiating at once.
      A machine that answers nothing holds the mount for five seconds at most, then the
      next one starts anyway.
- [x] A workspace connection whose password is refused: only that one fails, with its own
      reason, and it is **not** retried. The others are mounted.
- [x] Last-session restore is **off by default** on a fresh install.
- [x] With it **on**, every launch says so in the InfoBar — and says how many sessions came
      back, or that nothing was open at the last close. It is the only place this setting's
      state is visible.
- [x] With it **off**, launching says nothing about it.
- [x] Turn it on: close with two sessions open, restart, and both come back. Kill the
      process instead of closing cleanly: the previous snapshot is kept.
- [ ] The naming window: `Enter` confirms, `Escape` cancels, the button stays disabled on
      an empty or whitespace-only name, and its appearance follows both the light and
      dark theme.
- [x] A saved workspace appears in a **Workspaces** section at the top of the connection pane,
      above the connections, with its name and how many connections it holds.
- [x] With **no** workspace saved, that section is **absent entirely** — no empty heading.
- [x] **Clicking a workspace row opens it**, exactly as the palette entry does.
- [x] **Right-click a workspace row** → *Open*, *Update from the open sessions*, *Delete*.
      *Delete* asks for confirmation and removes only the workspace, never its connections.
- [x] *Update from the open sessions* opens the naming window **with the name already filled**
      and the auto-connect box in the workspace's own state, then asks to replace. Confirm, and
      the row's connection count reflects what is open now.
- [x] Cancelling that dialog, or refusing the replace, leaves the workspace untouched.
- [x] The section updates **immediately** after a capture and after a deletion, without
      restarting the application.
- [x] Deleting a connection that a workspace listed: the workspace's count in the pane drops by
      one on the next refresh.
- [x] *Save layout as…* is offered in the palette opened **from a detached, full-screen
      session**, not only from the main window — and the naming dialog appears **in front of**
      that full-screen window rather than behind it.
- [ ] Interface in English, then in French (`LUCARNE_UI_CULTURE`): no workspace string
      is left hard-coded.

## Connection list — context menu

Only `ConnectionRepository.SetFavorite` is covered by automated tests (4 of them). The menu
itself is WPF and cannot be; these boxes are its only verification.

- [x] **Right-click a connection**: the menu opens with *Connect* in bold, then *Edit…* (F2),
      *Favorite*, then *Delete* (Del) under its own separator.
- [x] **Right-click a row that is not selected**: it becomes selected *before* the menu opens, and
      every entry then acts on **that** row — not on the one selected a moment earlier. Verify
      with *Edit…* and again with *Delete*; this is the failure this feature is most prone to.
      *(Checked through* Edit… *; the* Delete *half is covered by the two-step item below.)*
- [x] **Double-click still connects.** It must not open the editor.
- [x] *Connect* from the menu opens the session, exactly as `Enter` does.
- [x] *Edit…* opens the connection editor on the right connection, and saving refreshes the row.
- [x] *Favorite* ticks and unticks, and the row **jumps to or leaves the ★ Favorites group**
      immediately. Reopen the menu: the checkmark reflects the new state.
- [x] Toggling *Favorite* on a connection with a full configuration (fixed resolution, notes,
      redirections, credential) leaves **every other field untouched** — reopen the editor and
      confirm. The write must be one column, never a whole-row save.
- [x] *Delete* from the menu **arms** the two-step confirmation in the InfoBar; it does not delete
      on the first invocation. A second `Delete` (key or menu) then removes the connection.
- [x] **Right-click the empty space** below the last row: the menu shows only *New connection* and
      *Import connections…*. Nothing acts on the previously selected row.
- [x] Right-click a **group header**: no destructive entry is offered.
- [ ] With the database unavailable (degraded mode), *Favorite* reports the failure in the InfoBar
      and does not take the application down.
- [x] In French (`LUCARNE_UI_CULTURE=fr-FR`): the entries read naturally and none is
      truncated in the menu's width. *That they exist and are translated is now covered by the
      convention tests; the gesture hint reading* Suppr *rather than* Del *is part of that.*
- [x] Light and dark theme: the menu follows the theme like the rest of the chrome.

## VPN pre-flight

*Every open box below was ticked on 2026-09-06 on David's word, after the 0.4.1-rc.5 build.*

The decision (`VpnRequirement`) has ten automated tests. What no test can reach is whether
Windows names the dial-up interface after the phonebook entry — the assumption the whole
feature rests on. **Verify that box first: if it fails, the rest is meaningless.**

- [x] **The assumption.** With the VPN up, run:
      `[System.Net.NetworkInformation.NetworkInterface]::GetAllNetworkInterfaces() | ? { $_.OperationalStatus -eq 'Up' -and $_.NetworkInterfaceType -in 'Ppp','Tunnel' } | ft Name, Description, NetworkInterfaceType`
      The profile's name must appear under **Name** or **Description**. If nothing is listed,
      this approach cannot work and the enumeration has to move to `RasEnumConnections`.
      *Observed 2026-09-04 on the reference home machine: the reference VPN profile appears under both*
      *Name and Description, `NetworkInterfaceType` = `Ppp`. The approach holds.*
- [x] **The RAS reads.** Measured 2026-09-05 against the real reference VPN profile, read-only, nothing
      dialled — these are what the dial code is built on, and none of them was assumed:
      `RasGetCredentials` with mask `0x7` returns the user name and the sixteen-asterisk password
      handle; with `0xF` it returns **success and nothing at all**, because `RASCM_DefaultCreds` on
      a per-user entry poisons the answer. The returned `dwMask` merely echoes the request, so only
      the string says whether a password exists. RAS's own default phone book answers **621**, which
      is why the explicit `.pbk` paths are tried first. `RASDIALPARAMSW` accepts `dwSize` **2120 and
      2112** and refuses 2100, 2116, 2124 and 2128 — so the newest layout is *not* the right one,
      and the size is negotiated rather than guessed.
- [x] A connection with **no** VPN profile connects exactly as before — no check, no delay.
- [x] A connection naming a profile that is **up** connects with no interruption at all.
- [x] A connection naming a profile that is **down** asks, before connecting, whether to raise it.
- [x] Declining leaves the session unopened and says so in the InfoBar. Nothing is dialled.
- [x] **Accepting raises the tunnel with no window at all**, and the session opens by itself once
      it is up. One click. No console flashes, nothing has to be dismissed.
      *Observed 2026-09-05 on the reference client, tunnel down beforehand: the profile came up*
      *silently and the session opened by itself. The saved-credential handle is accepted by the*
      *server — the RAS 628 was the missing credential, as diagnosed.*
- [x] The dial uses the credential **saved in the profile**. Lucarne asks for nothing and stores
      nothing: check `probe-l0.log` for `RASDIALPARAMS dwSize … accepted` and a `RasDial … returned
      0`, and that no password appears anywhere in it.
- [x] A profile whose credential is **not** saved (untick "Remember my sign-in info" in Windows,
      or use a second profile) is **not dialled**: the InfoBar says there is no saved credential and
      sends you to Windows. Nothing is asked for.
- [x] A dial that Windows refuses shows **Windows's own words** — the RAS message, in the interface
      language, not a paraphrase of ours.
- [x] The tunnel stays up after Lucarne is closed. `RasHangUp` is deliberately never called.
- [x] The profile name is matched **case-insensitively and trimmed**: typing the name in the
      wrong case works.
- [x] Naming a profile that does not exist at all behaves like one that is down — asks, then says
      no Windows phone book knows it. Nothing is dialled.
- [x] Opening a **workspace** whose connections name a profile does **not** ask: the check is on
      the user-initiated path only, by design.

**Raise it without asking** (0.5.0). The first run of this build migrates the database;
see *Upgrading the database* for the copy it takes first.

- [ ] The box sits under the profile field, **greyed while the field is empty**, and is off on
      every existing connection after the upgrade.
- [ ] Ticked, saved, reopened: still ticked. Clear the profile, save, type it again: the box is
      **off** — a greyed tick does not come back as consent.
- [ ] Tunnel down, box ticked, **Connect**: no dialog. A notice *Raising …* names the tunnel, then
      the session opens once it is up. `probe-l0.log` has *raising … without asking*.
- [ ] Tunnel down, box **not** ticked: the dialog asks, exactly as before.
- [ ] Box ticked, **Reconnect** from the toolbar, the tab menu and a detached window: no dialog.
- [ ] Box ticked, profile with **no saved credential**: not dialled, the InfoBar sends you to
      Windows, the session is not opened.
- [ ] Box ticked, **cut the tunnel during a session**: the session drops and **stops** on the VPN
      message. The tunnel is **not** raised again, and no retry countdown starts.
- [ ] **Workspace** with auto-connect, tunnel down: a ticked connection has its tunnel raised and
      connects; an unticked one opens and fails the ordinary way. No dialog either way.
- [ ] Workspace, ticked connection, dial refused: its tab opens **Idle** in its place, the notice
      says why, and the next session of the workspace still opens.
- [ ] English and French: the box, its hint and the notice.
- [x] The profile field is a **drop-down you can also type in**. It lists the VPN profiles the
      machine knows — check your own profile is offered without typing it.
- [x] A profile the list does **not** offer can still be typed by hand and works: the list is a
      convenience, never a constraint.
- [x] The field survives a round trip through the editor, and clearing it really clears it.
- [x] English and French: the field, its hint and the five messages are translated.

**Out of scope, deliberately: EAP.** `RasDial`'s documentation asks for `RasGetEapUserIdentity`
first, and the reference profile is PAP/CHAP/MSCHAPv2. An EAP profile will fail with a clear RAS
code rather than silently — writing an untestable branch would be worse than saying so here.

## Web account (Entra) sign-in without a prompt

*Every open box below was ticked on 2026-09-06 on David's word, after the 0.4.1-rc.5 build.*

**What actually makes the sign-in silent: the Windows WAM account cache, not Lucarne.**
A web-account connection was asking for the full Microsoft sign-in on every connect, while
`mstsc.exe` on the same client reconnected silently. Investigation on 2026-09-04 settled it:

- The token path is **not** private to `mstsc.exe`. `mstscax.dll` itself carries the WAM
  calls (`WebAuthenticationCoreManager`, `GetTokenSilentlyAsync`, `FindAccountAsync`) and the
  Remote Desktop app id `a4a365df-50f1-4397-bc59-1a1564b8bb9c`, and those modules load inside
  Lucarne's own process. So a third-party ActiveX host is not structurally shut out.
- The silence came from the **broker's account cache**. Once a `.tbacct` for the account
  exists under `%LOCALAPPDATA%\Packages\Microsoft.AAD.BrokerPlugin_cw5n1h2txyewy\AC\TokenBroker\Accounts`,
  `mstscax` acquires the RDS AAD token silently — for **any** build. Proven by running the
  shipped v0.3.0 (whose `RdpSessionHost`/`app.manifest` are byte-identical to this branch) on
  a fresh database with no UPN: it connected without a prompt. The reference client is not
  Entra-joined and has no PRT (`WamDefaultSet: YES`); the cache alone carries it.
- So this branch's UPN field is **not** the fix. It is `mstsc` parity: the `.rdp` mstsc
  exports has no `username` line, but the client keeps the UPN per server under
  `HKCU\Software\Microsoft\Terminal Server Client\Servers\<host>\UsernameHint` and hands it
  to the control as an account hint. It matters when the broker cache is **cold** (a fresh
  machine, a cleared cache) or when several accounts are cached and one must be named. When
  the cache is warm it changes nothing.

`EnableRdsAadAuth` is documented under `IMsRdpExtendedSettings::Property` and is the only
Entra property there; no undocumented property or token-injection interface is needed.

- [x] With a **warm** broker cache, a web-account connection reconnects with no prompt even
      with the UPN **empty** — the cache, not the field, is doing the work.
- [x] The UPN field appears only while **Use web account** is checked, in English and French,
      with its hint; unchecking the box hides it and the value it held is still saved.
- [x] The UPN is **trimmed** on save and a blank one reads back as empty.
- [x] Importing a folder of `.rdp` files: a file with `enablerdsaadauth:i:1` and no
      `username` line gets the UPN Remote Desktop Connection remembers for that host, and
      the preview no longer warns that the identity is left behind. A file **without**
      `enablerdsaadauth` keeps its user name out of the connection, as before.
- [x] A credential attached to a web-account connection is ignored on connect: no domain,
      no password reaches the control; only the UPN goes, as the account hint.
- [x] Upgrading a database from V3 keeps every row; the new column reads null everywhere.
- [x] To reproduce the original "prompt every time", start from an **empty** broker cache,
      not by changing Lucarne.

## Hardening — server authentication, crash log, hook re-arm, log rolling

*Every open box below was ticked on 2026-09-06 on David's word, after the 0.4.1-rc.5 build; the `[R8]` value was not reported back.*

Five changes from the 2026-09-05 full pass (`docs/plans/2026-09-05-full-pass-review.md`). The
one that matters most is the first: it changes what a spoofed server gets.

- [x] **The measurement.** Instantiated and asked before anything is set, the control reports
      `AuthenticationLevel = 0` — no authentication of the server.
      *Observed 2026-09-05 on the reference client, `MsTscAx.MsTscAx` and `MsRDP.MsRDP.9` via*
      *IDispatch, unsited. Confirm on the real coclass with the next box.*
- [x] After the first connection of a launch, `probe-l0.log` holds one `[R8] AuthenticationLevel
      as shipped by the control, before Lucarne sets it: N` line. Record N here: ___
- [x] A connection whose authentication is **Default — prompt if failed**, against a host whose
      certificate is not trusted (a self-signed one), shows the control's certificate warning
      before connecting. Before this change it connected in silence.
- [x] The same host with **No server auth** connects without the warning; with **Required** it
      refuses. The user's explicit choice is kept, including 0.
- [x] The editor's first option reads *Default — prompt if failed* in English and *Par défaut —
      demander en cas d'échec* in French.
- [x] `dotnet publish` (release flags) produces a `Lucarne.exe` of about 159 MB, down from
      175 MB, and `bin/Release/…/win-x64/` holds a `fr` folder and no other culture.
- [x] A crash — when one happens — ends `probe-l0.log` with a `[crash]` line naming the thread,
      the type, the HResult and the stack. Nothing to provoke on purpose; a box to tick the day it
      is seen.
- [x] If application shortcuts (`Ctrl+K`, `Ctrl+W`, `Ctrl+Tab`) ever stop responding while a
      session has the keyboard, clicking the Lucarne window brings them back, and the log may
      show `[R6] … hook could not be unhooked … re-armed`.
- [x] Once `probe-l0.log` passes 1 MB, the next line rolls it: `probe-l0.log.1` appears and the
      new `probe-l0.log` starts small. The file can be opened in a viewer while Lucarne runs.

## Motion — palette and InfoBar

What a test can hold is held: the sheet defines exactly three durations, none above 220 ms, and
no view writes a literal one (`MotionTests`). What no test can see is whether it *reads* right.
*Every box below: tried on the reference client with the 0.4.1-rc.2 build, reported 2026-09-06.*

- [x] **The mechanism.** A `Duration` resource named by `{StaticResource RdMotion}` inside a
      control-template storyboard resolves and runs.
      *Observed 2026-09-05 in a stand-alone WPF probe: the animation received 00:00:00.15 and the*
      *target reached opacity 1; `SystemParameters.ClientAreaAnimation` read `True`.*
- [x] `Ctrl+K`: the palette's content fades in and settles upward — a movement, not a slide — over
      what feels like a blink. The acrylic backdrop itself is simply there; only the content moves.
- [x] Escape, Enter on a row, and a click outside all fade the palette out, shorter than it came
      in. It never disappears in one frame from any of the three.
- [x] A second Enter during the fade-out does not change what the first one chose.
- [x] An InfoBar message on an empty bar slides in from just above with a fade. A message replacing
      one already shown swaps its text with no motion at all (watch a reconnect's countdown).
- [x] Hiding the InfoBar fades it out; its own close button, where enabled, closes it at once.
- [x] Row hover in the connection list, on palette rows and on session tabs looks exactly as it did
      before: the same 150 ms fade, now read from the sheet.
- [x] **Windows › Accessibility › Visual effects › Animation effects off**, Lucarne restarted:
      palette and InfoBar appear and vanish at once, and nothing waits. Turn it back on afterwards.
- [x] Nothing over a remote desktop moves, in a tab or a detached window.

## Seen, then fixed — editor height, pane toggle, names, ground

*Every open box below was ticked on 2026-09-06 on David's word, after the 0.4.1-rc.5 build.*

From six screenshots of the running 0.4.1-rc.2 on 2026-09-06 (dark and light; shell, palette,
editor). Held by tests: no literal colour in any view, every icon-only button named
(`ThemeTests`). To be looked at:

- [x] **The mechanism.** A `SizeToContent="Height"` window holding a Grid of Auto / `*` / Auto
      rows with a `ScrollViewer` in the star row, capped by `MaxHeight`, sizes to its content
      while it fits and scrolls the middle past the cap with both Auto rows still on screen.
      *Observed 2026-09-06 in a stand-alone WPF probe, see the note in the commit.*
- [x] `Ctrl+N` on the reference client (1440p): the editor looks exactly as before — same
      height, no scroll bar, Save at the bottom.
- [x] The same editor with the Windows taskbar dragged taller, or on a 768 px-high screen, or at
      150 %: the window stops short of the taskbar, the form scrolls, and the title bar and the
      Cancel / Save buttons never leave the screen.
- [x] The pane toggle at the left of the session label is a plain icon button, not an
      accent-filled square; `Ctrl+B` and the button still fold and unfold the pane, and the
      splitter's width comes back after unfolding.
- [x] The shell's three toolbar icons (reconnect, copy diagnostics, credentials) are the same
      size, and *copy diagnostics* no longer reads as `[]`.
- [x] With Narrator on, tabbing to an icon-only button announces its tooltip text, and a status
      pill announces its word (Connected / Reconnecting / Offline).
- [x] The ground behind a connecting session is black in both themes, as before.
- [x] With no session open, the session area shows a large desktop glyph, *No session open* /
      *Aucune session ouverte*, the *select and press Enter* line, and two key caps — `Ctrl+N`
      and `Ctrl+K` — drawn exactly like the palette's own, in both themes and both languages.
      Opening a session hides all of it; closing the last one brings it back.
- [x] `Ctrl+K`: each command row has its own icon — plus, import arrow, key, side panel, clock —
      and *Close session*, *Reconnect*, *Detach* / *Reattach* and *Save workspace* each theirs
      when a session makes them appear. Connections keep the desktop glyph, open tabs
      the tab glyph.
- [x] The palette's key caps, the pane's row subtitles, the editor's hints and the group headings
      look exactly as they did: the same three sizes, now read from the sheet.

## Driven, then fixed — validation, lists, notices

*Every open box below was ticked on 2026-09-06 on David's word, after the 0.4.1-rc.5 build.*

From driving the 0.4.1-rc.4 on 2026-09-06 (`docs/plans/2026-09-05-full-pass-review.md`,
*Ergonomics*). Held by tests: every rule returns a code and each code is covered
(`ConnectionRulesTests`, `CredentialRulesTests`). To be looked at:

- [x] `Ctrl+N`, Enter on the empty form: the InfoBar lists *Le nom est obligatoire.* and
      *L'hôte est obligatoire.* in French — and in English under `LUCARNE_UI_CULTURE=en-US` —
      and the **Name and Host fields have a red edge**. Fill the name: its edge clears on the next
      Enter, the host's stays.
- [x] Port `0`: the message quotes the range 1–65535 and the port field is marked. *Fixed* mode
      with a 100×100 size: both size fields marked, both ranges quoted.
- [x] *Manage credentials*: the list and its headers are dark in the dark theme and light in the
      light theme; a row still selects and double-click still edits. Same for *Import connections*,
      before and after choosing a source.
- [x] With a session open and *Dynamic* resolution, a notice arriving (arm a delete with `Suppr`,
      let it expire) does **not** resize the remote desktop and writes no `[display]` line to the
      log. With no session, the empty state may move: the slot is given back.
- [x] A detached session window: same test, same result.
- [x] The launch notice *Contrôle RDP v12 prêt* fades out on its own after about eight seconds.
      A warning (an armed delete) or an error stays until acted on.
- [x] Search for a name that does not exist: the message ends with *Ctrl+N pour en créer une.*

## A session that loses its tunnel

Held by tests: the decision itself (`ReconnectGateTests`, eight cases — no VPN, tunnel up, tunnel
down at the first and the last attempt, a code that was never retryable, the schedule running out).
What no test can reach is the tunnel actually dropping under a live session.

*Every box below: tried on the reference client with the 0.4.1-rc.6 build, reported 2026-09-07.*

- [x] Open a session on a connection that names a VPN profile, then **drop the tunnel from Windows**
      while it is connected. Lucarne must stop at the **first** drop — no countdown, no five
      attempts — and the InfoBar must name the profile: *Le profil VPN « X » n'est plus monté.*
      *Verified 2026-09-06 on the reference client with the 0.4.1-rc.6 build.*
- [x] The log carries one line: `… and the VPN profile '…' is not up; retries stopped`.
- [x] Press **Reconnecter**: the same question as a first connection appears, raising the tunnel
      brings the session back.
- [x] Same from a **detached** window, with its own Reconnect button.
- [x] Drop the tunnel **during a countdown** (unplug the network to start one, then drop the VPN):
      the countdown stops at its next tick rather than spending the attempt.
- [x] A connection with **no** VPN profile still retries exactly as before: five attempts,
      2 / 5 / 10 / 30 / 60 seconds.
- [x] A drop that is **not** a network code (a server-side end) still fails as before, without
      blaming the tunnel.

## A docked tab's context menu

Held by tests only in the negative: the labels exist in both languages and no literal text sits in
the markup (`LocalizationTests`, `XamlTextTests`). Everything below is a human's.

- [x] Right-click a docked tab: the menu opens, with Full screen, Detach, Reconnect, Copy
      diagnostics and Close, and the entries are **not all greyed** — the binding through the
      template's logical tree works.
      *Verified 2026-09-10 on the reference client with the 0.4.2-rc.2 build.*
- [x] Right-clicking a **background** tab does not activate it: the session on screen does not
      change, and the entry chosen acts on the tab that was aimed at.
      *Verified 2026-09-10, same build.*
- [x] **Full screen** on a connected docked tab: it leaves the strip, opens in a window of its own
      and goes full screen in one gesture.
      *Verified 2026-09-10, same build.*
- [ ] On a tab whose session is **not connected**, *Full screen* is greyed; on an already
      **detached** tab, *Detach* is greyed too, and *Reconnect* is live only when the toolbar's own
      Reconnect button would be.
- [ ] *Copy diagnostics* from the menu copies **that** tab's diagnostics, not the active one's.
- [ ] English: the five labels read as commands, and the two gesture hints show `Ctrl+Shift+D`
      and `Ctrl+W`.

## Upgrading the database — the copy taken first

The copy itself, its content, its single-file journal, its replacement of an older copy and a
failed copy stopping the migration are covered by `DatabaseBackupTests`. What only a real profile
shows:

- [ ] First launch of this build on a 0.4.2 database (V4): `%APPDATA%\Lucarne\connections.v4.bak`
      appears beside `connections.db`, and `probe-l0.log` has *Database upgraded; the previous
      version was copied to …*. On a database already upgraded by 0.5.0-rc.1 (V5), the copy is
      `connections.v5.bak`.
- [ ] Second launch: no new copy, no line.
- [ ] **The way back works.** Close Lucarne, copy the `.bak` over `connections.db`, start 0.4.2:
      it opens, with the connections as they were.
- [ ] The `.bak` is a single file — no `-wal` or `-shm` beside it after opening it in a SQLite viewer.
- [ ] Make the copy impossible (a folder named `connections.v5.bak.tmp` beside the database, on a
      V5 database): the pane is unavailable, the InfoBar names the backup path, and the database
      is still V5 afterwards. Remove the folder: the next launch upgrades normally.

## Duplicate a connection

The copied fields and the name are covered by `ConnectionCopyTests`. The menu, the palette row and
the editor are not.

- [ ] Right-click a connection: *Duplicate…* sits under *Edit…*, and opens the editor titled as a
      new connection would be, filled in, named *… (copy)*.
- [ ] Cancel: no row is added.
- [ ] Save: a new row appears; the original is untouched. Duplicate the original again: *… (copy 2)*.
- [ ] The copy has the same credential, VPN profile, *raise without asking*, redirections, display
      mode and notes — and is **not** a favourite even when the original is.
- [ ] Palette (`Ctrl+K`) with a connection selected: *Duplicate connection* names it in its
      subtitle. With nothing selected, the row is absent.
- [ ] French: *Dupliquer…*, *(copie)*, *(copie 2)*.

## The VPN tag in the pane

What the tag is driven by was measured before it was built. *2026-09-14, reference home client,
read-only probe (`NetworkChange.NetworkAddressChanged` plus a re-read of the Ppp/Tunnel interfaces):
cutting the reference VPN profile from Windows raised the event at once with the tunnel already
gone from the list; raising it again raised the event with the tunnel already listed; no change
went by without an event.* Whether a slower VPN client reports its interface later is why the
pane also re-reads three seconds after the burst.

The comparison that decides whether anything changed is covered by `VpnRequirementTests`. The
rest is a human's.

- [ ] A connection with **no** profile: no tag, and the name keeps its width.
- [ ] Tunnel **up**: a muted *VPN* tag before the state pill; its tooltip names the profile as
      connected.
- [ ] Cut the tunnel from Windows (not from Lucarne): within a few seconds the tag turns to the
      warning colour with the warning sign, the tooltip says not connected, and `probe-l0.log` has
      one *VPN state changed* line — not one per notification.
- [ ] Raise it again from Windows: the tag goes back to muted, one more line.
- [ ] *Raise it without asking* on a ticked connection: the tag follows the tunnel Lucarne raised.
- [ ] A Wi-Fi change or a sleep/resume with no VPN involved writes no *VPN state changed* line.
- [ ] Searching, adding or editing a connection (the pane rebuilds): the tags are still right.
- [ ] Light and dark themes: the warning colour reads on both; the muted tag is not invisible.
- [ ] French: the tooltip reads *Le profil VPN « … » est connecté* / *n'est pas connecté*.

## Connect on a connection whose tab has ended

All in `Lucarne.App`, so none of it is covered by an automated test. The VPN decision itself is
`VpnConsent`'s, and its tests still hold.

- [ ] Sign out of a remote session (tab lands in *Idle*), then **double-click** its connection in
      the list: the tab comes forward and reconnects. `Enter`, *Connect* in the row menu and the
      palette row do the same.
- [ ] Cancel a retry countdown (tab lands in *Failed*), then double-click the connection: it
      reconnects.
- [ ] Double-click a connection whose tab is **connected**: the tab only comes forward — no flash,
      no reconnection. Same while a retry is **counting down**: the countdown carries on.
- [ ] A connection with *Raise it without asking*, tunnel cut from Windows, tab ended: double-click
      it — the notice names the tunnel, the tunnel goes up, the session reconnects, and
      `probe-l0.log` has one *raising … without asking* line. Now do it again, **double-clicking
      several times while the tunnel is dialling**: still one *raising* line and one attempt.
- [ ] Same, on a connection **without** the box: the question is asked once; *Cancel* leaves the
      tab ended, with the warning in the status bar.
- [ ] While that dial is running, press *Reconnect* on the toolbar: nothing more happens. The
      tab's own menu shows *Reconnect* greyed out until the dial is over.
- [ ] A **detached** session that has ended: *Reconnect* in its own window, then double-click its
      connection in the shell's list during the dial — one attempt only.

## Review follow-ups (2026-09-25)

*Ticked 2026-09-28: tested by hand on 0.7.0-preview3, on the client and on a server.*

### Import and security

- [x] Import a `.rdp` holding `authentication level:i:0` and `drivestoredirect:s:*`: the
      preview row warns about both, and the imported connection has drives off and the
      default server authentication. Connecting to a host with an untrusted certificate
      shows the control's warning.
- [x] Import `full address:s:[::1]:3390`: host `::1`, port 3390.

### Sessions and VPN

- [x] Detach a tab on a 1366×768 screen at 175 % (or any work area under 640×480 DIP):
      the window opens, sized to the screen; Lucarne does not close.
- [x] Cancel a reconnection while an attempt is in flight, on a host that stays down: the
      tab stays *Failed* and no new countdown starts.
- [x] A VPN profile with a wrong saved password: dial it twice in a row from Lucarne.
      The second attempt reports Windows' error again, not 602 "port already open".
- [x] Close and reopen twenty tabs: Lucarne's handle count (Task Manager, *Handles*
      column) comes back to about where it started.

### Keyboard

- [x] Inside a connected remote desktop, press `Ctrl+W` once: nothing closes, the status
      bar asks for a second press. Press it again within 3 s: the session closes. On a
      tab that is not connected, one press closes it.
- [x] Same in a detached, full-screen window.
- [x] `Tab` reaches the session tabs and the workspace rows. On a tab: `Enter` activates,
      `Delete` closes, `Shift+F10` opens its menu. On a workspace: `Enter` opens, `Delete`
      asks to delete.
- [x] Credentials window: `Escape` closes, `Enter` edits, `Delete` arms then deletes
      within 5 s; after 5 s the button goes back to *Delete*. An empty vault shows the
      empty-state sentence.
- [x] Connection editor: change a field, press `Escape`: the discard question appears,
      *No* is the default and keeps the form. Unchanged form: `Escape` closes at once.
      The title reads *New connection* or *Edit "…"*.
- [x] Palette with a connection selected in the pane: *Edit connection* opens the editor,
      *Delete connection* arms the delete (then `Delete` confirms). *Update workspace*
      appears for each workspace while sessions are open.
- [x] Narrator reads every editor field by its label, and both search boxes by their
      placeholder.
- [x] `Ctrl+K` → *About Lucarne*: the version matches the release (a development build
      reads 1.0.0+commit), the links open the browser, *Open the log folder* opens
      `%APPDATA%\Lucarne\logs`, *Copy the details* pastes five lines. `Escape` and `Enter`
      close it. Opened from a detached window, it appears on that window's monitor.

## Export and import of the configuration

*Ticked 2026-09-28: tested by hand on 0.7.0-preview3.*

- [x] *Export the configuration…*: the file opens in a text editor, lists the connections,
      workspaces and credentials, and holds no password, blob or entropy.
- [x] Import that same file: the confirmation says nothing is new; nothing changes.
- [ ] On a second Windows account (or after deleting the connections), import it: the
      confirmation names the credentials the connections used; they arrive without one, even
      when a credential here has the same label; the workspaces open the right connections.
- [ ] Same import with a connection that has server authentication off, drives shared or
      *Raise it without asking*: the confirmation counts it, and the editor shows the three
      settings back at their defaults.
- [x] Hand-edit the file (`"format"` changed, broken JSON): the import says it cannot read
      it and writes nothing.

## Lucarne inside a Lucarne

*Ticked 2026-09-28: tested by hand on 0.7.0-preview3.*

- [x] Local Lucarne connected to a machine that runs Lucarne; tick *Send Lucarne's
      shortcuts to this remote desktop* on that connection. Click into the remote desktop,
      press `Ctrl+K`: the **remote** palette opens (its About shows the remote version).
- [x] Same session, `Ctrl+W`, `Ctrl+Tab`, `Ctrl+B`: all act on the remote Lucarne.
- [x] Click the local pane: `Ctrl+K` opens the local palette again.
- [x] Detached and full screen: `Ctrl+Alt+Pause` still leaves full screen locally.
- [x] Untick the box: the local Lucarne takes the shortcuts again, as before.

## All monitors

On a machine with two monitors or more. *Measured 2026-10-29 with a throwaway build (1920×1080 left
of a 5120×1440 primary, both at 100 %): the server granted 2 monitors with the local layout, the
control grew a 5120×1440 request to 7040×1440 at logon, and the taskbar only went under the window
once it was marked full screen.*

- [ ] Connection in *All monitors* display mode, opened from the pane: it connects in its tab,
      then detaches into full screen over every monitor. The log shows
      `[display] remote monitors: 2, layout matches local: True`.
- [ ] On the remote side, display settings show one monitor per local one. A maximized window
      fills one monitor; the remote taskbar is on the primary monitor.
- [ ] The local taskbar is hidden on every monitor while the session is active.
- [ ] The connection bar appears at the top of the **primary** monitor.
- [ ] `F11`: the window leaves full screen, shows the whole desktop shrunk, the local taskbar is
      back. `F11` again: every monitor covered again.
- [ ] Each way out brings the local taskbar back: `Ctrl+Alt+Pause`, the bar's button, *Reattach*.
- [ ] *Only once the branch carries the full-screen reconnection fix (`fix/fullscreen-reconnect`):*
      a short network cut: the automatic reconnection keeps full screen, still two monitors, and
      the local taskbar stays hidden during the countdown.
- [ ] A workspace holding an *All monitors* connection saved as detached: one window only, in
      full screen over every monitor.
- [ ] Switch the connection to *Dynamic* while its session is open in full screen: nothing changes
      until the next connection — `F11` still brings the local taskbar back, `F11` again still
      covers every monitor, and resizing the window out of full screen does not renegotiate the
      resolution (no `UpdateDisplay` line in the log). *Reconnect*: the session is then an ordinary
      Dynamic one, on one monitor.
- [ ] A *Dynamic* connection, detached, `F11`: full screen on one monitor, as before.
- [ ] Import a `.rdp` file containing `use multimon:i:1`: the connection is in *All monitors*.
- [x] Close an *All monitors* session from full screen a few seconds after the remote desktop
      appears, five times in a row: Lucarne never stops responding. *Ticked 2026-10-29: destroyed
      straight away, the control hung in two closes out of three; destroyed a second later, five
      out of five went through.*
- [ ] Quit Lucarne while an *All monitors* session is open in full screen: it exits within a
      few seconds and leaves no process behind.

## Updates

Needs a throwaway release on the test channel: build with `-p:UpdateChannel=test`
(repository `dasimon/lucarne-update-test`) and a version lower than the release it will find.
Never test against a real release of `dasimon/lucarne` from the machine in daily use.

- [ ] **Writable folder.** Run the older build from a folder you own. The banner appears within
      about 10 seconds with the release's version; *Update* shows a progress bar, then Lucarne
      restarts on the new version (*About* shows it) and `Lucarne.exe.old` sits beside it.
      After the next launch the `.old` file is gone, and `%LOCALAPPDATA%\Lucarne\update\`
      is gone or empty.
- [ ] **Protected folder, elevation accepted.** Same, from `C:\Program Files\Lucarne` or
      similar: the UAC prompt names Lucarne, the update installs, Lucarne restarts
      **not elevated**. `Lucarne.exe.old` stays beside it after the next launch and is gone
      after the next Windows restart. The elevated step logs to
      `%APPDATA%\Lucarne\logs\probe-l0-apply-update.log` (the main log names that file) and
      says the `.old` file will be deleted at the next restart.
- [ ] **Closed during the download.** With a session open, *Update*, then close Lucarne while
      the progress bar runs: it closes, nothing is asked about sessions, the executable is
      unchanged, and Lucarne does not start again on its own.
- [ ] **Protected folder, elevation refused.** Cancel the UAC prompt: the banner says the verified
      file is in *Downloads*, the folder opens, the installed executable is unchanged, and the
      offer is still there.
- [ ] **Wrong hash.** Publish a release whose `SHA256SUMS` does not match the executable: the
      banner says "The update failed (the downloaded Lucarne.exe does not have the hash
      SHA256SUMS lists). Lucarne is unchanged.", nothing is installed, and the downloaded
      file is removed.
- [ ] **Digest that disagrees with `SHA256SUMS`.** Publish a release where GitHub's digest of the
      asset differs from the `SHA256SUMS` line (for instance a `SHA256SUMS` edited after upload):
      the banner says the update failed because `SHA256SUMS` and the GitHub API give different
      hashes, refused before the executable is downloaded (no progress bar), nothing installed.
- [ ] **Another instance.** Start a second Lucarne from the same executable, then *Update*: the
      banner says another Lucarne is running from this file, and nothing is downloaded.
- [ ] **On a shared machine** (two Windows sessions on the same executable): the other user's
      Lucarne blocks the update in the same way, and the banner says it may be another user's.
- [ ] **Network cut during the download.** Disconnect after the progress bar has started: the banner
      reports the failure, the executable is intact, the partial file is removed, and *Update*
      works again once the network is back.
- [ ] **Development build.** A build without `UpdateChannel`: no banner, no request to GitHub in
      the log, no *Check for updates automatically* in the palette, and in *About* the button is
      greyed with "Development build".
- [ ] **A session opened while the UAC prompt is up** (protected folder): after accepting, Lucarne
      asks again about the new session. *Yes*: restart. *No*: the window stays, the banner says
      the new version starts when Lucarne is closed, and closing it starts that version.
- [ ] **Open sessions at the start.** With a session open, *Update* asks first; *No* changes
      nothing. With *Reopen last session at startup* on, the session comes back after the restart.
- [ ] **The UAC prompt can open behind the window**: the banner stays on "Installing…" until it
      is answered, with no timeout; the prompt is reachable from the taskbar.
- [ ] **Folded pane.** With the connection pane folded (`Ctrl+B`), the session bar shows *Update
      available*, with the version in its tooltip; no session resizes when it appears. Clicking it
      unfolds the pane on the banner, and the button goes. Hiding the banner hides the button too.
- [ ] **Hiding.** The close button on the banner hides that version until the next launch. *About*
      → *Check for updates* shows it again.
- [ ] **Manual check.** *About* → *Check for updates*: "You have the latest version." on the newest
      release; the version and "the banner in the main window offers it" when a newer one exists;
      "Could not reach GitHub" with the reason when the network is cut. It works with *Check for
      updates automatically* turned off.
- [ ] **Off switch.** Turn *Check for updates automatically* off in the palette, restart: no
      request in the log after 10 seconds or at any later time; on again, a check follows.
- [ ] **Hourly.** Leave Lucarne open: `[update] latest release` comes back in the log about
      every hour after the first check. (Once a day until 1.2.3: a release published just after
      startup stayed unseen for a whole working day.)
- [ ] **Managed workstation (Defender attack surface reduction).** From a folder such as
      `C:\Programmes <company>`, with an ASR policy pushed by Intune: the update is not blocked
      (no event 1121 for `Lucarne.exe` in *Microsoft-Windows-Windows Defender/Operational*), and the new executable starts.

## WebAuthn redirection

The control has no WebAuthn setting. Lucarne passes `System32\WebAuthn.dll` to `PluginDlls`, as
`mstsc` does, a use Microsoft does not document. Measured on 2026-11-09 against a closed port
(control 10.0.26100): the DLL loads at `Connect` only when named there. What follows is what
that measurement could not show. Run the sign-in tests from a PC you are sitting at: from inside
an RDP session, "local" is itself remote.

*The first two boxes were ticked on 2026-11-09 on David's word, from a home PC to a Windows 11 PC
at the office, with a passkey on an Android phone through the QR code. Android then reported "an
error occurred" although the sign-in had completed; it does the same with `mstsc`, so it is not
Lucarne's. The fourth and sixth were read from the log and the database of a real upgrade. The
fifth and seventh were checked the same day on the real editor window and import view model over a
throw-away database, in English and French; the tooltip was opened by code rather than by hovering,
and the import window itself was not shown.*

- [x] Session to a **Windows 11** machine, switch **on**: open `login.microsoft.com`, choose a
      passkey. The Windows Security prompt appears **on the local PC**, over the session, and
      the sign-in completes with Windows Hello, a local key or a QR code shown locally.
- [x] Same test, switch **off**: the prompt stays **on the remote PC**.
- [ ] Server where the policy **Do not allow WebAuthn redirection** is enabled, switch on: the
      session connects normally and the prompt stays on the remote PC.
      *Not run for 1.2.0: no server with this policy was available.*
- [x] Switch on: the log has `[webauthn] PluginDlls set to …\WebAuthn.dll`, and no
      `PluginDlls refused`. Connecting shows **no dialog** it did not show before.
- [x] Editor, in English and French: the label reads like `mstsc`'s and fits its row, the
      tooltip shows over the row, and the section's summary names WebAuthn only while it is on.
- [x] Upgrading a V7 database: `connections.v7.bak` is written, every connection keeps its
      settings and has the switch on.
- [x] Importing a `.rdp` with `redirectwebauthn:i:0`: the connection has the switch off and the
      preview does not count that line as ignored.

## Build prerequisites (any lot)

*Ticked 2026-09-06: the CI runs on PRs #2, #3 and #4 built a clean clone with 0 warnings, and the release publish is win-x64.*

- [x] A clean clone builds with `dotnet build Lucarne.sln` on a machine that has the
      Windows SDK or the .NET Framework 4.8 Developer Pack (`TlbImp.exe`). Without it
      the interop generation target fails with a clear message, not a silent skip.
- [x] `dotnet build Lucarne.sln` produces **zero warnings**.
- [x] Build is x64. **ARM64 is out of scope for v1**: the interop is generated with
      `/machine:X64`. Do not publish an ARM64 artefact without redoing this checklist.
