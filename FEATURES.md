# ConNet features and their honest state
State: **tested** = automatic test on Windows · **works** = written and seen working, no full test · **written** = code exists, not tried · **planned** · **not possible** + reason. Android column is kept by the Android side.

| Feature | Form in ConNet | Windows | Android |
|---|---|---|---|
| Two styles, switch any time | choice at first start, Settings › 모양과 테마 | tested | |
| One bar: tabs, address, tools | ConNet style, bottom or top | tested | |
| One input for everything | says what Enter will do | tested | |
| Quick menu, 8 directions | hold / right click / drag on the address | tested | |
| Overview | movable previews, groups, search, list, split by placing side by side | tested | |
| Edge drag for back / forward | page follows the finger | tested (simulated touch) | |
| Pinch to overview, 2 / 3 finger tap | re-assignable | tested (simulated touch) | |
| Back / forward without reloading | pages kept in memory (the last 1 to 3 of a tab by RAM and memory limit), also across the new tab page | tested | |
| Security risk allowed per address | "Don't warn about this page again" on certificate and http warnings; scheme + host + port + certificate + kind of problem, warns again with the reason when one changes; `now://risks`, address field menu, Alt+Shift+I; `src/Store/Risks.cs`, `src/Web/TabRisk.cs`, `android/…/Risks.kt`, shared cases in `tests/risks.tsv` | tested | |
| Frequent words and sites | completed in place while typing, list with delete / undo / never again, `now://learned`; rules in `src/Store/Habits.cs` and `android/…/Habits.kt`, shared cases in `tests/habits.tsv` | tested | |
| Link preview | Shift+click, hold with the finger, menu | tested |
| Own dialogs, error, certificate, print and PDF screens | nothing from the engine's interface | tested (print box: works) |
| Settings start page | five controls with their effect in one sentence, undo | tested |
| Pen lasso | | planned | |
| Ad and tracker blocking, scriptlets, hiding | per site | tested | |
| Third-party cookies, fingerprint noise, GPC, link cleaning, https first | per site | tested | |
| One navigation per visit | tracking parts and http → https are changed by an internal redirect (PC) or by the page itself (phone), loop guard, Back skips pages that moved on by themselves; `src/Web/TabHop.cs`, `android/…/Turn.kt` | tested (`tests/navsite.py`, 145 real sites on the PC, 24 on the phone) | |
| YouTube ads: switch, strength, kinds, channel exception, automatic and manual workaround, sponsor segments | Settings › 유튜브 광고, site menu on YouTube; `src/Scripts/yt.js`, `src/Web/Yt.cs` | tested (own copies of the data; real videos signed out: start and mid-roll, Shorts, playlist, embedded) | |
| CPU limit | whole engine, hard | tested | |
| Memory limit | hard per page, soft for all tabs | tested | |
| Resting tabs | sleep, then unload | tested | |
| Game mode | | tested (game detection simulated) | |
| Sessions, crash restore, closed tabs | | tested | |
| Downloads: pause, resume, keep after closing the tab | | tested | |
| Split view, up to 4 | | tested (2) | |
| Side panel, notes | | tested | |
| User scripts, styles, extensions | extensions only from an unpacked folder: engine limit | tested | |
| Profiles, containers | | tested | |
| Command line, JSON | | tested (tabs, open) | |
| Phone sync, encrypted file | see FORMATS.md | file: tested, phone link: written | |
| Reader, full-page capture | | works / tested |
| Bar on any side, own width, auto-hide | Settings › 모양과 테마 | tested | |
| Tabs dragged to a place in another window, or out to a new one | page keeps running | tested (simulated mouse) | |
| Share per tab, memory limit, resting tabs in the side panel | click the memory number in the bar | tested | |
| Verify before showing, copying or exporting passwords | Windows Hello, else the Windows password; `src/Store/Verify.cs` | tested with a stand-in; real prompt not shown in tests | |
| Own password store and fill box | Settings › 비밀번호; DPAPI, never in private tabs | tested | |
| English | Settings › 모양과 테마 › 언어 | tested | |
| Videos in floating windows | button on the video, Alt+P, tab and video menu; also players embedded from other sites; several at once, seek, 10 s, speed, volume, subtitles, next, side by side, sound from the chosen one, place and size per monitor, opacity, click-through, never takes focus; `src/Scripts/pip.js`, `src/Web/TabPip.cs`, `src/Ui/Floats.cs` | tested (opacity and click-through: window state only) | |
| Floating window by itself when the tab changes or the window is minimised | off at first, per site | tested (tab change) | |
| Followed pages (바뀐 곳) | page menu, selection, tab menu, now://follow, new tab page; whole page or one part, exact differences, number history as a chart, notice without focus, marks on the page, file; `src/Web/Watch.cs`, `src/Store/Follows.cs` | tested (own pages) | |
| Edit a page (페이지 고치기) | page menu, site menu, now://fixes; hide, move, resize, zoom, recolour, rewrite, undo, original, per page or site, file; top document only, not inside frames; `src/Web/TabFix.cs`, `src/Scripts/fix.js`, `fixedit.js` | tested (own pages, simulated mouse) | |
| Browsing paths (방문 경로) | history, tab menu, back button menu, now://path; tree, branch as tab group, names, text search opt-in, file; `src/Store/Trail.cs` | tested | |
| Saved places (나중에 볼 자리) | Alt+L, page menu, now://later; exact line at the same height, video position, memo, file; `src/Store/Pins.cs`, `src/Web/TabPins.cs`, `android/…/Pins.kt`, shared page code `here.js`, `spot.js`, `find.js`, `ctx.js` | tested (own pages; video position: written) | tested (emulator) |
| Notes on pages (붙인 쪽지) | Alt+N, page and selection menu; closed shadow root in the isolated world, written outside the page; drag, fold, search, file; `src/Scripts/pins.js`. Top document only | tested | tested (emulator) |
| Reset all settings with a copy to go back | Settings › app; the last 10 copies are kept | tested | tested (emulator) |
| Board (모음판) | Alt+B, right-click menus, drag into the side panel, now://board; text, picture, link, table row, note; jump back to the exact text, sort, table, compare, MD / HTML / CSV / .cnboard; `src/Store/Boards.cs`, `src/Web/TabBoard.cs` | tested (own pages; drops simulated) | |
| Compare two pages (나란히 비교) | tab menu, main menu; scroll by matching text, numbers and words marked, tables joined by row name, list, fresh copy; top document only; `src/Web/Compare.cs`, `src/Scripts/cmp.js` | tested (own pages) | |
| Sound per tab (소리 나누기) | Alt+S, tab menu; volume, balance, speed, turn down the others, stop all / resume; balance only where the site allows it; `src/Web/TabSound.cs`, `src/Scripts/snd.js` | tested by values, not by ear | |
| Disappearing tab (사라지는 탭) | Ctrl+Alt+N, link menu, new tab menu; own in-memory storage, countdown, close when left, keep; `src/Web/TabGone.cs` | tested | |
| Now app web pages | new tab page, address box, now://nowapps; port files, else GET / on ports of own programs; home network only on request; fingerprint remembered; `src/Web/NowWeb.cs` | tested (network answers simulated) | |
| Read aloud, QR, page dark mode, save as PDF | | tested | |
| Developer: request log, rules, cookies, storage, folder server | | written | |
| Extension store install | | not possible: WebView2 only loads unpacked extensions | |
