![QuickDrop · RustDesk 파일 전송기](../assets/hero-ko.png)

<p align="center">
  <a href="https://request10hour.github.io/rustdesk-quickdrop/ko/"><strong>한국어 홈페이지</strong></a> &nbsp; · &nbsp;
  <a href="#다운로드">다운로드</a> &nbsp; · &nbsp;
  <a href="https://github.com/request10hour/rustdesk-quickdrop/releases/tag/v2.1.0">버전 정보</a> &nbsp; · &nbsp;
  <a href="../README.md">English &amp; other languages</a>
</p>

# QuickDrop · 경로로 주고받는 RustDesk 파일 전송기

**파일명까지 통째로 붙여넣고 받기를 누르세요.** 긴 파일명을 지우거나 잘린 목록에서 파일을 찾지 않아도 됩니다. 폴더와 여러 파일도 작은 창 하나에서 주고받을 수 있습니다.

QuickDrop은 설치된 RustDesk의 전송 기능을 사용하는 비공식 앱입니다. 모든 전송과 진행 상황 확인은 QuickDrop 안에서 이루어집니다. RustDesk 파일 전송 창을 열거나 마우스와 키보드를 대신 조작하지 않습니다.

## 다운로드

**QuickDrop 2.1.0** · QuickDrop을 실행할 컴퓨터의 운영체제와 CPU에 맞춰 고르세요. Windows에서 Ubuntu의 파일을 받는다면 Windows판만 있으면 됩니다. 원격 컴퓨터에는 RustDesk와 파일 전송 권한이 필요합니다.

