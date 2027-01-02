# 바뀐 점
## 0.14.2

유튜브 안내창의 내용만 숨기지 않습니다. Windows에서 다른 창의 배경이나 스크롤 설정을 강제로 지우지 않습니다.

---

Keep YouTube modal content visible and let dialogs release their own backdrop and scroll lock.

## 0.14.1

광고 차단을 끄면 필터 목록으로 링크에서 값을 지우지 않습니다. Windows에서 뒤늦은 숨김 처리를 막고 Android에서는 새 창을 연 사이트의 설정도 확인합니다.

---

Disabled ad filtering no longer strips link parameters using filter lists. Windows ignores late hiding requests and Android respects popup source preferences.

## 0.14.0

- 유튜브 광고 차단기 v2.5는 광고 재생 중에만 소리를 끄고 건너뛰기를 찾습니다. 자동 재시도는 선택한 방법을 덮어쓰지 않습니다.
- 표준 차단에서 일반 사이트 자체 요청을 보호하고 시작 화면과 창 아이콘을 바꿨습니다.

---

- YouTube ad blocker v2.5 handles ads without seeking the content video. Retries preserve the selected method.
- Standard blocking protects first-party requests on ordinary sites. Updated launch and window artwork.

## 0.13.2
- Windows에서 소리를 재생할 때 볼륨 믹서에 ConNet 이름과 아이콘을 표시하도록 요청합니다.

---

- Label active WebView2 audio sessions with the ConNet name and icon in the Windows volume mixer.

## 0.13.1
- PC의 탭 또는 분할선을 오른쪽 클릭해 좌우 2분할, 상하 2분할, 3분할, 4분할을 고릅니다. Ctrl+Shift+F2부터 F5까지 순서대로 대응합니다. 화면에서 빠진 탭은 닫지 않습니다.
- 휴대폰은 두 탭을 연 뒤 메뉴에서 좌우, 상하, 자동 배치를 고릅니다. 반반 보기로 돌아갈 때 손잡이도 가운데로 옮깁니다.

---

- Right-click a tab or divider to switch between side-by-side, stacked, three and four panes on Windows. Ctrl+Shift+F2 through F5 select those layouts. Extra tabs stay open.
- On Android, choose side-by-side, stacked or automatic orientation for two tabs. Equalizing the panes now resets the divider too.

## 0.13.0
- PC 메뉴의 멀티 뷰에서 탭을 네 개까지 추가하고 칸 크기를 균등하게 맞출 수 있습니다. 두세 칸에서는 방향도 바꿀 수 있습니다.
- 휴대폰 메뉴에서 같은 모드의 웹페이지 두 개를 함께 보고, 옆 탭을 바꾸거나 반반 보기로 되돌릴 수 있습니다.
- PC 설정에 분류별 바로가기를 추가하고 휴대폰은 빠른 설정과 전체 설정으로 나눴습니다.

---

- Choose up to four tabs in Multi-view on Windows, equalize pane sizes or rotate a two- or three-pane layout.
- Pair two pages in the same mode on Android, replace the second tab or reset the divider.
- Jump to settings sections on Windows and switch between Quick settings and All settings on Android.

## 0.12.1 (2027-01-02)
휴대폰에서 **새 탭으로 열리는 링크를 누르면 앱이 통째로 닫히던 것**을 고쳤습니다. 검색 결과나 뉴스처럼 새 탭으로 열리는 링크가 많은 곳에서 자주 일어났습니다

- 까닭: 링크의 주소를 안전한 주소(https)로 바꾸거나 추적용 꼬리를 뗄 때, 페이지 엔진이 "이 주소로 가도 되나요" 하고 묻는 도중에 새 주소를 열었습니다. 새 탭에서는 그 순간 엔진이 앱까지 끝냈습니다. 이제 대답한 뒤에 엽니다. 0.12.0 에서도 쇼핑 · 은행 같은 사이트를 새 탭으로 열 때 일어났습니다
- 휴대폰: 앱이 갑자기 닫히면 그 까닭을 기억했다가 다음에 켤 때 한 번 알려 줍니다. 설정 > 앱 > 정보 · 문제 알리기 > 갑자기 닫힌 기록에서도 봅니다. 기록은 휴대폰 안에만 있고, 직접 보낼 때만 나갑니다. 방문한 주소와 사이트 이름은 들어가지 않습니다
- 휴대폰: 여는 사이에 앱이 닫혀도 열려던 주소를 잃지 않습니다. 다음에 켤 때 그 페이지를 열지 묻습니다
- 휴대폰: 페이지가 멈추면 보던 자리로 다시 열고 알려 줍니다. 같은 페이지가 3분 안에 또 멈추면 되풀이하지 않고 고르게 합니다
- 휴대폰: **엔진 부담 줄이기** (설정 > 메모리와 속도). 그래도 앱이 자꾸 닫히는 휴대폰에서 켭니다. 뒤로 갈 때 바로 보이기 같은 새 기능을 쓰지 않아 뒤로 가기가 조금 느립니다
- 휴대폰: 바빠서 앱이 잠시 멈춘 것을 페이지가 멈춘 것으로 보고 다른 탭까지 다시 읽던 것을 고쳤습니다
- 휴대폰: '뒤로 갈 때 바로 보이기'를 꺼도 꺼지지 않던 것을 고쳤습니다
- PC: 업데이트 파일의 검사 값(SHA-256)이 맞을 때만 설치합니다. 그 밖에는 바뀐 것이 없습니다

---

Fixed **the phone app closing completely when a link opened in a new tab**. It happened often where many links open in new tabs, such as search results and news

- Cause: when ConNet changed a link to the secure address (https) or cut off a tracking tail, it opened the new address while the page engine was still asking whether it may go there. In a new tab the engine then ended the whole app. ConNet now answers first and opens afterwards. In 0.12.0 it still happened with shops and banks opened in a new tab
- Phone: if the app closes suddenly, it remembers the reason and tells you once at the next start. It is also in Settings > App > About and feedback > Sudden closes. The record stays on the phone and leaves it only when you send it. Visited addresses and site names are not in it
- Phone: if the app closes while a page is opening, that address is not lost. The next start asks whether to open it
- Phone: when a page stops, it is opened again where you were, with a note. If the same page stops again within 3 minutes, ConNet lets you choose instead of repeating
- Phone: **Lighter engine use** (Settings > Memory and speed), for phones where the app still keeps closing. Newer features such as Instant back stay off, so going back is a little slower
- Phone: fixed a busy phone being taken for a stuck page, which reloaded the other tabs too
- Phone: fixed Instant back staying on after it was turned off
- PC: updates are installed only when the file's check value (SHA-256) matches. Nothing else changed

## 0.12.0 (2027-01-01)
사이트가 안 열리거나 뒤로 가기를 여러 번 눌러야 하던 원인을 찾아 고쳤습니다. 이름난 사이트 145곳을 두 가지 길로 열어 보고, 다른 것을 섞지 않은 같은 엔진과 견주었습니다

