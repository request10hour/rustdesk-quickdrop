![QuickDrop · RustDesk 파일 전송기](../assets/hero-ko.png)

<p align="center">
  <a href="https://github.com/request10hour/rustdesk-quickdrop/releases/latest/download/QuickDrop.exe"><strong>↓ QuickDrop.exe 다운로드</strong></a> &nbsp; · &nbsp;
  <a href="https://github.com/request10hour/rustdesk-quickdrop/releases/latest">버전 정보와 SHA-256</a> &nbsp; · &nbsp;
  <a href="../README.md">English &amp; other languages</a>
</p>

**파일명까지 통째로 붙여넣으세요.** QuickDrop은 RustDesk에 연결된 PC 사이에서 파일과 폴더를 주고받는 작은 Windows 앱입니다. 경로에서 파일명을 지우거나 목록에서 긴 이름을 다시 찾을 필요가 없습니다.

**Windows x64** · .NET Framework 4.8 · 설치 없이 실행 · 9개 언어 지원 · 비공식 프로젝트

## 처음 사용하기

1. RustDesk로 원격 PC에 연결합니다. 해당 세션에서 파일 전송이 허용돼 있어야 합니다.
2. 조작하는 쪽 Windows PC에서 **QuickDrop.exe**를 실행합니다. 원격 PC에는 따로 설치할 것이 없습니다.
3. 왼쪽 위의 세션 이름을 확인합니다. 여러 PC에 연결했다면 이름을 눌러 선택하세요.

| 하고 싶은 일 | 사용 방법 |
| --- | --- |
| **↓ 받기** | 원격 경로 `/home/demo/exports/cover.png`를 붙여넣고 **받기**를 누릅니다. 처음에 고른 폴더를 다음 실행에도 기억합니다. |
| **↑ 보내기** | 내 PC의 경로 `C:\Work\cover.png`를 붙여넣거나 탐색기에서 끌어 놓고 **보내기**를 누릅니다. RustDesk의 원격 창에 열려 있는 폴더로 보냅니다. |
| **받을 폴더 바꾸기** | 왼쪽 아래에는 `Desktop`처럼 마지막 폴더명만 보입니다. 마우스를 올리면 전체 경로가 보이고, 누르면 다른 폴더를 고를 수 있습니다. |
| **보낼 폴더 바꾸기** | **보내기**를 우클릭한 뒤 원격 PC에 있는 폴더의 전체 경로를 입력합니다. 입력칸을 닫으면 기본 동작으로 돌아갑니다. |

흰색 여백이나 파란 아이콘을 잡아 창을 옮기세요. 압정을 누르면 다른 창 위에 고정할 수 있습니다.

> **항목을 선택하는 동안 RustDesk 창을 가리거나 다른 탭으로 바꾸지 마세요.** 파일 전송 창이 잠시 앞으로 나옵니다. 전송 요청 후 진행 상황, 충돌 확인과 취소는 RustDesk에서 관리합니다.

## 파일과 폴더를 한 번에

경로를 한 줄에 하나씩 붙여넣고 **받기**를 누르면 두 파일과 폴더 하나를 차례로 요청합니다.

```text
/home/demo/exports/cover.png
/home/demo/exports/cover-final.png
/home/demo/exports/review notes/
```

같은 경로는 한 번만 처리합니다. 받을 위치에 같은 이름이 있으면 전송 전에 멈춥니다. 서로 다른 폴더에 있는 동명 파일은 받을 위치를 바꿔 따로 전송하세요. 하위 폴더와 숨김 파일 처리에는 RustDesk 설정이 적용됩니다.

| 단축키 | 동작 |
| --- | --- |
| <kbd>Ctrl</kbd> + <kbd>V</kbd> | 경로 또는 탐색기에서 복사한 항목 붙여넣기 |
| <kbd>Ctrl</kbd> + <kbd>Enter</kbd> | 입력한 경로로 받기 |
| <kbd>Esc</kbd> | QuickDrop이 활성화된 상태에서 아직 요청하지 않은 항목 중지 |

## 언어 설정

처음에는 Windows 표시 언어를 사용합니다. 세션 이름을 눌러 **언어 / Language**에서 직접 바꿀 수도 있습니다. 한국어, 영어, 일본어, 중국어 간체·번체, 스페인어, 프랑스어, 독일어, 브라질 포르투갈어를 지원합니다.

![9개 언어로 표시한 QuickDrop 창](../assets/languages.png)

## 호환성과 개인정보

- QuickDrop은 [RustDesk 파일 전송 창](https://github.com/rustdesk/rustdesk/blob/1.5.5/flutter/lib/desktop/pages/file_manager_page.dart)의 폴더 경로, 전체 이름과 선택 표시를 확인해 전송을 요청합니다. 버전과 화면 구성에 따라 인식이 달라질 수 있습니다.
- 여러 기기의 표시 이름이 겹치지 않게 설정하세요. 별칭만 표시되거나 인증이 필요할 때는 RustDesk에서 해당 파일 전송 탭을 먼저 여세요.
- 전체 경로를 사용하세요. 드라이브 전체, 루트 폴더, 네트워크 공유 경로와 상대 경로는 지원하지 않습니다.
- 한국어 RustDesk 1.5.5에서 Linux 원격 파일을 Windows로 실제 다운로드했습니다. 여러 파일과 폴더는 양방향 선택까지 확인했습니다. 업로드와 폴더 전체 전송 완료는 추가 검증이 필요합니다.
- QuickDrop은 받기 폴더와 언어 설정을 `%LOCALAPPDATA%\QuickDrop`에 저장합니다. RustDesk 비밀번호를 읽거나 자체 전송 기록을 저장하지 않습니다.

## 직접 빌드하기

저장소 루트에서 PowerShell로 다음 명령을 실행하면 실행 파일을 만들고 경로와 언어 테스트를 진행합니다.

```powershell
.\build.ps1 -Test
```

배포 실행 파일은 코드 서명이 없습니다. 다운로드한 파일의 SHA-256 값을 [릴리스 페이지](https://github.com/request10hour/rustdesk-quickdrop/releases/latest)와 비교할 수 있습니다.

```powershell
Get-FileHash .\QuickDrop.exe -Algorithm SHA256
```

[문제 신고](https://github.com/request10hour/rustdesk-quickdrop/issues/new) 시 RustDesk 버전, 사용 언어와 화면 배율을 알려주세요. 캡처에서는 실제 기기 ID와 개인 파일 경로를 가려 주세요.
