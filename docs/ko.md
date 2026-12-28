![QuickDrop · RustDesk 파일 전송기](../assets/hero-ko.png)

<p align="center">
  <a href="https://github.com/request10hour/rustdesk-quickdrop/releases/latest/download/QuickDrop.exe"><strong>↓ QuickDrop.exe 다운로드</strong></a> &nbsp; · &nbsp;
  <a href="https://github.com/request10hour/rustdesk-quickdrop/releases/latest">버전 정보와 SHA-256</a> &nbsp; · &nbsp;
  <a href="../README.md">English &amp; other languages</a>
</p>

**파일명까지 통째로 붙여넣으세요.** QuickDrop 2.0.0은 RustDesk로 연결한 기기와 파일을 주고받는 작은 Windows 앱입니다. RustDesk 파일 전송 창을 열 필요 없이 QuickDrop에서 바로 전송하고 진행 상황도 확인할 수 있습니다. 마우스나 키보드 매크로를 사용하지 않습니다.

> **실행 환경** · Windows x64, .NET Framework 4.8, 설치형 **RustDesk 1.5.5+73 Windows x64**가 필요합니다. 표시 버전이 같아도 [지원하는 DLL](../README.md#compatibility-and-privacy)과 SHA-256 값이 다르면 실행할 수 없습니다.

## 처음 사용하기

1. RustDesk로 원격 기기에 연결합니다. 창이나 탭에 숫자 ID 또는 `숫자 ID@호스트명`이 표시돼야 합니다. 별칭은 지원하지 않습니다. 이미지의 ‘Studio PC’는 예시입니다.
2. 내 PC에서 **QuickDrop.exe**를 실행하고 상단 세션 메뉴에서 기기를 고릅니다. 원격 기기에 따로 설치할 프로그램은 없습니다.
3. 아래 방법으로 **받기** 또는 **보내기**를 누릅니다. QuickDrop은 파일 전송 전용 연결을 따로 엽니다. 원격 제어 중에도 비밀번호, 인증 코드 또는 상대방의 승인이 필요할 수 있습니다.

| 작업 | 사용 방법 |
| --- | --- |
| **↓ 받기** | 원격 경로 `/home/demo/exports/cover.png`를 붙여넣고 **받기**를 누릅니다. 처음 고른 저장 폴더를 다음 실행에도 기억합니다. |
| **받을 폴더 확인** | 폴더 버튼에는 마지막 폴더명만 보입니다. 마우스를 올리면 전체 경로를 확인할 수 있고, 누르면 다른 폴더를 고를 수 있습니다. |
| **↑ 보내기** | 내 PC의 경로 `C:\Work\cover.png`를 붙여넣거나 탐색기에서 파일이나 폴더를 끌어 놓습니다. 처음 **보내기**를 누르면 원격 저장 폴더 입력칸이 나타납니다. `/home/demo/inbox`처럼 원격 기기에 있는 폴더의 전체 경로를 입력하고 **보내기**를 다시 누릅니다. |
| **보낼 폴더 변경** | **보내기**를 우클릭합니다. 원격 저장 폴더는 QuickDrop을 종료할 때까지만 기기별로 기억합니다. |

흰색 여백을 잡아 창을 옮기세요. 압정을 누르면 다른 창 위에 고정할 수 있습니다.

## 파일과 폴더를 한 번에

**한 줄에 경로 하나씩** 붙여넣으세요. 다음 세 줄을 붙여넣고 **받기**를 누르면 파일 두 개와 폴더 하나를 받습니다.

```text
/home/demo/exports/cover.png
/home/demo/exports/cover-final.png
/home/demo/exports/review notes/
```

- 폴더 안의 하위 폴더, 숨김 항목과 빈 폴더도 전송합니다. 보내기 전에 내용을 확인하세요.
- 중복 경로는 한 번만 처리합니다. 기존 파일을 덮어쓰거나 폴더를 합치지 않습니다. 이름이 겹치면 저장 위치를 바꿔 따로 전송하세요.
- 드라이브 문자나 `/`로 시작하는 전체 경로를 사용하세요. 링크, Windows에서 쓸 수 없는 이름, 네트워크 공유 경로와 루트 폴더 전체 전송은 지원하지 않습니다.

| 단축키 | 동작 |
| --- | --- |
| <kbd>Ctrl</kbd> + <kbd>V</kbd> | 경로나 탐색기에서 복사한 항목 붙여넣기 |
| <kbd>Ctrl</kbd> + <kbd>Enter</kbd> | 경로 입력칸에서 받기 |
| <kbd>Esc</kbd> | QuickDrop이 활성화된 상태에서 진행 중인 전송과 대기 중인 전송 취소 |

취소해도 이미 전송한 항목은 남습니다. 원격 기기에 일부만 전송된 파일이나 폴더가 남을 수 있으니 재시도 전에 확인하세요.

## 언어 설정

처음에는 Windows 표시 언어를 따릅니다. 세션 메뉴의 **언어 / Language**에서 9개 언어 중 하나를 직접 선택할 수 있습니다.

![9개 언어로 표시한 QuickDrop 창](../assets/languages.png)

## 연결과 개인정보

QuickDrop은 대상 기기를 식별하기 위해 실행 중인 RustDesk의 창과 탭 이름을 읽습니다. RustDesk 화면을 조작하지 않습니다. 전송하려면 상대 기기에서 파일 전송을 허용해야 합니다.

RustDesk 코어가 기존에 기억한 로그인 정보를 사용할 수 있습니다. QuickDrop은 저장된 인증 정보를 직접 읽거나 비밀번호와 인증 코드를 저장하지 않습니다. 받을 폴더와 언어 설정은 `%LOCALAPPDATA%\QuickDrop`에 저장합니다.

QuickDrop은 비공식 프로젝트입니다. RustDesk를 포함하지 않으며 설치된 `librustdesk.dll`을 사용합니다. RustDesk의 [내부 Flutter 인터페이스](https://github.com/rustdesk/rustdesk/blob/1.5.5/src/flutter_ffi.rs)는 빌드마다 달라질 수 있어, 확인된 DLL의 SHA-256 값과 일치할 때만 불러옵니다.

## 직접 빌드하기

저장소 루트에서 PowerShell로 다음 명령을 실행하면 실행 파일을 만들고 테스트를 진행합니다.

```powershell
.\build.ps1 -Test
```

배포 실행 파일에는 코드 서명이 없습니다. 아래 명령으로 다운로드한 파일의 SHA-256 값을 확인하고 [릴리스 페이지](https://github.com/request10hour/rustdesk-quickdrop/releases/latest)와 비교할 수 있습니다.

```powershell
Get-FileHash .\QuickDrop.exe -Algorithm SHA256
```

[문제 신고](https://github.com/request10hour/rustdesk-quickdrop/issues/new) 시 두 프로그램의 버전, 전송 방향과 재현 방법을 알려 주세요. 예시와 캡처에서는 실제 기기 ID, 개인 경로와 인증 정보를 가려 주세요.
