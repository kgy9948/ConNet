# ConNet · Android

여러 브라우저의 좋은 기능을 한데 모은 브라우저 ConNet 의 Android 판입니다. 페이지는 기기의 Android System WebView 가 그리고, 그 밖의 화면(메뉴 · 대화 상자 · 오류 · 권한 · 글 고르기 · 내려받기)은 모두 직접 만든 것입니다.

- 두 가지 방식: **일반 방식**(위 또는 아래의 주소 표시줄 + 탭 단추)과 **ConNet 방식**(페이지가 화면을 다 쓰고 아래 막대 하나). 탭을 잃지 않고 언제든 바꿈
- 손짓: 막대를 옆으로 = 옆 탭 · 위로 = 입력 판 → 한눈에 보기 · 누르고 있기 = 여덟 방향 빠른 메뉴 · 페이지 오므리기 = 한눈에 보기 · 링크 누르고 있기 = 미리 보기 · 두 손가락 두드리기 = 되돌리기. 모두 바꿀 수 있고, 지도처럼 페이지가 쓰는 손짓은 페이지가 먼저
- 차단: PC 판과 같은 엔진을 Kotlin 으로 옮김 (EasyList · EasyPrivacy · List-KR · uBlock filters), 숨기기 · 스크립틀릿 · 추적 꼬리표 떼기 · HTTPS 먼저 · 기기 정보 흐리기
- 탭: 쉬기 · 내리기 · 메모리 한도 · 그룹 · 나란히 보기 · 개인 탭 · 스스로 닫히는 임시 탭 · 나뉜 저장 공간, 앞뒤 기록까지 되살리는 세션
- 이어받는 내려받기, 읽기 모드와 소리 내어 읽기, 전체 캡처, 인쇄 · PDF, 북마크 가져오기 / 내보내기, 사용자 스크립트 · 스타일, 콘솔과 요청 기록

## 만들기
`./gradlew :app:assembleRelease` (JDK 17+). 서명 키는 `android/signing/` (저장소에 넣지 않음). `src/Scripts` 의 스크립트와 공용 접미사 목록을 PC 판과 함께 씁니다.

## 시험
- 단위: `./gradlew :app:testDebugUnitTest` (`CN_LISTS=폴더` 를 주면 실제 차단 목록으로도)
- 화면: `python tests/server.py` 를 켜고 에뮬레이터에서 `python tests/t_core.py`, `tests/t_hands.py`, `tests/t_more.py`, `tests/t_yt.py`, `tests/t_media.py`, `tests/t_extra.py`, `tests/t_look.py`

---
ConNet for Android: a browser on the system WebView with its own surfaces for everything around the page. Two layouts over the same tabs, gesture-first bar, content blocking with the same engine and lists as the PC version, resting/unloading tabs with a memory limit, private/temporary tabs and containers, resumable downloads, reader, user scripts and a request log.