- **뒤로 가기를 눌러도 그 자리로 되돌아오던 것**: 주소에서 추적용 꼬리를 떼거나 http 를 https 로 바꿀 때 이동을 끊고 새로 가면서 기록이 한 칸 더 생겼고, 뒤로 가면 그 칸이 다시 앞으로 보냈습니다. 이제 같은 이동 안에서 주소만 바꿉니다
- **끝없이 여는 중이던 것**: https 로 가면 사이트가 http 로 되돌려 보내는 곳에서 서로 되풀이하며 열리지 않았습니다. 이제 사이트가 정한 대로 엽니다. "https 만" 으로 정했으면 먼저 묻습니다
- **인증서 경고로 막히던 것**: www 를 빼고 친 주소의 인증서만 낡은 사이트가 있습니다. ConNet 이 https 로 바꿔 본 것이면 원래 주소로 엽니다. 직접 https 로 연 주소의 경고는 전과 같습니다
- 사용자가 손대기 전에 스스로 다른 곳으로 넘어간 페이지는 뒤로 갈 때 건너뜁니다. 탭을 쉬게 했다가 다시 열어도 같습니다
- 링크의 꼬리를 떼도 어디서 왔는지(Referer)와 연 페이지와의 연결이 그대로입니다. 그래서 로그인 · 결제 창이 결과를 돌려줄 수 있습니다
- 넘겨받은 곳이 열리지 않을 때 빈 화면만 나오던 것을 고쳐 까닭을 보여 줍니다
- PC: 접속을 거부한 사이트를 한 번 다시 열어 보는 기능이, 주소를 친 때에는 거의 돌지 않던 것을 고쳤습니다
- PC: 대답이 늦은 https 사이트를 4초 만에 http 로 바꾸지 않고, 서버가 정말 대답하지 않을 때만 바꿉니다. 휴대폰은 대답하지 않는 곳에서 오래 기다리던 것을 4초로 줄였습니다
- 휴대폰: **쿠팡 · 무신사 · 은행 · 항공사처럼 까다로운 사이트로 가는 링크를 눌러도 열리지 않던 것**을 고쳤습니다. 그 사이트에 맞게 브라우저 이름표를 바꾸는 순간 엔진이 보던 페이지를 다시 읽으면서, 막 떠나려던 이동이 사라졌습니다
- 휴대폰: 누르지 않았는데 사이트가 다른 앱을 열려고 묻는 창은 사이트마다 한 번만 나옵니다
- 휴대폰: 주소를 쳐서 연 페이지가 곧바로 다른 곳으로 넘겨줄 때, 가끔 그 이동을 막아 중간 페이지에 멈춰 있던 것을 고쳤습니다
- 막은 페이지의 안내에서 뒤로 가면 보던 페이지가 바로 나옵니다
- 휴대폰: 유튜브 안의 구글 로그인 쿠키를 막던 것을 PC 와 같이 고쳤습니다. **광고 차단기 v2** 를 고를 수 있고, 잘 나오는 영상을 막혔다고 보고 다시 열던 것도 고쳤습니다

- 견준 결과(PC, 로그인하지 않은 첫 화면, 290번): 뒤로 가기를 두 번 이상 눌러야 하거나 아예 돌아가지 못한 것이 0.11.3 은 6번, 이번 판은 0번입니다. 0.11.3 은 chosun.com · jejuair.net 을 열지 못했고 이제 열립니다. 남은 16번은 사이트가 대답하지 않거나 사람인지 확인하는 곳으로, 같은 엔진만으로 열어도 14번은 똑같이 열리지 않았고 2번은 몇 초 뒤 확인이 끝나면 열립니다
- 견준 결과(휴대폰 흉내 기기, 사이트 24곳을 48번): 뒤로 가기가 한 번에 되지 않은 것이 0.11.0 은 15번(그 가운데 8번은 돌아가지 못함), 이번 판은 3번이고 모두 사이트가 띄운 물음(앱 열기 · 위치)을 먼저 닫는 것이었습니다. 열리지 않은 것은 9번에서 4번으로 줄었고, 남은 둘은 이름을 찾지 못한 것입니다. nhis.or.kr 은 www 를 붙여야 하는 주소이고, kbstar.com 은 암호화 DNS 를 켜면 열려 시험에 쓴 망의 문제였습니다

---
Found and fixed why some sites did not open, or needed Back several times. 145 well-known sites were opened in two ways each and compared with the same engine with nothing added

- **Back returned you to the same place**: when ConNet removed tracking parts from an address or changed http to https, it stopped the navigation and started a new one. That left an extra step in the history, and going back to it sent you forward again. The address is now changed within the same navigation
- **Loading that never ended**: on sites that send https back to http, ConNet and the site kept undoing each other. The site's choice is now followed. With "https only" you are asked first
- **Stopped by a certificate warning**: some sites let the certificate of the address without www expire. If it was ConNet that tried https, the original address is opened. Warnings for https addresses you open yourself are unchanged
- Pages that moved on by themselves before you touched them are skipped when you go back, also after a tab was asleep
- Removing tracking parts from a link keeps the referrer and the tie to the page that opened it, so sign-in and payment windows can return their result
- When a site forwards you to an address that does not open, the reason is shown instead of an empty page
- PC: opening a site once more after it refused access hardly ever worked for typed addresses. Fixed
- PC: a slow https site is no longer changed to http after 4 seconds, only a server that really does not answer. On the phone the long wait for such servers is cut to 4 seconds
- Phone: **links to sites that check visitors strictly, such as Coupang, Musinsa, banks and airlines, did not open.** Changing the browser name for such a site made the engine reload the page you were on, and the navigation that had just begun was lost. Fixed
- Phone: when a site tries to open another app without a tap from you, you are asked once per site
- Phone: when a page opened by typing its address forwarded you at once, ConNet sometimes stopped that step and left you on the page in between. Fixed
- Going back from the notice of a blocked page shows the page you were on at once
- Phone: Google sign-in cookies inside YouTube are no longer blocked, as on the PC. You can choose **Ad blocker v2**, and videos that play well are no longer reopened as blocked

- Result of the comparison (PC, signed out, front pages, 290 openings): Back had to be pressed more than once, or never got back, 6 times with 0.11.3 and 0 times with this version. 0.11.3 could not open chosun.com and jejuair.net; both open now. Of the 16 openings that still fail, 14 fail in the plain engine as well, because the site does not answer or turns automated visits away. The other 2 are a check for robots that lets you in after a few seconds
- Result on the phone (emulator, 24 sites, 48 openings): one press of Back was not enough 15 times with 0.11.0, and 8 of those never got back. With this version it is 3 times, each because the site had opened a question (open the app, use your location) that Back closes first. Openings that failed went from 9 to 4. The remaining two sites fail because their name is not found: nhis.or.kr needs www, and kbstar.com opens with encrypted DNS, so the network used for the test was the reason

## 0.11.3 (2026-12-28)
- PC: 유튜브 영상이 잘 나오는데도 **막혔다고 보고 다시 열던 것**을 고쳤습니다. 이제 영상이 실제로 나아가고 있으면 다시 열지 않습니다
- 광고 차단 안내가 잠깐 떴다가 치워진 때, 짧은 광고가 이어질 때, 지난 오류 화면이 남아 있을 때, 직접 멈춰 둔 때가 그랬습니다
- 광고 표시만 남고 본편이 나오는 때에 본편을 광고로 보던 것도 고쳤습니다
- 영상은 준비되어 있는데 **오류 화면이 위를 덮고만 있을 때**는, 다시 열지 않고 그 화면을 걷은 뒤 이어서 틉니다

---
- PC: ConNet no longer **opens a YouTube video again as "blocked" while it is playing well**. A video that is really moving forward is left alone
- This happened when the ad blocker notice came up only for a moment, when short ads followed each other, when an old error screen was left behind, and when you had paused the video yourself
- The video itself is no longer taken for an ad when only the ad mark is left behind
- When the video is ready and **only an error screen lies on top of it**, ConNet takes that screen away and plays on instead of opening the page again

## 0.11.2 (2026-12-28)
- PC: **로그인한 유튜브에서 영상이 재생되지 않을 수 있던 원인을 고쳤습니다.** ConNet 이 다른 사이트의 쿠키를 막으면서, 유튜브 안에서 구글 로그인을 이어 주는 쿠키까지 막고 있었습니다. 그래서 이제 유튜브와 구글 페이지에서는 다른 사이트의 쿠키를 막지 않고, 추적 거부 표시(GPC)와 지문 보호도 쓰지 않습니다. 다른 사이트에서는 전과 같습니다. 유튜브에서도 막으려면 주소 옆 자물쇠에서 그 사이트의 쿠키 설정을 바꾸세요
- PC: 유튜브 광고를 막는 방법을 고를 수 있습니다. **광고 차단기**는 지금까지의 방법이고, 새로 생긴 **광고 차단기 v2** 는 유튜브의 자료와 요청을 전혀 고치지 않고, 광고가 나오면 영상의 그림으로 덮고 소리를 끈 채 바로 넘깁니다. 유튜브에서 주소 옆 자물쇠를 누르거나 설정 › 유튜브 광고에서 고릅니다
- PC: 재생을 거절당하면 v2 로 저절로 한 번 다시 엽니다. 그래도 안 되면 로그인 없는 탭에서 보기, YouTube 자료만 지우고 다시 로그인하기, 다시 시도 가운데 고를 수 있습니다
- PC: "이 영상만 광고 차단 없이" 를 고르면 그 영상에서는 정말로 아무것도 건드리지 않습니다

