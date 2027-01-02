# ConNet

**탭과 주소를 내 손에 맞게 두는 웹 브라우저. 광고 차단, 분할, 한눈에 보기, 탭마다의 메모리 상한.**
**A web browser that puts tabs and the address where you want them, with ad blocking, split view, a tab overview and memory limits.**

**[웹사이트 · Website](https://kgy9948.github.io/ConNet/)** · [다운로드 · Download](../../releases/latest) · Windows 10 · 11 (x64), Android 8+

웹 페이지는 기기에 이미 있는 엔진이 그립니다(Windows: Microsoft Edge WebView2, Android: System WebView). 화면과 기능은 모두 직접 만들었습니다.

## 할 수 있는 일
- **두 가지 방식**: 탭과 주소가 위에 있는 일반 방식, 페이지가 화면을 다 쓰고 막대 하나로(아래 · 위 · 왼쪽 · 오른쪽) 쓰는 ConNet 방식. 언제든 바꾸고 열린 탭은 그대로
- **입력 칸 하나**: 주소, 검색, 열린 탭, 기록, 기능을 한곳에서. Enter 를 누르면 무엇이 되는지 글로 보여 줌
- **배치 변경**은 PC에서 탭 또는 분할선을 오른쪽 클릭하세요. Ctrl+Shift+F2(좌우), F3(상하), F4(세 칸), F5(네 칸). 휴대폰은 멀티 뷰를 연 뒤 메뉴에서 방향을 바꿉니다.
- **멀티 뷰**는 메뉴에서 함께 볼 탭을 고릅니다. PC에서는 최대 네 칸을 열고 경계선을 끌어 크기를 맞춥니다. 휴대폰에서는 같은 모드로 연 웹페이지 두 개를 함께 보고 옆 탭을 바꿀 수 있습니다.
- **한눈에 보기**: 탭을 미리 보기로 펼쳐 옮기고, 묶고, 찾고, 옆에 붙여 분할
- **차단**: 광고, 추적, 다른 사이트 쿠키, 지문 수집을 사이트마다 정함. 접속을 까다롭게 살피는 쇼핑몰 · 은행에서는 사이트 자신의 요청을 건드리지 않음. 유튜브 광고도 막음 (아래 '알아 둘 점')
- **바로 열리고 바로 돌아감**: 추적용 꼬리를 떼거나 https 로 바꿔도 이동은 한 번. 스스로 넘어가는 페이지는 뒤로 갈 때 건너뛰고, https 가 안 되는 사이트는 원래 주소로 엶
- **바뀐 곳**: 가격이나 공지처럼 페이지의 한 부분을 골라 두면 가끔 다시 보고 달라진 것을 알려 줌
- **페이지 고치기**: 부분을 숨기고, 옮기고, 크기와 글을 바꿔 두면 다음에 열어도 그대로
- **방문 경로**: 어느 페이지에서 어느 페이지로 갔는지 이어서 보고, 한 가지를 탭 묶음으로 다시 열기
- **나중에 볼 자리 · 쪽지**: 읽던 줄을 그대로 남겨 두었다가 그 줄부터 다시 보고, 페이지의 글 옆에 쪽지를 붙임. 사이트는 쪽지를 읽지 못함
- **모음판**: 여러 페이지의 글 · 그림 · 링크 · 표의 줄을 한곳에 모아 견주고, PC 와 휴대폰이 파일로 주고받음
- **영상 작은 창**: 영상 여러 개를 다른 창 위에 띄우고 자리 · 속도 · 소리 · 자막을 거기서 고름
- **가볍게**: 안 보는 탭은 쉬게 하고, CPU 상한과 메모리 상한을 정함. 게임을 하면 저절로 줄어듦
- **접속**: 암호화 DNS 와 막힌 사이트 우회. 고르기 전에는 꺼져 있고 이 브라우저에만 적용. VPN 이 아님
- **비밀번호**: Windows 계정으로 암호화해 이 PC 에만 둠. 볼 때는 PIN 이나 지문으로 확인
- 터치 손짓, 이어 받기, 읽기 모드, 페이지 전체 찍기, 사용자 스크립트와 스타일, 개발 도구, 명령줄 `connet`
- 심플 라이트 · 심플 다크 · 자동, 한국어 · English, 앱 안에서 끝나는 업데이트

## 알아 둘 점
- **유튜브 광고 차단**: 유튜브는 자주 바뀌어서 한동안 안 될 수 있습니다. 광고 차단은 유튜브 이용 약관에 어긋나며, 로그인한 계정에는 작은 위험이 있습니다. 채널마다 광고를 보게 하거나, 설정에서 통째로 끌 수 있습니다.
- 크롬 웹 스토어에서 확장을 바로 설치할 수는 없습니다. Windows 판은 압축을 푼 폴더로 넣을 수 있고, 사용자 스크립트(.user.js)는 양쪽에서 됩니다.
- Android 에서는 웹 푸시 알림과 패스키를 쓸 수 없습니다. 시스템 WebView 가 막아 둔 것입니다.
- 방문 기록과 사용 통계를 어디로도 보내지 않습니다. 스스로 접속하는 곳은 필터 목록 주소와, 하루 한 번 새 버전을 확인하는 kgy9948.github.io · GitHub 입니다. 추천 단어 · 협찬 구간 정보는 켰을 때만 씁니다.

## 명령줄
`connet open <주소>` · `connet tabs` · `connet status --json` · `connet game on|auto` · `connet help`

## 빌드
- Windows: `dotnet build ConNet.csproj -c Release` (.NET SDK 8 이상, 결과는 .NET Framework 4.8)
- Android: `cd android && ./gradlew :app:assembleRelease` (JDK 17 이상)
- 기능과 상태: [FEATURES.md](FEATURES.md) · 폰과 나누는 형식: [FORMATS.md](FORMATS.md) · 들어간 것: [NOTICE.md](NOTICE.md)

문제는 앱의 정보 › 문제 알리기에서 보내 주세요. kgy9948@naver.com · [X @daenamu_Labs](https://x.com/daenamu_Labs) · MIT License

---

## English
Pages are drawn by the engine already on your device (Microsoft Edge WebView2 on Windows, System WebView on Android). Everything around them was built for ConNet.

- **Two layouts**: tabs and address on top, or a full-size page with a single bar on any edge. Switch any time; your tabs stay
- **One input** for addresses, search, open tabs, history and commands. It tells you what Enter will do
- **Overview**: spread out tab previews to move, group, find or split them
- **Connection**: encrypted DNS and a bypass for blocked sites. Off until you choose it, for this browser only. Not a VPN
- **Blocking** of ads, trackers, third-party cookies and fingerprinting, set per site. On shops and banks that check visitors strictly, the site's own requests are left alone. YouTube ads too (see below)
- **Straight in, straight back**: removing tracking parts or trying https stays one navigation. Pages that move on by themselves are skipped when you go back, and a site that does not work over https opens at its own address
- **Changes**: pick a price or a notice on a page and be told when it is different
- **Change page**: hide, move, resize or reword parts of a page; it stays that way next time
- **Paths**: see how you got from page to page and reopen a branch as a tab group
- **Read later and notes**: come back to the exact line, and stick notes next to text on a page. Sites cannot read them
- **Board**: collect text, images, links and table rows from many pages, compare them, and exchange them between PC and phone as a file
- **Floating videos**, resting tabs, **CPU and memory limits**, lighter while you play a game
- **Passwords** encrypted with your Windows account, kept on this PC only
- Touch gestures, resumable downloads, reader, full-page capture, user scripts and styles, developer tools, the `connet` command
- Simple light, simple dark or automatic; Korean and English; updates that finish inside the app

**Good to know**
- **YouTube ad blocking**: YouTube changes often, so blocking may fail for a while. Blocking ads is against YouTube's terms and carries a small risk for a signed-in account. You can allow ads per channel or turn it off completely.
- Extensions can't be installed straight from the Chrome Web Store. On Windows you can add an unpacked folder; user scripts work on both. On Android, web push and passkeys are not available in the system WebView.
- No browsing history or statistics are sent anywhere. On its own ConNet contacts the filter list addresses and, once a day for new versions, kgy9948.github.io and GitHub. Search suggestions and SponsorBlock only when you turn them on.

MIT License · third-party parts: [NOTICE.md](NOTICE.md)
