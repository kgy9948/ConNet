# ConNet · Android 바뀐 내용

## Android 0.9.5
- 바뀐 곳: 가격 · 공지 · 표 한 줄처럼 한 부분이나 페이지 전체를 골라 두면 가끔 다시 열어 보고 무엇이 달라졌는지(새 글, 없어진 글, 앞뒤 숫자) 알림으로 알려 줌. 메뉴 › 바뀌면 알리기, 메뉴 › 바뀐 곳
- 숫자는 작은 그래프로 남고, 손가락을 대면 그때의 값이 나옴. 페이지를 열면 달라진 곳에 테두리를 그려 줌. 확인하는 때는 15분 ~ 일주일 또는 직접, 와이파이에서만 하게 할 수도 있음. 앱을 닫아도 확인하지만 기기의 배터리 절약에 따라 늦어질 수 있음
- 페이지 고치기: 부분을 눌러 숨기기, 끌어 옮기기, 동그라미를 끌어 크기 바꾸기, 색 · 글 바꾸기. 이 페이지만 또는 사이트 전체에 적용되고 다음에 열어도 그대로. 되돌리기, 원래 모습 보기, 하나씩 끄기. 메뉴 › 페이지 고치기, 설정 › 페이지 › 고친 페이지
- 방문 경로: 어느 페이지에서 어느 페이지로 갔는지 나무 모양으로 보여 줌. 누르고 있으면 여기부터 탭 그룹으로 다시 열기, 이름 붙이기, 지우기. 원하면 본 페이지의 글로도 찾음(처음에는 꺼짐). 방문 기록을 지우면 함께 지워짐
- 셋 다 파일로 보내고 가져올 수 있고 PC 의 ConNet 과 같은 형식. 가져오기 전에 무엇이 들었는지 먼저 보여 줌
- 개인 탭과 임시 탭에서는 아무것도 남기지 않음. 읽은 글은 이 기기에만 있음. 쓰지 않으면 예약도 확인도 하지 않음
- 지도처럼 두 손가락을 스스로 쓰는 페이지에서, 기기가 바쁠 때 한눈에 보기가 대신 열릴 수 있던 것을 고침
- 소리를 들으며 홈으로 나갈 때 기기가 바쁘면 소리가 끊길 수 있던 것을 막음

Changes: follow a page or one part of it (a price, a notice, a table row) and get a notification with the change itself; numbers are kept as a small chart you can touch. Change page: tap a part to hide, move, resize, recolour or rewrite it, for one page or the whole site, with undo and the original view. Paths: history as a tree of which page led to which, open a branch as a tab group, name it. All three can be exchanged with ConNet for Windows as files. Nothing is recorded in private and temporary tabs, and unused features do nothing. Playing sound is less likely to stop when leaving the app on a busy device.

## Android 0.9.4
- 작은 창: 전체 화면을 거치지 않고 보던 영상을 앱 밖의 작은 창으로 띄움. 영상 위의 단추(재생을 시작할 때와 영상을 누를 때 잠깐 보임), 메뉴, 빠른 메뉴에서. 창에는 10초 뒤로 · 멈춤/재생 · 10초 앞으로 단추가 있고, 돌아오면 읽던 자리 그대로
- 앱 밖의 창을 닫으면 멈춤. 백그라운드 재생을 켠 사이트면 소리만 이어짐
- 탭 위에 띄우기: 다른 탭을 보는 동안 영상이 구석에 떠 있음. 끌면 가까운 구석에 붙고, 두 손가락으로 크기를 바꾸고, 원래 탭으로 돌아가거나 닫을 수 있음. 자리와 크기는 기억함. 이대로 앱을 나가면 앱 밖의 작은 창이 되고, 돌아오면 다시 탭 위에 놓임
- 설정(페이지): 앱을 나가면 저절로 작은 창으로, 탭을 옮기면 저절로 탭 위에 (둘 다 처음에는 꺼짐), 영상 위 단추 끄기
- 다른 사이트에 끼워 넣은 영상도 됨. 영상과 자막만 보이고 사이트의 단추는 가림. 사이트가 작은 창을 막아 둔 영상은 앱 밖으로 띄우지 않고 알려 줌
- 유튜브는 "유튜브에서도 이어 듣기"를 켠 때만 앱 밖으로 나감 (전체 화면에서 나갈 때도 같음). 앱 안에서는 늘 됨
- 소리가 나는 동안 앱을 나갔다가 바로 돌아오면 앱이 꺼질 수 있던 것을 고침

Videos can be moved to a small window outside the app without going fullscreen first, from a button on the video, the menu or the quick menu, with 10 s back, play / pause and 10 s forward. Closing it pauses, or keeps the sound if background playback is on for the site. Inside the app a video can float over other tabs: drag it to a corner, pinch to resize, go back to its tab or close it. Both can also happen by themselves when you leave the app or switch tabs (off at first). YouTube leaves the app only with its background playback switch on, now also from fullscreen. Fixed a crash when returning to the app right after leaving it with sound playing.