---
- PC: **fixed a cause of videos not playing on YouTube while signed in.** While blocking cookies of other sites, ConNet also blocked the cookies that keep the Google sign-in alive inside YouTube. So on YouTube and Google pages ConNet no longer blocks cookies of other sites, and no longer sends the do-not-track signal (GPC) or uses fingerprint protection. Nothing changes on other sites. To block them on YouTube too, change the cookie setting for that site from the lock beside the address
- PC: you can choose how YouTube ads are blocked. **Ad blocker** is the way used so far. The new **Ad blocker v2** changes none of YouTube's data or requests: when an ad appears, it is covered with the video's picture, muted and skipped at once. Click the lock beside the address on YouTube, or go to Settings › YouTube ads
- PC: if YouTube refuses to play, the video is opened once more with v2. If that fails too, you can watch in a tab without sign-in, clear only YouTube's data and sign in again, or try again
- PC: "This video without ad blocking" now really leaves everything on that page alone

## 0.11.1 (2026-12-28)
- PC: 유튜브 재생기에 **"문제가 발생했습니다. 나중에 다시 시도해 주세요."** 만 나오고 영상이 나오지 않을 때, ConNet 이 알아차리고 다른 방법으로 보던 곳부터 한 번 다시 엽니다. 통한 방법은 켜 둔 동안 기억합니다
- 그래도 나오지 않으면 **간단 재생기로 보기 · 이 영상만 광고 차단 없이 · 다시 시도** 가운데 고를 수 있습니다. 오류 말 없이 검은 채로 멈춰 있을 때도 같습니다
- 지워졌거나 비공개이거나 나라에서 막힌 영상은 전처럼 유튜브의 안내를 그대로 보여 줍니다

---
- PC: when the YouTube player shows only **"Something went wrong. Please try again later."**, ConNet now notices and opens the video once more in another way, from where you were. The way that works is kept until you close ConNet
- If it still does not play, you can choose **Watch in the simple player, This video without ad blocking, or Try again**. The same goes for a player that stays black without any message
- Videos that were removed, are private or are blocked in your country still show YouTube's own message

## 0.11.0 (2026-12-28)
- **접속** 설정이 생겼습니다. 모두 처음에는 꺼져 있고, 켜도 이 브라우저만 씁니다. PC 와 휴대폰의 네트워크 설정, 다른 프로그램, VPN 은 건드리지 않습니다
- **암호화 DNS**: 사이트 이름을 찾는 물음을 암호화해 보냅니다. Cloudflare · Google · Quad9 · AdGuard · Control D 가운데 고르거나 서버를 직접 적을 수 있습니다. AdGuard 와 Control D 는 광고 서버의 이름도 막습니다. 서버가 대답하지 않으면 보통 DNS 로 바꾸지 않고 멈춰서 알려 줍니다
- **막힌 사이트 우회**: 사이트 이름을 보고 연결을 끊는 망에서, 이름을 나누어 보내 엽니다. 연결이 끊긴 화면에 **우회해서 열기** 가 나오고, 통하는 방법을 저절로 찾아 그 사이트에만 기억합니다. 비공개 창과 개인 탭에서 고른 것은 남기지 않습니다
- 우회는 VPN 이 아닙니다. IP 주소는 그대로이고, 주소 자체가 막힌 사이트는 열리지 않습니다
- PC: 켜거나 끌 때 웹 엔진을 다시 시작해 페이지를 다시 읽습니다. 쓰던 글이 있으면 먼저 묻습니다. 휴대폰은 바로 바뀝니다

---
- New **Connection** settings. Everything is off at first and is used by this browser only. The network settings of the PC and the phone, other programs and VPNs are not touched
- **Encrypted DNS**: lookups of site names are sent encrypted. Choose Cloudflare, Google, Quad9, AdGuard or Control D, or enter your own server. AdGuard and Control D also block names of ad servers. If the server does not answer, ConNet stops and tells you instead of using normal DNS
- **Bypass for blocked sites**: on networks that cut connections by the site's name, the name is sent in pieces. The page that says the connection was cut off offers **Open with bypass**. ConNet finds a way that works and remembers it for that site only. Nothing is kept from private windows and tabs
- The bypass is not a VPN. Your IP address stays the same, and sites whose address itself is blocked do not open
- PC: turning this on or off restarts the web engine and reloads the pages. If you have unsent text, it asks first. On the phone it changes at once

## 0.10.2 (2026-12-28)
- **친 주소로 가지 않던 경우를 더 고쳤습니다.** 주소 칸에서 누른 Enter 가 떠나는 페이지로 흘러들어 옛 검색이 다시 보내지거나(PC), 뒤로 · 멈춤 단추가 눌리던 것(자판을 쓰는 휴대폰 · 태블릿), 치는 동안 페이지가 알림을 띄우면 주소 칸이 닫히던 것입니다. 이제 Enter 는 뗄 때까지 주소 칸의 것이고, 옛 페이지의 늦은 소식은 친 주소를 바꾸지 못합니다
- **쿠팡 같은 쇼핑몰에서 "Access Denied" 가 뜨던 것을 고쳤습니다.** ConNet 의 보호 기능이 사이트의 접속 확인을 방해하고 있었습니다. 이제 쇼핑 · 은행 · 항공 · 예매 사이트 37곳에서는 사이트 자신의 요청과 스크립트를 건드리지 않습니다. 다른 회사의 광고는 전처럼 막습니다
- 목록에 없는 사이트가 접속을 거부하면 그 사이트에서만 보호 기능 일부를 쉬게 하고 한 번만 다시 엽니다. 그래도 거부하면 **보호 기능 없이 다시 열기 · 쿠키 지우고 다시 · 다른 브라우저로 열기** 가운데 고를 수 있습니다
- **지문 흐리기**와 **추적 거부 알리기(GPC)** 는 처음에 꺼 둡니다. 켜면 사이트가 접속을 거부할 수 있기 때문입니다. 설정 › 차단에서 켤 수 있고, 직접 골라 둔 값은 그대로입니다
- 휴대폰: 맨 위에서 **아래로 당기면 새로 고침**합니다. 설정에서 끌 수 있습니다
- 휴대폰: 0.10.1 에서 연 페이지가 가끔 두 번 읽히던 것을 고쳤습니다. 다른 앱에서 연 링크 대신 빈 화면이 나올 수 있던 틈도 막았습니다
- PC: 결제나 주문처럼 양식을 보내서 열린 페이지를 새로 고치면 **다시 보낼지 먼저 묻습니다**. 전에는 묻지 않고 한 번 더 보냈습니다
- PC: 카카오톡처럼 다른 프로그램을 여는 링크를 누르면 보던 페이지가 오류 화면으로 덮이던 것을 고쳤습니다. 휴대폰 앱을 여는 주소는 PC 에서 열 수 없다고 알려 줍니다
- PC: 막은 팝업을 "한 번 열기" 로 열면 로그인 · 결제 결과가 원래 페이지로 돌아가지 않던 것을 고쳤습니다

---
- **Fixed more cases where a typed address did not open.** The Enter key from the address box could reach the page you were leaving and send its old search again (PC), or press Back or Stop (phones and tablets with a keyboard). A message from a page could also close the address box while you were typing. Enter now belongs to the address box until you release it, and late news from the old page can no longer change where you are going
- **Fixed "Access Denied" on shops such as Coupang.** ConNet's protection was getting in the way of the sites' visitor checks. On 37 shopping, bank, airline and ticket sites, the site's own requests and scripts are now left alone. Ads from other companies are still blocked
- When a site that is not on the list refuses access, some protection is paused for that site only and the page is reopened once. If it still refuses, you can choose **Reopen without protection, Clear cookies and retry, or Open in another browser**
- **Fingerprint blurring** and **Global Privacy Control** are off at first, because sites may refuse access when they are on. Turn them on in Settings › Blocking. Values you chose yourself stay as they are
- Phone: **pull down at the top to reload**. You can turn it off in settings
- Phone: fixed pages that were sometimes loaded twice in 0.10.1, and closed a gap that could show an empty screen instead of a link opened from another app
- PC: reloading a page that came from a form, such as an order or payment, **asks before sending it again**. It used to send it again without asking
- PC: links that open another program, such as KakaoTalk, no longer cover the page with an error. Addresses that open phone apps now say they don't work on a PC
- PC: a blocked pop-up opened with "Open once" can now return the sign-in or payment result to the page

