# Formats shared by ConNet for Windows and Android
Source of truth: the PC code named in each section. Change both sides together and raise the version.

## 1. Filter lists (`src/Filter`)
- Input: uBlock Origin / Adblock Plus / AdGuard text, UTF-8, one rule a line. Built-in lists (id, address, licence): `ListStore.Builtin`; each is downloaded from its maker, never bundled.
- Option `lists.on`: words separated by spaces, a list id turns it on, `!id` = user trusts a list they added. `lists.custom`: JSON `[{url,name}]`, https only. `filters.mine`: own rules (trusted).
- Network rules: `||host^`, `|start`, `end|`, `*`, `^`, `/regex/`, `@@` exceptions; `$` options script image stylesheet font media xhr websocket ping subdocument document popup other, `third-party`, `domain=`, `match-case`, `important`, `badfilter`, `redirect=`, `removeparam=`, `elemhide`, `generichide`, `specifichide`.
- Page rules: `##css`, `#@#`, `:has-text()` and other procedural selectors, `##+js(name, args)`. Supported scriptlet names: `Scriptlets.Alias`; `rpnt` only from trusted lists.
- The compiled file (`Engine.Load`) is a private cache of the PC app; it is not exchanged.
- Test data for both sides: `tests/unit/FilterTests.cs`.
## 2. Sync over the local network (`src/Sync`)
- QR: `cnsync:1:<code>:<ip,ip>:<port>`. Code: 20 characters of `0123456789ABCDEFGHJKMNPQRSTVWXYZ` (100 bits), valid 10 minutes, once. Reading: drop `-` and spaces, O→0, I/L→1.
- Pairing key = PBKDF2-SHA256(code, "hn-sync pair v1", 60000, 32 bytes); key id = first 8 bytes of SHA256("hn-sync id" ‖ key).
- Finding the PC again: UDP `HNS1?` + 8-byte key id → `HNS1!<port>`.
- TCP handshake: client sends "HNS1" ‖ keyId(8) ‖ random(32) ‖ P-256 public X‖Y(64). Server answers random(32) ‖ public(64) ‖ HMAC-SHA256(key, "srv" ‖ tr), tr = SHA256(first message ‖ random ‖ public). Client sends HMAC(key, "cli" ‖ tr). Keys = HKDF(key, SHA256(shared X), "hn-sync/1" ‖ tr, 64): first half client→server.
- Exact concatenation order: read `Kdf.Hmac`/`Kdf.Cat` in `Crypt.cs`; the byte strings above ("HNS1", "hn-sync …", "HNF1") are fixed constants, not the app name.
- Frames: length (4, big endian) ‖ AES-256-GCM(ciphertext ‖ 16-byte tag), nonce = 12 bytes with the frame counter in the last 8. Body = JSON object with `m`.
- `pair {name}` → `{ok,id,key(base64),name}`: from then on that key. `sync {marks,tabs,opts}` → same fields merged + `inbox` (addresses sent to the phone). `send {url}`, `rename {name}`, `bye`.
- `tabs`: `[{u,t}]`, max 300, never private tabs. `opts`: `{key:[value, ms]}`, the later change wins; values that loosen security are refused on arrival (`SyncOpts.Loosens`). Per-device options (style, memory limits, folders …) are not sent.
- `marks`: `{v:1, nodes:[{id,p,t,pos,m,a,u?,w?}], gone:{id:ms}}`; no `u` = folder; roots `bar`, `other`, `phone` as in `Bookmarks.Roots`. Merge: later `m` wins, ties by JSON text; `gone` removes older ones.
## 3. File `.cnsync` (`SealedFile`)
"HNF1" ‖ salt(16) ‖ PBKDF2 rounds(4, big endian) ‖ nonce(12) ‖ AES-256-GCM(JSON `{v,marks,opts,tabs}`), the 36-byte head is the additional data. Password ≥ 8 characters.
## 4. Words
탭 · 주소 · 한눈에 보기 · 그룹 · 미리 보기 · 모음 · 분할 · 쉬는 탭 · 임시 탭 · 바뀐 내용 · 방문 경로 · 페이지 고치기 · 메모리 사용량. Styles: 일반 방식 / ConNet 방식 (option `style` = `normal` / `connet`, chosen by the user, no preselection).
## 5. Fixes to a page (`페이지 고치기`), file `.cnfix`
State: agreed 24 Dec, PC code in 0.9.6 (`src/Store/Fixes.cs`). Fields may still be added; readers skip what they do not know.
- UTF-8 JSON: `{v:1, kind:"connet-fixes", rules:[…], gone:{id:ms}}`. One rule: `{id, m, on, site, path, sel, was, do, …}`.
- `id`: 8 hex digits. `m`: changed at, ms since 1970 (later wins, ties by JSON text; `gone` removes older ones, as for bookmarks). `on`: false = kept but not used.
- `site`: site name without subdomain rules, matched like the per-site settings (`example.com` also covers `www.example.com`). `path`: "" = every page of the site, else a path that may end in `*` (`/news/*`); compared without `?` and `#`.
- `sel`: CSS selector of the element, at most 400 characters. Making one: a unique `#id` without digits runs of 4+, else a unique tag + up to 2 classes, else `parent > tag:nth-of-type(n)` upwards until unique. `was`: first 60 characters of the element's text when the rule was made; only shown to the user, and used to warn when the element looks different now.
- `do` and its fields, all sizes in CSS px:
  `hide` · `move` `{x,y}` shift from the original place · `size` `{w,h}` (0 = leave) · `zoom` `{z}` 0.3–3 · `color` `{fg,bg}` `#rrggbb` or "" · `name` `{text}` replaces the element's own label and keeps pictures inside · `text` `{text}` replaces everything in the element, plain text, line breaks kept.