## Android 0.9.3
- 뒤로 · 앞으로 갈 때 앞서 본 페이지가 다시 읽히지 않고 보던 자리 그대로 나옴. 다른 사이트를 여러 번 거쳐도 됨 (전에는 한 걸음 뒤부터 새로 읽었음). 남겨 두는 페이지 수는 기기 메모리와 절약 설정을 따름
- 사이트가 보관을 금지한 페이지(네이버 첫 화면, 유튜브 등)는 다시 읽어야 하지만, 그동안 떠날 때 보던 모습을 그 자리에 보여 줌
- 뒤로 손짓: 손을 떼는 순간 옮겨 가기 시작함. 유튜브처럼 한 문서 안에서 바뀌는 곳에서 그림이 2초 가까이 멈춰 있던 것을 고침
- 막은 수와 요청 기록이 페이지마다 맞게 남음: 페이지가 뜨기 직전에 막은 것이 빠지던 것을 고치고, 뒤로 가면 그 페이지의 숫자가 돌아옴
- 링크로 연 탭을 보는 동안 원래 탭은 내리지 않음
- 차단 목록을 받다가 끊기면 바로 한 번 더, 그래도 안 되면 11분 뒤에 다시 받음 (전에는 앱을 다시 켤 때까지 빠진 채였음)

Going back or forward shows the earlier page at once, at the same place, also across several sites. Pages whose site forbids keeping them are reloaded behind a picture of how you left them. The back swipe starts moving when you let go, single-document sites such as YouTube no longer freeze for two seconds after it, and the blocked count is right for every page. A block list whose download breaks off is fetched again.

## Android 0.9.2
- 일반 방식의 주소 표시줄을 위나 아래에 둘 수 있음: 설정 › 모양, 처음 화면, 주소를 누르고 있으면 나오는 메뉴. 옮겨도 열어 둔 탭과 읽던 자리는 그대로
- 아래에 두면 입력 칸이 글자판 위로 따라 올라오고 가장 맞는 결과가 손가락 바로 위에 옴. 넓은 화면에서는 탭 줄도 함께 내려옴
- 내려 읽는 동안 막대 숨기기가 위에 둔 주소 표시줄에서도 됨. 페이지에 글을 쓸 때 위쪽이 비어 보이던 것을 고침
- 페이지에서 찾기 칸이 주소 표시줄이 있는 쪽에 나옴
- 홈으로 쓸어 올릴 때 막대가 따라 열리지 않게 함
- 백그라운드 재생을 설정 위쪽 '소리와 영상'과 재생 중의 메뉴에서 바로 켜고 끔. 유튜브 스위치는 따로 있고 처음에는 꺼져 있으며, 유튜브를 듣다 앱을 나갔다 오면 한 번만 물어봄
- 재생 알림에 10초 앞뒤 단추와 그림, 이어폰의 앞뒤 단추 = 10초. 화면이 꺼진 동안에도 다음 곡이 이어지고, 소리가 나는 동안만 기기를 깨워 둠

Address bar at the top or the bottom in the standard layout, hiding on scroll for both, find bar on the same side, background playback easy to find with its own YouTube switch, 10-second buttons and artwork in the notification.

## 0.9.1
- 유튜브 광고 차단: 켜고 끄기, 약하게 · 보통 · 세게, 막을 것 고르기, 채널마다 광고 보기, 로그인하지 않았을 때만 막기, 막히면 다른 방법으로 보던 곳부터 다시 열기(저절로 또는 단추로 강제 우회), 간단 재생기, 협찬 구간 건너뛰기(처음에는 꺼짐). 설정 › 차단과 보안 › 유튜브 광고, 또는 유튜브에서 주소 옆 방패
- 앱을 나가거나 화면을 꺼도 소리 이어 듣기: 알림과 이어폰 단추로 멈춤 · 재생, 사이트마다 끄고 켜기. 유튜브는 유료 회원에게만 주는 기능이라 처음에는 꺼져 있음
- 전체 화면 동영상이 가로로 돌아가고, 앱을 나가면 작은 창으로 이어짐. 전체 화면으로 바꿀 때 멈추던 것을 고침
- 메모리 사용량을 두 배쯤 크게 어림해 탭을 너무 일찍 내리던 것을 고침
- 전체 캡처에 머리말이 여러 번 찍히던 것, 읽기 모드의 아래 단추 줄이 보이지 않던 것, 다른 사이트의 그림이 탭에 남던 것을 고침
- 번역: 페이지 주소를 보내는 방식이 더는 되지 않아 페이지의 글을 보내도록 바꿈 (길면 앞부분만)

YouTube ad blocking with its own page, sound outside the app, fullscreen rotation and picture-in-picture, a corrected memory estimate, fixes for capture, reader and translation.

## 0.9.0 (시험판)
- 처음 나온 판: 두 가지 화면 방식, 손짓, 한눈에 보기, 빠른 메뉴, 링크 미리 보기
- 광고 · 추적기 차단(PC 판과 같은 목록과 규칙), 숨기기, 차단 방해 풀기, 추적 꼬리표 떼기, HTTPS 먼저
- 탭 쉬기 · 내리기 · 메모리 한도, 개인 탭 · 임시 탭 · 나뉜 저장 공간, 세션 되살리기
- 이어받는 내려받기, 읽기 모드, 소리 내어 읽기, 전체 캡처, 인쇄 · PDF, 북마크 가져오기 / 내보내기, 사용자 스크립트 · 스타일

First version: two layouts, gestures, overview, quick menu, link preview, content blocking, resting tabs with a memory limit, private/temporary tabs and containers, resumable downloads, reader, capture, bookmark import, user scripts.