## 0.10.1 (2026-12-28)
- **주소 칸에 검색어나 주소를 치고 Enter 를 눌러도 그 탭에서 열리지 않고, 새 탭을 열어야 갈 수 있던 것을 고쳤습니다.** 보던 페이지가 멈췄거나, 알림을 띄워 두었거나, 스스로 자꾸 옮겨 다닐 때 그랬습니다
- 이제 친 주소는 도착할 때까지 지킵니다. 엔진이 움직이지 않으면 깨워서 다시 보내고, 그래도 안 되면 새 탭처럼 엔진을 새로 만들어 갑니다. 뒤로 가기 목록은 그대로입니다. 끝내 열 수 없으면 까닭과 할 수 있는 일을 알려 줍니다
- 쓰던 글이 있는 페이지는 전처럼 나갈지 먼저 묻습니다
- PC: 한 줄 막대에서 주소를 치는 동안 페이지가 준비되면 치던 칸이 닫힐 수 있던 것을 고쳤습니다
- **새로 고침 · 홈 단추**: 한 줄 막대와 휴대폰 막대에 생겼습니다. 앞으로 단추는 갈 곳이 있을 때 나오고, 여는 동안 새로 고침은 멈춤이 됩니다. 보일 단추는 설정 › 모양에서 고르고, 좁은 화면에서는 저절로 접힙니다

---
- **Fixed: typing a search or an address and pressing Enter did nothing, and only a new tab went there.** It happened when the open page was stuck, was showing a message, or kept moving to another address by itself
- A typed address is now kept until it arrives. If the engine does not move, it is woken and asked again, and then replaced with a new one, just like a new tab. Your Back list stays. If it can't be opened at all, ConNet says so and offers what you can do
- Pages with text you have not sent still ask before you leave
- PC: in the single bar, the address box could close while you were typing because a page became ready. Fixed
- **Reload and home buttons** are now in the single bar and in the phone's bar. Forward appears when there is somewhere to go, and reload becomes stop while a page loads. Choose the buttons in Settings › Look. They fold on narrow screens

## 0.10.0 (2026-12-26)
- **나중에 볼 자리**: 읽던 페이지에서 Alt+L (휴대폰은 메뉴 › 나중에 이 자리) 을 누르면 보고 있던 줄을 그대로 남깁니다. 목록에서 열면 새 탭에서도, 창 너비가 달라도 그 줄이 화면의 같은 높이에 옵니다. 보던 영상은 그때의 시간부터 이어집니다
- **페이지에 붙이는 쪽지**: 글을 고르거나 빈 곳을 눌러 쪽지를 붙입니다. 끌어서 옮기고, 접어 두고, 다음에 열어도 그 글 옆에 있습니다. 쪽지는 이 기기에만 있고, 쓰는 동안에도 사이트가 읽지 못합니다. 붙였던 글이 페이지에서 없어지면 그렇다고 알려 줍니다
- 두 가지 모두 찾기 · 메모 · 되돌리기가 되고, PC 와 휴대폰이 같은 파일(.cnpins)로 주고받습니다. 비공개 창 · 개인 탭 · 사라지는 탭의 페이지는 남기지 않습니다
- **모든 설정을 처음 값으로**: 설정 › 기본 브라우저와 처음 설정에 있습니다. 되돌리기 전의 설정을 사본으로 남겨 두어, 마음에 들지 않으면 그때의 설정으로 돌아갑니다. 북마크 · 기록 · 비밀번호 · 사이트마다 정한 것은 건드리지 않습니다
- 휴대폰: **모음판**이 생겼습니다. 글을 고르거나 그림 · 링크를 누르고 있으면 넣을 수 있고, 카드와 표로 보고, 있던 자리로 돌아가고, PC 의 모음판 파일(.cnboard)을 주고받습니다
- 휴대폰: 임시 탭이 **언제 닫히는지** 정할 수 있습니다. 주소 옆에 남은 시간이 보이고, 보던 자리 그대로 보통 탭으로 남길 수도 있습니다
- 휴대폰: 앱을 켤 때 'Android 개발자 확인' 안내가 나옵니다. 이번만, 다음 업데이트까지, 또는 다시 보지 않게 닫을 수 있고, 링크나 공유로 열었을 때는 나오지 않습니다

---
- **Read later, at the exact line**: press Alt+L on a page (phone: menu › Read later). Open it from the list and that line is back at the same height, in a new tab or another window width. A video continues where you were
- **Notes on pages**: select text or pick a spot and stick a note there. Drag it, fold it, find it next to the same text next time. Notes stay on this device, and sites can't read them, not even while you write. If the text is gone from the page, the note says so
- Both can be searched, undone and exchanged between PC and phone as a file (.cnpins). Pages in private windows, private tabs and disappearing tabs are never kept
- **Reset all settings**: in Settings › Default browser and first setup. A copy of your settings is kept so you can go back. Bookmarks, history, passwords and per-site choices are not touched
- Phone: the **board** is here. Select text, or hold an image or link, to add it. View as cards or a table, jump back to where it was, and exchange board files (.cnboard) with the PC
- Phone: choose **when a temporary tab closes**. The time left is shown next to the address, and you can keep the page as a normal tab at the same place
- Phone: a notice about Android developer verification appears when you start the app. Close it once, until the next update, or for good. It never appears when the app was opened by a link or by sharing

## 0.9.16 (2026-12-26)
- 보안 경고 화면에서 **이 사이트를 영구적으로 신뢰함**을 고르면 주소 칸에 빨간 "안전하지 않음" 대신 주황색 **신뢰하는 사이트**가 보입니다. 0.9.11 부터 허용해 둔 사이트도 그대로 신뢰하는 사이트로 보입니다
- 그 주소 · 그때의 인증서 · 그때의 문제에만 해당합니다. 달라지면 다시 경고하고, "그래도 열기" 로 이번만 연 곳과 비공개 창 · 개인 탭은 전처럼 빨간색입니다
- PC: 표시에 마우스를 올리면 무엇을 언제부터 신뢰했는지 나옵니다. 누르면 전처럼 **다시 경고하기**로 되돌립니다
- 허용한 사이트 목록의 이름이 **신뢰하는 사이트 목록**으로 바뀌었습니다
- PC: 인증서 경고가 조금 더 빨리 나옵니다

---
- When you choose **Always trust this site** on a security warning, the address field shows an orange **Trusted site** instead of the red "Not secure". Sites you allowed since 0.9.11 count as trusted too
- It covers only that address, that certificate and that problem. You are warned again when something changes. Sites opened just once with "Open anyway", and private windows and tabs, stay red as before
- PC: point at the sign to see what you trusted and since when. Click it to get **Warn me again** as before
- The list of allowed sites is now called **Trusted sites**
- PC: certificate warnings appear a little sooner