| 운영체제 | x64 · AMD64 | ARM64 · AArch64 | RISC-V 64 |
| :--- | :--- | :--- | :--- |
| Windows | [EXE](https://github.com/request10hour/rustdesk-quickdrop/releases/download/v2.1.0/QuickDrop.exe) · [MSI](https://github.com/request10hour/rustdesk-quickdrop/releases/download/v2.1.0/QuickDrop-windows-x64.msi) | [EXE](https://github.com/request10hour/rustdesk-quickdrop/releases/download/v2.1.0/QuickDrop-arm64.exe) · [MSI](https://github.com/request10hour/rustdesk-quickdrop/releases/download/v2.1.0/QuickDrop-windows-arm64.msi) | — |
| Ubuntu / Debian | [DEB](https://github.com/request10hour/rustdesk-quickdrop/releases/download/v2.1.0/QuickDrop-linux-amd64.deb) | [DEB](https://github.com/request10hour/rustdesk-quickdrop/releases/download/v2.1.0/QuickDrop-linux-arm64.deb) | [DEB](https://github.com/request10hour/rustdesk-quickdrop/releases/download/v2.1.0/QuickDrop-linux-riscv64.deb) |
| Fedora / RPM | [RPM](https://github.com/request10hour/rustdesk-quickdrop/releases/download/v2.1.0/QuickDrop-linux-x86_64.rpm) | [RPM](https://github.com/request10hour/rustdesk-quickdrop/releases/download/v2.1.0/QuickDrop-linux-aarch64.rpm) | — |
| Arch Linux | [pkg.tar.zst](https://github.com/request10hour/rustdesk-quickdrop/releases/download/v2.1.0/QuickDrop-linux-x86_64.pkg.tar.zst) | — | — |
| Linux 압축판 | [tar.gz](https://github.com/request10hour/rustdesk-quickdrop/releases/download/v2.1.0/QuickDrop-linux.tar.gz) | [tar.gz](https://github.com/request10hour/rustdesk-quickdrop/releases/download/v2.1.0/QuickDrop-linux.tar.gz) | [tar.gz](https://github.com/request10hour/rustdesk-quickdrop/releases/download/v2.1.0/QuickDrop-linux.tar.gz) |
| macOS 실험판 | [Intel ZIP](https://github.com/request10hour/rustdesk-quickdrop/releases/download/v2.1.0/QuickDrop-macos.zip) | [Apple Silicon ZIP](https://github.com/request10hour/rustdesk-quickdrop/releases/download/v2.1.0/QuickDrop-macos.zip) | — |

> [!IMPORTANT]
> 내 컴퓨터에 맞는 공식 [RustDesk 1.5.5 설치판](https://github.com/rustdesk/rustdesk/releases/tag/1.5.5)이 필요합니다. 표시 버전이 같아도 코어의 SHA-256 값이 [확인된 빌드 목록](compatibility.md)과 다르면 연결하지 않습니다. 배포 파일에는 코드 서명이 없습니다. 내려받은 파일을 [SHA256SUMS.txt](https://github.com/request10hour/rustdesk-quickdrop/releases/download/v2.1.0/SHA256SUMS.txt)와 대조하세요.

- **Windows**에서는 설치 없이 EXE를 실행하거나 사용자 계정에 MSI로 설치할 수 있습니다. x64는 .NET Framework 4.8, ARM64는 4.8.1이 필요합니다.
- **Ubuntu·Linux**에서는 패키지 설치 후 앱 목록에서 **QuickDrop for RustDesk**를 실행합니다. 압축판은 풀고 `./QuickDrop/quickdrop`을 실행하세요. Python 3.9 이상과 Tk 8.6 이상이 필요합니다.
- **macOS 실험판**은 Intel과 Apple Silicon 공용 ZIP입니다. 응용 프로그램 폴더에 RustDesk를 설치하고 CPU에 맞는 [Tk 포함 Python](https://www.python.org/downloads/macos/)을 준비하세요. Mac에서는 실행 검증을 하지 못했고 서명 및 공증이 없어 macOS가 차단할 수 있습니다.

Ubuntu x64에서 DEB를 내려받은 폴더를 열어 다음 명령으로 설치 및 실행할 수 있습니다.

```sh
sudo apt install ./QuickDrop-linux-amd64.deb
quickdrop --doctor
quickdrop
```

## 처음 사용하기

1. RustDesk로 원격 기기에 연결하고 QuickDrop에서 해당 세션을 고릅니다. 숫자 ID 또는 `숫자 ID@호스트명`이 필요합니다. 예시 이미지의 ‘Studio PC’는 설명용 이름입니다.
2. Linux·macOS에서 세션이 보이지 않으면 세션 메뉴의 **기기 ID 입력**에서 숫자 ID를 입력하세요. Wayland 등에서는 창 제목을 읽지 못할 수 있습니다.
3. 파일명을 포함해 전체 경로를 붙여넣고 **받기** 또는 **보내기**를 누릅니다. QuickDrop은 파일 전송 전용 연결을 따로 엽니다. 원격 제어 중에도 비밀번호, 인증 코드 또는 상대방의 승인이 필요할 수 있습니다.

| 작업 | 사용 방법 |
| --- | --- |
| **↓ 받기** | 원격 경로 `/home/demo/exports/cover.png`를 붙여넣고 **받기**를 누릅니다. 처음 고른 저장 폴더를 다음 실행에도 기억합니다. |
| **받을 폴더 확인** | 폴더 버튼에는 마지막 폴더명만 보입니다. 마우스를 올리면 전체 경로를 확인할 수 있고, 누르면 다른 폴더를 고를 수 있습니다. |
| **↑ 보내기** | 내 PC의 경로 `C:\Work\cover.png`를 붙여넣거나 Windows 탐색기에서 파일 또는 폴더를 끌어 놓습니다. Linux와 macOS에서는 경로 입력칸을 우클릭해 고를 수도 있습니다. 처음 **보내기**를 누르면 원격 저장 폴더 입력칸이 나타납니다. `/home/demo/inbox`처럼 원격 기기에 있는 폴더의 전체 경로를 입력하고 **보내기**를 다시 누릅니다. |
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

macOS에서는 Ctrl 대신 ⌘를 사용합니다. 취소해도 이미 전송한 항목은 남습니다. 원격 기기에 일부만 전송된 파일이나 폴더가 남을 수 있으니 재시도 전에 확인하세요.

## 언어 설정

기본 설정은 시스템 언어를 따릅니다. 세션 메뉴의 **언어 / Language**에서 9개 언어 중 하나를 직접 선택할 수 있습니다.

![9개 언어로 표시한 QuickDrop 창](../assets/languages.png)

## 연결과 개인정보

QuickDrop은 RustDesk의 창 제목과 Windows의 탭 이름을 읽어 대상 기기를 확인합니다. RustDesk가 기억한 로그인 정보를 사용할 수 있지만 QuickDrop이 저장된 인증 정보를 직접 읽거나 비밀번호와 인증 코드를 저장하지는 않습니다. 내 컴퓨터에는 내려받을 폴더와 언어 선택을 저장합니다.

QuickDrop은 RustDesk를 포함하지 않습니다. RustDesk의 [내부 Flutter 인터페이스](https://github.com/rustdesk/rustdesk/blob/1.5.5/src/flutter_ffi.rs)는 빌드마다 달라질 수 있습니다. [호환 빌드, 시험 범위, 직접 빌드하는 방법](compatibility.md)을 참고하세요.

[문제 신고](https://github.com/request10hour/rustdesk-quickdrop/issues/new) 시 운영체제와 CPU, 두 프로그램의 버전, 전송 방향과 재현 방법을 알려 주세요. 예시와 캡처에서 기기 ID, 개인 경로와 인증 정보는 지워 주세요.
