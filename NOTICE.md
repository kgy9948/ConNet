# NOTICE

ConNet — Copyright (c) 2026 kgy9948 (NAMU.LABS), MIT License (LICENSE 파일 · see LICENSE).

| 구성 요소 · Component | 쓰는 곳 · Used in | 라이선스 · License |
|---|---|---|
| Microsoft.Web.WebView2 SDK (WebView2Loader.dll 포함 · incl. WebView2Loader.dll) | Windows | BSD-3-Clause |
| Readability.js (Arc90, Mozilla) `src/Scripts/readability.js` | Windows, Android | Apache-2.0 |
| Public Suffix List `src/Scripts/psl.txt` ([원본 · source](https://publicsuffix.org)) | Windows, Android | MPL-2.0 |
| AndroidX (Compose, Core, Activity, Lifecycle, WebKit) · Kotlin · kotlinx.coroutines | Android | Apache-2.0 |
| FreeDroidWarn (woheller69), 안내의 문장과 링크 · text and links of the startup notice | Android | Apache-2.0 |
| Gradle Wrapper | 만들 때만 · build only | Apache-2.0 |

웹 엔진(Microsoft Edge WebView2 런타임 · Android System WebView)은 들어 있지 않고 기기에 있는 것을 씁니다.
The web engine (Microsoft Edge WebView2 Runtime, Android System WebView) is not included; ConNet uses the one on your device.

## 필터 목록 · Filter lists
필터 목록은 이 저장소와 설치 파일에 **들어 있지 않습니다**. 켰을 때 만든 곳에서 사용자의 기기가 직접 받습니다. EasyList · EasyPrivacy · EasyList Cookie · Fanboy's Annoyance (GPLv3 또는 CC BY-SA 3.0), uBlock filters · List-KR (GPLv3), Peter Lowe's list (McRae GPL). 목록마다의 라이선스는 차단 화면에 적혀 있습니다.
Filter lists are **not** part of this repository or the installers. Your device downloads them from their makers when they are turned on. Each list's licence is shown on the blocking page.

목록의 문법과 스크립틀릿 이름은 널리 쓰이는 것을 따르지만, 엔진 · 스크립틀릿 · 유튜브 광고 차단 코드는 직접 썼습니다.
The filter syntax and scriptlet names follow common usage; the engine, the scriptlets and the YouTube ad blocking code were written for ConNet.

ConNet 은 Microsoft · Google · YouTube · Mozilla 와 관계가 없으며, 이름은 각 회사의 상표입니다.
ConNet is not affiliated with Microsoft, Google, YouTube or Mozilla. Names are trademarks of their owners.

## Microsoft.Web.WebView2 (BSD-3-Clause)
Copyright (C) Microsoft Corporation. All rights reserved.

Redistribution and use in source and binary forms, with or without modification, are permitted provided that the following conditions are met:
- Redistributions of source code must retain the above copyright notice, this list of conditions and the following disclaimer.
- Redistributions in binary form must reproduce the above copyright notice, this list of conditions and the following disclaimer in the documentation and/or other materials provided with the distribution.
- The name of Microsoft Corporation, or the names of its contributors may not be used to endorse or promote products derived from this software without specific prior written permission.

THIS SOFTWARE IS PROVIDED BY THE COPYRIGHT HOLDERS AND CONTRIBUTORS "AS IS" AND ANY EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT LIMITED TO, THE IMPLIED WARRANTIES OF MERCHANTABILITY AND FITNESS FOR A PARTICULAR PURPOSE ARE DISCLAIMED. IN NO EVENT SHALL THE COPYRIGHT OWNER OR CONTRIBUTORS BE LIABLE FOR ANY DIRECT, INDIRECT, INCIDENTAL, SPECIAL, EXEMPLARY, OR CONSEQUENTIAL DAMAGES (INCLUDING, BUT NOT LIMITED TO, PROCUREMENT OF SUBSTITUTE GOODS OR SERVICES; LOSS OF USE, DATA, OR PROFITS; OR BUSINESS INTERRUPTION) HOWEVER CAUSED AND ON ANY THEORY OF LIABILITY, WHETHER IN CONTRACT, STRICT LIABILITY, OR TORT (INCLUDING NEGLIGENCE OR OTHERWISE) ARISING IN ANY WAY OUT OF THE USE OF THIS SOFTWARE, EVEN IF ADVISED OF THE POSSIBILITY OF SUCH DAMAGE.