## 0.9.15 (2026-12-25)
- PC: Edge 의 설정 같은 엔진 화면이 더는 보이지 않습니다. edge:// 나 chrome:// 주소를 치거나 옛 탭에 남아 있으면 ConNet 의 같은 화면으로 가고, ConNet 에 없는 것은 대신 무엇을 쓰면 되는지 알려 줍니다. 우리 화면의 주소는 connet:// 로 보이며 옛 주소도 그대로 됩니다. 웹 페이지가 스스로 이 화면들을 열 수는 없습니다
- PC: 창을 최대화하거나 최소화했다가 되돌릴 때마다 창이 조금씩 길어지던 것을 고쳤습니다. 최대화한 채 최소화하고 꺼도 다음에 최대화로 열립니다
- PC: 모든 사용자용으로, 또는 직접 고른 폴더에 설치한 ConNet 을 앱 안에서 업데이트하면 다른 폴더에 하나 더 설치되던 것을 고쳤습니다. 받다가 멈추면 스스로 한 번 다시 받고, 받은 파일이 맞는지도 확인합니다
- PC: 끊긴 내려받기가 "받는 중" 으로 여러 줄 남던 것, 엔진이 멈추면 남은 시간이 끝없이 늘던 것, 받는 동안 도구 막대의 단추가 가끔 안 눌리던 것을 고쳤습니다. 두 번째 파일을 받아도 되는지 묻는 동안 페이지가 오류 화면으로 바뀌던 것도 고쳤습니다
- PC: 업데이트하느라 꺼진 내려받기는 다시 켜지면 처음부터 다시 받습니다
- PC, 휴대폰: 사이트가 대답할 때까지 가려는 주소를 보여 주고, 멈춰도 남겨 둡니다. 새로 고침을 누르면 그 주소로 다시 갑니다
- PC: 북마크를 뒤에서 열어도 바로 읽습니다. 뒤에서 열 때 보던 탭이 밀려나지 않습니다
- PC: 지도나 그림판처럼 오른쪽 단추를 스스로 쓰는 페이지에서는 마우스 제스처가 끼어들지 않습니다. 사이트마다 끌 수도 있습니다. 글을 쓰는 칸에서는 Ctrl+G 같은 몇 가지 글쇠를 페이지에 양보합니다
- PC: 쪽지를 쓰는 중에 페이지가 다 열려도 쪽지가 갈라지지 않습니다. 비공개 창에서 쓴 쪽지는 저장하지 않습니다
- PC: 사이트마다 정한 크기가 처음부터 적용됩니다
- PC: 설정 찾기가 화면 이름과 흔한 말(다크, 캐시, 카메라 …)도 찾습니다. 사이트에 알려 줄 언어를 정할 수 있습니다
- PC: 옆 칸의 탭 목록과 열어 둔 북마크 화면이 바로 따라 바뀝니다. 방문 경로를 꺼도 유튜브처럼 주소만 바뀌는 이동이 기록에 남습니다
- PC: 팝업 창에서 연 새 탭은 보통 창에 열립니다. 뒤에서 대답을 기다리는 탭에는 표시가 붙고, 다시 대답하는 페이지의 "대답하지 않습니다" 알림은 사라집니다
- PC: 나란히 놓은 새 탭 두 개, ConNet 모양의 왼쪽 옆 칸, 나무 모양 탭 옮기기, 최대화한 창의 맨 위에서 탭 누르기, 아주 좁은 창의 탭 단추, 어두운 모양의 스크롤 막대, 주소의 벌어진 글자 사이를 바로잡았습니다
- 휴대폰: 쓰던 글이 있는 탭을 닫으면 먼저 묻습니다

---
- PC: engine pages such as Edge's settings no longer appear. If you type an edge:// or chrome:// address, or an old tab still has one, you get the same page of ConNet, and where ConNet has none it tells you what to use instead. Our own pages show as connet://; old addresses keep working. Web pages cannot open these pages by themselves
- PC: the window grew a little every time it came back from maximised or minimised. Fixed. A window that was maximised and then minimised when you quit opens maximised again
- PC: updating from inside a ConNet installed for all users or in a folder of your choice installed a second copy elsewhere. Fixed. A stalled update download is tried once more, and the file is checked before use
- PC: a broken download left several rows "running", the remaining time kept growing after the engine stopped, and toolbar buttons sometimes missed clicks during a download. Fixed. A page no longer turns into an error page while ConNet asks whether it may download a second file
- PC: downloads interrupted by an update start again from the beginning afterwards
- PC, phone: the address you are going to is shown until the site answers and stays after you stop. Reload tries it again
- PC: bookmarks opened in the background load right away, and the tab you are viewing is no longer pushed out of sight
- PC: mouse gestures no longer interfere on pages that use the right button themselves, such as maps and drawing apps, and can be turned off per site. While you write in a page, a few keys such as Ctrl+G go to the page
- PC: a note you are writing is no longer split when the page finishes loading. Notes written in a private window are not saved
- PC: the zoom you set for a site applies from the start
- PC: the settings search also finds pages and common words (dark, cache, camera …). You can set the languages websites are told
- PC: the tab list in the side panel and an open bookmarks page update right away. With the visit trail off, moves that only change the address, as on YouTube, are kept in the history
- PC: new tabs opened from a pop-up go to a normal window. A tab waiting for an answer in the background is marked, and the "not responding" notice goes away when the page responds again
- PC: fixed two new tabs side by side, the left side panel in the ConNet style, moving tabs in the tree, clicking tabs at the very top of a maximised window, tab buttons in very narrow windows, scroll bars in dark mode and gaps in the address
- Phone: closing a tab with something you typed asks first

## 0.9.14 (2026-12-25)
- PC: Windows 를 끄거나 다시 시작할 때 창이 여러 개면 마지막 창의 탭만 남던 것을 고쳤습니다. 이제 모든 창의 탭이 남습니다
- PC: 쓰던 글이 있는 탭을 닫으면 먼저 묻습니다. 탭 여러 개, 창, 끝내기, 업데이트에서도 한 번만 묻고, 쓰던 것이 없는 페이지는 그대로 바로 닫힙니다. 쓰던 탭은 저절로 재우거나 메모리에서 내리지도 않습니다
- PC: 내려받기의 **다시 받기**가 보고 있지 않던 다른 탭을 엉뚱한 주소로 보내던 것을 고쳤습니다. 이제 탭을 건드리지 않고 받으며, 안 되면 까닭을 알려 줍니다
- PC: 탭을 옆에 두고 도구 막대를 아래로 정하면 창 단추와 주소 추천이 사라지던 것을 고쳤습니다
- PC: 영상을 전체 화면으로 보다가 탭을 바꾸거나 닫으면 탭 줄 없이 갇히던 것을 고쳤습니다. Esc 로는 언제나 나옵니다
- PC: 탭이 많을 때 + 를 누르면 다른 탭이 골라지던 것, 좁은 탭의 × 를 잇달아 누르면 다른 탭으로 튀던 것, 탭 글자가 창 단추 위로 넘치던 것을 고쳤습니다
- PC: 새 탭에서 빈 곳을 누르거나 Esc 를 누른 뒤 바로 치면 글자가 사라지던 것을 고쳤습니다
- PC: 마우스의 이전 · 다음 단추가 설정과 새 탭 화면에서도 듣습니다
- PC: 도구 막대 꾸미기, 북마크 고치기, 개발 · 요청 기록 메뉴가 설정 첫 화면을 열던 것을 고쳤습니다
- 휴대폰은 바뀐 것이 없고 버전 번호만 맞췄습니다

---
- PC: when Windows shut down or restarted with several windows open, only the last window's tabs were kept. Now the tabs of every window are kept
- PC: closing a tab with unsaved input asks first. Several tabs, a window, quitting and updating ask only once, and pages without unsaved input close right away as before. Such tabs are no longer put to sleep or unloaded by themselves either
- PC: **Try again** for a download could send an unrelated tab to the download address. It now downloads without touching your tabs and tells you why if it fails
- PC: with tabs at the side and the toolbar set to the bottom, the window buttons and address suggestions were missing. Fixed
- PC: switching or closing a tab during a full-screen video left the window without tabs. Fixed, and Esc always gets you out
- PC: with many tabs, + selected a tab instead of opening one, clicking × repeatedly on narrow tabs jumped to another tab, and tab text ran over the window buttons. Fixed
- PC: letters typed right after clicking an empty spot or pressing Esc on a new tab were lost. Fixed
- PC: the mouse's back and forward buttons also work from Settings and to the new tab page
- PC: Customize toolbar, Edit bookmark and Developer requests opened the Settings front page. Fixed
- Nothing changed on the phone except the version number