- Several rules may share one `sel`; they apply in list order. Never put anything else than these fields into the page: colours and numbers are checked, text goes in as text (`textContent`), no HTML, no `url()`.
- Rules act on late content too (watch for new elements), and "show the original" switches all rules of the page off until the page is left.
## 6. Followed pages (`바뀐 곳`), file `.cnfollow`
- `{v:1, kind:"connet-follow", items:[…], gone:{id:ms}}`. Item: `{id, m, url, title, sel, hint, every, tell, snaps:[{t, text}], nums:[[t, value]], unit}`.
- `sel` "" = whole page, else the part (selector as in 5), `hint` = first 80 characters of that part when it was chosen: if `sel` finds nothing, look for the smallest element whose text starts like `hint`; if that fails too, report "그 부분을 찾을 수 없음" and keep the old text (never show it as "everything gone").
- `every`: minutes between checks, 0 = only by hand; allowed 0, 15, 60, 360, 1440, 10080. `tell`: notify. Checks load the page with the user's normal cookies, never in private mode.
- `text`: visible text, one line per block, spaces collapsed, empty lines and lines that only say how long ago something was (`3분 전`, `2 hours ago`) left out; at most 3000 lines / 200 000 characters. The last 12 different texts are kept.
- Comparing two texts: longest common lines. A removed and an added line at the same place that are equal after replacing every number by `0` = **other number** (old → new). Other removed lines = **gone**, other added lines = **new**.
- `nums`: only when the followed part holds exactly one number, or the user picked one; value without grouping commas, `unit` = the characters right after (or a currency sign right before) it. At most 1000 points; a point only when the value changed, plus the last check.
- Also written by the PC (0.9.6, `src/Store/Follows.cs`): `num` = the number picked for the chart: its line with every number replaced by `0` + `|` + which number of that line; `last` checked at, `seen` looked at, `err` why the last check failed, `box` container.
## 7. Path of visits (`방문 경로`), file `.cnpath`
- `{v:1, kind:"connet-path", name, nodes:[{id, p, u, t, at, how}]}`: an exported branch; the first node has `p:""`.
- `id`: 12 hex digits. `p`: the page this one was opened from (link, form, new tab from a link, window.open). `how`: `link`, `new` (opened in a new tab), `typed` (address, search, bookmark: starts a new tree, `p` is ""), `moved` (the site sent the browser on). Going back and forward makes no node; a link followed after going back hangs under the page it was followed from, so branches appear by themselves. Opening the same address again from the same page updates `at` instead of adding a node.
- Private tabs are never recorded. Deleting history deletes the nodes of that time or site; children move up to the parent.
- Words of the page text (opt-in, for search) stay on the device and are not in the file.
## 8. Board (`모음판`), file `.cnboard`
- ZIP: `board.json` + `files/<sha256 of the content>.<png|jpg|webp|gif>`. `board.json`: `{v:1, kind:"connet-board", boards:[{id, name, m}], items:[…], gone:{id:ms}}`.
- Item: `{id, b, m, at, k, text, href, cols, file, url, title, spot, pos}`. `k`: `text`, `image`, `link`, `row` (a table row, cells in `cols`, header names in `heads`), `note` (written by the user). `url`, `title` = the page it came from; `href` = target of a `link` (its label is `text`). `b` = board id, `at` = collected at, `pos` = order (number, the middle of two neighbours when moved).
- `spot`: where it came from: `{q, pre, post, sel, y}` = exact text (≤ 200), 30 characters before and after, selector, scroll position. Jumping back tries `q` with `pre`/`post`, then `sel`, then `y`.
- Pictures are stored as they were loaded. Windows takes them from the engine without asking the site again; the Android engine does not hand them out, so the phone requests the picture once more, the way the page did. Private tabs: only when the user adds something by hand; then without `url`, `title`, `spot` (`href` of a link stays).
## 9. Carrying 5, 6 and 8 between PC and phone
- In `sync` (section 2) both sides add `can:["fix","follow","board"]`; only what the other side lists is sent, under the same names (`fix`, `follow`, `board`) with the objects above (`board` without pictures; a missing picture is asked for with `file {h}` → `{data(base64)}`, at most 8 MB). Older versions ignore the extra keys.
- As files: "보내기" writes the file, "가져오기" shows what is in it (sites, number of rules or items) before anything is taken over; imported fixes start switched on only after that screen.
## 10. Saved places (`나중에 볼 자리`) and notes on pages (`붙인 쪽지`), file `.cnpins`
- JSON: `{v:1, kind:"connet-pins", pins:[…], gone:{id:ms}}`. Pin: `{id, k, m, at, url, title, spot, text, dx, dy, shut}`. `k`: `later` (one per page, an optional memo in `text`) or `note` (`text` = the note, at most 10000 characters; `dx`, `dy` = moved by the user, CSS px; `shut` = folded).
- `spot` as in section 8, and: `top` = height of that line in the window (px), `p` = how far read (0 to 100), `v`, `d` = position and length of the video being watched (seconds), `fx`, `fy` = place inside `sel` (0 to 1) when there is no text.
- A page is its address without `#…` (except `#/…` and `#!…`). Nothing is written for private tabs. Merging: the later `m` wins; `gone` is dropped when a file is imported by hand.
- Shared page code: `src/Scripts/here.js` (reads the place), `spot.js` (goes there), `pins.js` (shows notes), `find.js`, `ctx.js`, `sel.js`.