## 0.9.13 (2026-12-25)
- PC: 고른 탭을 한꺼번에 닫습니다. 탭을 Ctrl 이나 Shift 를 누른 채 눌러 고르면 "탭 3개 선택 · 닫기" 가 나오고, Ctrl+W, Delete, 고른 탭의 ×, 가운데 단추, 오른쪽 단추 메뉴로도 모두 닫힙니다. Esc 를 누르거나 다른 탭을 누르면 풀립니다
- PC: 고른 탭은 테두리로 또렷이 보입니다. 세로 탭, ConNet 모양의 탭 줄, 한눈에 보기에서도 같습니다. 고정한 탭은 오른쪽 단추 메뉴로만 함께 닫힙니다
- PC: 한꺼번에 닫은 탭은 "되돌리기" 나 Ctrl+Shift+T 한 번으로 모두, 차례와 묶음 그대로 돌아옵니다
- PC: 주소 칸, 페이지에서 찾기, 옆 칸 찾기, 명령 찾기는 늘 반각으로 시작합니다. 한글 입력기의 전자(전각) 상태가 켜져 있으면 글자가 ｅｓｐ 처럼 넓게 쳐지던 문제입니다 (켜고 끄기: Alt+=)
- PC: 주소 칸에 넓은 글자로 친 주소와 검색어도 보통 글자로 알아듣습니다
- 휴대폰은 바뀐 것이 없고 버전 번호만 맞췄습니다

---
- PC: close several tabs at once. Hold Ctrl or Shift and click tabs to select them; "3 tabs selected · Close" appears, and Ctrl+W, Delete, the × or middle click on a selected tab and the right-click menu close them all. Esc or a click on another tab clears the selection
- PC: selected tabs have a clear outline, also with vertical tabs, in the ConNet style bar and in the overview. Pinned tabs in a selection are closed only from the right-click menu
- PC: tabs closed together come back together, in their order and groups, with Undo or one Ctrl+Shift+T
- PC: the address field, find in page, side panel search and command search always start in half width. With the Korean IME's full-width mode on, letters came out wide like ｅｓｐ (that mode is switched with Alt+=)
- PC: addresses and searches typed in wide letters in the address field are understood as normal ones
- Nothing changed on the phone except the version number

## 0.9.12 (2026-12-25)
- PC: 유튜브 같은 영상 위에서 마우스를 움직이는데도 커서가 사라진 채 나타나지 않던 것을 고쳤습니다. 플레이어가 잠시 숨긴 커서를 다시 켤 때 엔진이 그 소식을 빠뜨려서 생긴 일로, 이제 ConNet 이 페이지에 직접 확인해 바로 보여 줍니다
- PC: 소리가 나는 영상이나 전체 화면에서 마우스를 가만히 두면 커서가 제때 숨습니다
- PC: 탭의 여는 중 표시가 마우스를 올렸다 내려야만 움직이던 것을 고쳤습니다. 글이 다 온 뒤에도 끝나지 않는 그림이나 연결이 남은 페이지에서는 10초 뒤에 표시가 끝납니다
- 휴대폰은 바뀐 것이 없고 버전 번호만 맞췄습니다

---
- PC: the cursor no longer stays invisible while you move the mouse over a video, for example on YouTube. The engine failed to report it when a player showed the cursor again after hiding it. ConNet now checks with the page itself and shows it right away
- PC: over a video with sound or in full screen, the cursor now hides in time when you leave the mouse still
- PC: the loading sign on a tab only moved when you put the mouse on the tab and took it off again. Fixed. On pages that are ready but keep an image or a connection open, the sign now ends after 10 seconds
- Nothing changed on the phone except the version number

## 0.9.11 (2026-12-25)
- 보안 위험 화면에 **이 페이지에서 보안 위험 띄우지 않기**가 생겼습니다. 공유기 · NAS 처럼 스스로 만든 인증서를 쓰는 기기를 열 때마다 묻지 않습니다
- 그 주소(포트까지) · 그때의 인증서 · 그때의 문제에만 적용됩니다. 인증서가 바뀌거나 다른 문제가 생기면 까닭과 함께 다시 알리고, 페이지 안에 든 다른 주소는 함께 열리지 않습니다
- 인증서 문제와, 암호화 연결을 "안 되면 묻기" 로 두었을 때의 http 에서 고를 수 있습니다. 가짜 사이트 · 악성 코드 경고와 취소된 인증서에는 없고, 늘 안전한 연결만 쓰기로 정한 사이트(HSTS)는 PC 의 엔진이 받아 주지 않아 그렇다고 알려 드립니다
- 허용한 페이지는 주소 칸에 계속 "안전하지 않음" 으로 보입니다. 누르면 언제부터 무엇을 허용했는지 나오고, **다시 경고하기**로 되돌립니다
- 허용한 사이트를 보고, 찾고, 하나 · 여러 개 · 모두 지우기: PC 는 설정 › 개인 정보 › 보안 위험을 허용한 사이트, 휴대폰은 설정 › 차단과 보안. 쿠키와 사이트 자료를 지우면 함께 지워집니다. 이 기기에만 있습니다
- 비공개 창 · 개인 탭 · 사라지는 탭 · 임시 탭에서는 그 탭을 닫을 때까지만 기억하고 저장하지 않습니다
- PC: 허용한 페이지에서는 저장한 비밀번호를 넣기 전에 한 번 더 묻습니다. 휴대폰은 그런 페이지에서 비밀번호를 자동으로 채우지 않습니다
- PC: 인증서에 문제가 있는 인터넷 사이트도 두 번 확인한 뒤 열 수 있습니다. 전에는 내 네트워크의 기기만 되었습니다
- PC: 안내 화면의 단추를 글쇠(Tab · 화살표 · Enter)로 누르고, Alt+Shift+I 로 사이트 정보를 엽니다. 낮고 좁은 창에서 안내 화면의 단추가 잘리면 굴려서 볼 수 있습니다
- PC: 암호화 연결이 안 되는 옛 사이트가 http 로 열리지 않고 "페이지를 열지 못했습니다" 로 끝나던 것을 고쳤습니다

---
- The security risk page has a new choice: **Don't warn about this page again**. Devices with a certificate of their own, such as a router or NAS, no longer ask every time
- It covers only that address (including the port), that certificate and that problem. If the certificate changes or something else goes wrong you are warned again and told why, and other addresses inside the page are not opened along with it
- Available for certificate problems, and for http when encrypted connections are set to "Ask if it fails". Not for phishing and malware warnings or revoked certificates. On the PC, sites that insist on a secure connection (HSTS) can't be allowed because the engine refuses; ConNet tells you so
- An allowed page keeps showing "Not secure" in the address field. Click it to see what you allowed and since when, and **Warn me again** takes it back
- See, search and remove allowed sites, one, several or all: Settings › Privacy › Sites allowed despite a security risk on the PC, Settings › Blocking and security on the phone. Clearing cookies and site data removes them too. The list stays on this device
- In private windows and tabs, disappearing tabs and temporary tabs it is remembered only until that tab closes and never stored
- PC: before filling a saved password into an allowed page ConNet asks once more. The phone does not fill in passwords automatically on such pages
- PC: internet sites with a certificate problem can now be opened too, after confirming twice. Before, only devices on your own network could
- PC: buttons on notice pages work with the keyboard (Tab, arrows, Enter), Alt+Shift+I opens the site information, and notice pages scroll when a small window cuts them off
- PC: old sites without an encrypted connection ended in "The page couldn't be opened" instead of opening over http. Fixed

## 0.9.10 (2026-12-25)
- 누구나 받을 수 있는 첫 버전입니다. 설정 · 탭 · 즐겨찾기는 그대로 이어집니다
- 휴대폰: 주소 칸에서 지우기 키를 누르면 이어 채운 부분만 사라지고, 직접 친 글은 남습니다
- **업데이트한 뒤 다시 켜기** (설정, 폰 포함): 끄면 새 버전으로 바꾸기만 하고 브라우저를 다시 열지 않습니다. 폰이 막으면 알림으로 알려 드립니다

---
- The first version anyone can download. Settings, tabs and bookmarks stay as they are
- Phone: the delete key in the address field drops only the completion and keeps what you typed
- **Reopen after updating** (Settings, also on the phone): when off, it only installs the new version and does not open the browser again. If the phone blocks it, you get a notification

## 0.9.9 (2026-12-25)
- 자주 가는 사이트와 자주 찾는 말을 이어 채워 줍니다. 주소 칸에 몇 글자만 치면 나머지가 채워지고, Enter(휴대폰은 이동)를 누르면 바로 갑니다. 계속 치거나 지우면 사라집니다. 한글을 조합하는 동안에는 채우지 않고 목록으로만 보여 줍니다
- 추천 목록이 자주 · 요즘 쓴 차례로 나옵니다. 첫소리(ㄴㅇㅂ → 네이버)나 한/영을 잘못 두고 친 글(spdlqj → 네이버)로도 찾고, 빈 칸을 누르면 자주 쓰는 것이 나옵니다
- 추천을 한 줄씩 지울 수 있습니다: 줄 끝의 ×, PC 는 Shift+Delete 도. 방문 기록에서도 함께 지워지고, 바로 되돌릴 수 있습니다. 오른쪽 단추(휴대폰은 길게 누르기)로 "다시 추천하지 않기"
- 설정 › 자주 쓰는 말과 사이트: 기억한 것을 찾아 하나씩, 여러 개, 모두 지우고, 말과 사이트를 따로 끕니다
- 기억한 것은 이 기기에만 있고, 방문 기록을 지우면 같은 기간의 것이 함께 지워집니다. 비공개 창 · 개인 탭 · 사라지는 탭에서 한 일과 비밀번호 · 카드 번호 · 주민등록번호 · 인증 번호처럼 보이는 글은 기억하지 않습니다
- 휴대폰의 개인 탭과 임시 탭에서는 방문 기록의 추천이 나오지 않습니다

---
- Frequent sites and searches are completed as you type. A few letters in the address field are enough, and Enter (Go on the phone) takes you there. Typing on or deleting drops the completion. While a Korean syllable is being composed only the list is shown
- Suggestions are ordered by how often and how recently you used them. They are also found by Korean initial consonants and when typed with the wrong Korean/English keyboard, and an empty field shows the ones you use most
- Every suggestion can be deleted: the × at the end of the row, or Shift+Delete on the PC. It is removed from the history too and can be undone. Right-click (hold on the phone) for "Never suggest"
- Settings › Frequent words and sites: find what was remembered, delete one, several or all, and turn words and sites off separately
- What is remembered stays on this device, and clearing the history clears it for the same period. Private windows and tabs, disappearing tabs and anything that looks like a password, card number, resident number or one-time code are never remembered
- Private and temporary tabs on the phone no longer show suggestions from the history

## 0.9.8 (2026-12-25)
- 새 아이콘과 새 시작 애니메이션, 새 포인트 색. 설정 · 탭 · 즐겨찾기는 그대로 이어집니다
- 함께 쓰는 앱을 새 이름으로 부릅니다: PassOver (ShareNow), PackRat (ZipNow), SyncPier (SNCNow), FarHand (RemoteNow), StreamOn (PlayNow Host). 옛 이름으로 설치된 앱도 그대로 찾습니다

---
- New icon, new startup animation and a new accent colour. Settings, tabs and bookmarks stay as they are
- Our other apps go by their new names: PassOver (ShareNow), PackRat (ZipNow), SyncPier (SNCNow), FarHand (RemoteNow) and StreamOn (PlayNow Host). Apps still installed under the old name are found too

## Android 0.9.1 (2026-12-24)
- 유튜브 광고 차단: 켜고 끄기, 약하게 · 보통 · 세게, 막을 것 고르기, 채널마다 광고 보기, 로그인하지 않았을 때만 막기, 막히면 다른 방법으로 보던 곳부터 다시 열기(저절로 또는 단추로 강제 우회), 간단 재생기, 협찬 구간 건너뛰기(처음에는 꺼짐). 설정 › 차단과 보안 › 유튜브 광고, 또는 유튜브에서 주소 옆 방패
- 앱을 나가거나 화면을 꺼도 소리 이어 듣기: 알림과 이어폰 단추로 멈춤 · 재생, 사이트마다 끄고 켜기. 유튜브는 유료 회원에게만 주는 기능이라 처음에는 꺼져 있음
- 전체 화면 동영상이 가로로 돌아가고, 앱을 나가면 작은 창으로 이어짐. 전체 화면으로 바꿀 때 멈추던 것을 고침
- 메모리 사용량을 두 배쯤 크게 어림해 탭을 너무 일찍 내리던 것을 고침
- 전체 캡처에 머리말이 여러 번 찍히던 것, 읽기 모드의 아래 단추 줄이 보이지 않던 것, 다른 사이트의 그림이 탭에 남던 것을 고침
- 번역: 페이지 주소를 보내는 방식이 더는 되지 않아 페이지의 글을 보내도록 바꿈 (길면 앞부분만)
## 0.9.7 (2026-12-24)
- 모음판: 페이지의 글 · 그림 · 링크 · 표의 줄을 오른쪽 메뉴 › 모음판에 넣기, 또는 옆 칸으로 끌어다 놓아 모음. 출처를 누르면 그 페이지의 그 글이 있던 자리로 감. 표로 보며 숫자로 차례를 맞추고, 여러 개를 골라 비교하고, Markdown · HTML · CSV 와 모음판 파일로 저장. Alt+B, 메뉴 › 모음판
- 그림은 페이지가 이미 받은 것을 그대로 넣음(다시 받지 않음). 비공개 탭에서는 직접 넣은 것만, 어느 페이지였는지는 남기지 않음
- 나란히 비교: 두 페이지를 나란히 놓고 다른 숫자와 낱말, 한쪽에만 있는 글을 표시. 굴리면 같은 글끼리 같은 높이에 맞춤. 표는 줄의 이름으로 맞춰 다른 값만 보여 줌. 같은 페이지를 새로 받아 바뀐 곳을 볼 수도 있음. 탭 오른쪽 메뉴, 메뉴 › 탭과 창 › 나란히 비교
- 소리 나누기: 탭마다 크기 · 좌우 · 빠르기. 다른 탭이 소리를 내는 동안 줄이기(처음에는 꺼짐), 소리 나는 것 모두 멈추기(Alt+Shift+S)와 이어 듣기. Alt+S, 소리 나는 탭의 오른쪽 메뉴 › 소리 조절
- 사라지는 탭: 보통 창 안에서 저장 공간을 따로 쓰는 탭. 정한 시간이 지나거나 떠나면 닫히고 쿠키 · 기록 · 캐시를 남기지 않음. 남은 시간이 탭과 안내 줄에 보이고, 보통 탭으로 남길 수 있음. Ctrl+Alt+N, 링크 오른쪽 메뉴
- 바뀐 곳의 그래프를 칸의 너비에 맞게 그려 좁은 창에서도 글자가 겹치거나 작아지지 않음. 방문 경로의 "6곳" 이 두 줄로 나뉘던 것을 고침
## 0.9.6 (2026-12-24)
- 바뀐 곳: 페이지 전체나 가격 · 공지 같은 한 부분을 골라 두면 가끔 다시 열어 보고, 무엇이 달라졌는지(새 글, 없어진 글, 앞뒤 숫자) 알려 줌. 숫자는 작은 그래프로 기록. 확인하는 때는 15분 ~ 일주일 또는 직접. 페이지 오른쪽 메뉴 · 고른 글 · 탭 메뉴 › 바뀌면 알리기, 새 탭과 메뉴 › 바뀐 곳
- 바뀐 내용은 화면 오른쪽 아래에 띄우고(포커스를 가져가지 않음, 전체 화면 · 게임 중에는 띄우지 않음), 페이지를 열면 달라진 곳에 테두리를 그려 줌. 읽은 글은 이 PC 에만 있음
- 페이지 고치기: 부분을 눌러 숨기기, 끌어 옮기기, 모서리로 크기 바꾸기, 색과 글 바꾸기. 이 페이지만 또는 사이트 전체에 적용되고 다음에 열어도 그대로. 되돌리기, 원래 모습 보기, 목록에서 하나씩 끄기, 파일로 주고받기. 페이지 오른쪽 메뉴 › 이 페이지 고치기, 메뉴 › 화면 고르기 › 고친 페이지
- 방문 경로: 어느 페이지에서 어느 페이지로 갔는지 이어서 보여 줌. 한 가지를 탭 묶음으로 다시 열기, 이름 붙이기, 파일로 저장. 탭 메뉴 › 이 탭이 온 길, 방문 기록 › 방문 경로. 원하면 본 페이지의 글로도 찾음(처음에는 꺼짐). 방문 기록을 지우면 함께 지워짐
- 셋 다 비공개 탭에서는 기록하지 않고, 쓰지 않으면 아무 일도 하지 않음
- 유튜브처럼 주소만 바꾸며 옮겨 가는 사이트에서 본 페이지도 방문 기록에 남음
## 0.9.5 (2026-12-24)
- 영상 작은 창: 재생 중인 영상에 마우스를 올리고 "작은 창" 을 누르면 다른 창 위에 떠서 계속 나옴. Alt+P, 탭과 영상의 오른쪽 메뉴로도. 다른 사이트에 끼워 넣은 영상도 됨
- 작은 창에서 바로: 자리 옮기기, 10초 뒤로 · 앞으로, 다음 영상, 속도, 소리(바퀴), 자막 고르기. 사이트가 띄우는 자막도 그대로 보이고, 유튜브 광고 차단과 협찬 건너뛰기도 그대로 됨
- 여러 개를 함께 띄우고 나란히 놓기. 소리는 고른 창에서만 (모두 내기도 됨)
- 끌어 옮기면 구석과 다른 작은 창에 붙고, 모니터마다 자리와 크기를 기억함. 진하기 조절, 클릭이 뒤로 지나가게 하기(Ctrl 을 누른 채 올리면 다시 잡힘). 쓰던 프로그램에서 포커스를 가져가지 않음
- 게임을 하는 동안에는 작아지고 클릭은 게임으로 감. 탭을 바꾸거나 창을 내리면 저절로 띄우기(처음에는 꺼짐, 사이트마다 고를 수 있음). 설정 › 개인 정보 › 영상 작은 창
- 사이트가 작은 창을 막아 둔 영상은 띄우지 않고 한 줄로 알려 줌 (0.9.4 까지는 그래도 띄웠음)
- Now 앱 웹: 이 PC 에 켜져 있는 Now 앱의 웹 화면을 새 탭과 주소 칸(now 나 앱 이름)에서 바로 엶. 다른 기기의 앱은 메뉴 › Now 앱 웹 열기에서 "집 네트워크에서 찾기" 를 누를 때만 찾음
- Now 앱이 스스로 만든 인증서는 지문으로 확인해 기억하고, 달라지면 열지 않고 알려 줌
## 0.9.4 (2026-12-24)
- 뒤로 · 앞으로가 바로 됨: 떠난 페이지를 잠시 그대로 두었다가 보던 자리와 쓰던 글까지 그대로 다시 보여 줌. 다시 받거나 다시 그리지 않음. 새 탭 화면이나 설정에 들렀다 돌아올 때도 마찬가지
- 남겨 두는 페이지는 탭에서 1 ~ 3 장(램과 메모리 한도에 따라)이고 시간이 지나면 지움. 여러 페이지를 옮겨 다니면 메모리를 조금 더 씀. 끄려면 실험 스위치 › 뒤로 가기 캐시 끄기
- 떠나 있는 동안 그 사이트의 차단 설정을 바꾸면 돌아올 때 새로 읽음. 막은 수도 그 페이지의 것으로 되돌아옴
- 새 페이지가 앞 페이지에서 보던 높이로 내려가 열리던 것을 고침
- 쿠키를 모두 막은 사이트: PC 가 바쁠 때 첫 요청에 옛 쿠키가 실려 가던 일이 있어, 지운 뒤에만 요청하게 함
## 0.9.3 (2026-12-24)
- 유튜브 광고 차단: 필터 목록의 유튜브 규칙이 여럿이면 하나만 듣던 것과, 목록 규칙이 우리 차단을 덮던 것을 고침. 차단을 끄거나 광고를 보기로 한 채널에서는 필터 목록도 아무것도 지우지 않음. 연결이 느려 멈춘 것을 막힌 것으로 보고 다시 열던 것을 고침 (영상이 한 번도 시작되지 않았고 연결이 빠를 때만 우회)
- 저장한 비밀번호를 보기 · 복사 · 고치기 · 내보내기 전에 PIN 이나 지문(Windows Hello)으로 본인인지 확인. PIN 이 없는 PC 에서는 Windows 비밀번호로. 볼 때마다 · 5분 동안 묻지 않음 · 확인하지 않음 가운데 고르고, 로그인 칸에 채울 때는 묻지 않음. 설정 › 비밀번호
- 비밀번호를 CSV 로 내보내기
- ConNet 방식의 막대를 왼쪽 · 오른쪽에도 둘 수 있음. 탭이 이름까지 위에서 아래로 놓이고, 안쪽 가장자리를 끌면 너비가 바뀜. 설정 › 모양과 테마
- 막대를 저절로 숨기기: 가장자리에 대면 나오고, 다른 사이트로 가면 주소를 볼 수 있게 잠깐 나옴
- 탭을 다른 창의 원하는 자리로 끌어 옮기기. 페이지를 다시 읽지 않음
- 막대의 메모리 숫자를 누르면 옆 칸에 탭마다 쓰는 양, 메모리 한도, 쉬는 탭 찾기가 나옴
## 0.9.2 (2026-12-24)
- 비밀번호 저장과 채우기를 직접 만든 것으로 바꿈: 로그인하면 저장할지 한 줄로 묻고, 로그인 칸을 누르면 저장한 계정이 나옴. 강한 비밀번호 만들기, 찾기 · 고치기 · CSV 가져오기는 설정 › 비밀번호. Windows 계정으로 암호화해 이 PC 에만 두고, 비공개 탭에서는 쓰지 않음. 0.9.1 에서 저장한 비밀번호는 웹 엔진이 계속 채워 주며, 한 번 로그인하면 새 저장소에도 넣을지 물어봄
- 영어 화면. 설정 › 모양과 테마 › 언어에서 고름
- 유튜브 광고 차단: 긴 영상의 중간 광고, 쇼츠, 재생목록, 다른 사이트에 끼워 넣은 영상까지 확인. 필터 목록이 깨지거나 갑자기 줄어들면 앞의 좋은 목록을 쓰고, 손으로 되돌릴 수도 있음
- 웹 엔진이 갑자기 꺼졌을 때 탭이 여러 개면 되살아나지 못하던 것을 고침. 옆 칸과 미리 보기도 함께 되살림
- 페이지에 한글이 입력되지 않으면 알아채고 다른 방식으로 바꿀지 물어봄. 빈 새 탭에서 바로 한글을 치면 입력 칸이 열림
- 나중에 열린 안쪽 틀(iframe)에도 광고 자리 숨기기가 적용됨
- 새 버전을 설치한 뒤 "갑자기 꺼졌다" 고 나오던 안내를 고침
- 제거할 때 모두 지우기를 고르면 쿠키와 캐시가 든 폴더도 지움
- 암호 파일로 내보내기 · 가져오기가 지금 프로필의 북마크를 씀
## 0.9.1 (2026-12-24)
- 유튜브 광고 차단: 켜고 끄기, 세기, 막을 것 고르기, 채널마다 광고 보기, 막히면 다른 방법으로 저절로 다시 열기(강제 우회), 협찬 구간 건너뛰기(처음에는 꺼짐). 설정 › 유튜브 광고, 또는 유튜브에서 주소 옆 자물쇠
- 막대에서 탭을 누르고 뗄 때 가끔 나던 오류를 고침
- 처음 설정을 마치면 새 탭이 두 개 남던 것을 고침
## 0.9.0 (2026-12-24)
첫 시험판.
- 일반 방식과 ConNet 방식, 처음 켤 때 고르기
- 입력 칸, 빠른 메뉴, 한눈에 보기, 그룹, 분할, 링크 미리 보기
- 광고 · 추적 · 쿠키 · 지문 차단, 사이트별 설정, 내 규칙
- 쉬는 탭, CPU 와 램 상한, 게임 모드
- 내려받기(멈춤, 이어 받기, 탭을 닫아도 계속), 세션 되살리기
- 터치 동작, 우리 화면으로 바꾼 알림 상자 · 오류 · 인증서 · 인쇄
- 아직 없음: 영어 화면, 라이트 · 다크 플러스 테마, 휴대폰 앱
