# RDPForms

여러 대의 원격 데스크톱(RDP) 연결을 **한 창의 탭**으로 관리하는 Windows 데스크톱 프로그램입니다.
접속할 컴퓨터 목록을 XML 파일 하나에 그룹별로 정리해 두고, 트리에서 더블 클릭하면 바로 탭으로 연결됩니다.

- WinForms / .NET 9
- Windows 기본 원격 데스크톱 ActiveX 컨트롤(`mstscax.dll`) 사용

## 주요 기능

### 연결 목록과 탭

- **그룹 트리**: 왼쪽 트리에 접속 대상이 그룹별로 표시됩니다. 항목은 `이름(주소)` 형식입니다.
- **연결 관리**: 트리에서 연결을 우클릭하면 **Open**, **Edit**, **Delete**를 사용할 수 있습니다. 호스트가 URL인 연결에는 **Refresh Host**도 나옵니다. 편집과 삭제는 현재 목록 XML에 저장됩니다. 편집한 연결 설정은 다음 접속부터 적용됩니다.
- **원격 DPI 배율**: **보기 → 설정**에서 선택한 배율을 모든 새 RDP 연결에 적용합니다. **기본값**을 선택하면 연결할 때 RDPForms 창이 있는 모니터의 배율을 사용합니다.
- **탭으로 연결**: 항목을 더블 클릭하거나 선택하고 `Enter`를 누르면 오른쪽에 새 탭이 열리며 접속합니다. 이미 열린 항목은 새 탭을 만들지 않습니다.
- **그룹 전체 열기**: 그룹을 오른쪽 클릭 → `Open All`로 그 그룹의 모든 컴퓨터에 한 번에 접속합니다.
- **탭 메뉴**: 탭을 오른쪽 클릭하면 다음 메뉴가 나옵니다.
  - `Reopen`: 연결을 끊고 탭을 닫은 뒤 같은 자리에서 다시 엽니다. 그사이 바꾼 항목 설정이 반영됩니다.
  - `Close`: 연결을 끊고 탭을 닫습니다.
  - `Open as RDP`: 같은 서버를 Windows 기본 원격 데스크톱 클라이언트(`mstsc`)로 엽니다.
- **탭 순서 바꾸기**: 탭을 끌어다 놓아 순서를 바꿀 수 있습니다.
- **트리와 탭 연동**: 탭을 클릭하면 트리에서 해당 항목이 선택되고, 트리 항목을 클릭하면 해당 탭으로 이동합니다.
- **자동 정리**: 원격 쪽에서 연결이 끊기면 탭이 자동으로 닫힙니다.
- **창 제목**: 컴퓨터 이름, 현재 DPI 배율, 연결 수, 프로그램 버전을 보여 줍니다.

### 연결 옵션

항목마다 다음을 지정할 수 있습니다. 자세한 형식은 아래 [접속 목록 파일](#접속-목록-파일-rdplistxml)을 참고하세요.

- 포트 (기본값 3389)
- 사용자 이름과 비밀번호 (자동 로그인)
- 로컬 드라이브 공유: 전체 또는 일부 드라이브
- 프린터 공유
- 가상 채널 플러그인 DLL

모든 연결에 공통으로 다음이 적용됩니다.

- **CredSSP(NLA) 사용**: 일부 서버는 이 설정이 없으면 연결되지 않습니다.
- **Windows 키 조합 전달**: `Alt+Tab` 같은 Windows 키 조합이 원격 컴퓨터로 전달됩니다.

### 비밀번호 보관

비밀번호를 평문으로 저장하지 않습니다. 다음 두 방식 중 하나를 고릅니다.

1. **DPAPI 암호화**
   - 함께 들어 있는 `DPAPIEncrypt` 도구로 암호화한 값을 XML에 넣습니다.
   - 같은 PC의 같은 Windows 사용자만 복호화할 수 있습니다.
2. **Windows 자격 증명 관리자**
   - XML에는 `generic-credential`만 적습니다.
   - 실제 비밀번호는 Windows 자격 증명 관리자의 "일반 자격 증명"에서 가져옵니다.

### 기타

- **설정 (보기 → 설정)**: 접속 목록 파일의 위치를 바꿉니다.
  - 바꾸면 목록을 바로 다시 읽습니다.
  - 새 파일을 읽지 못하면 이전 설정을 그대로 유지합니다.
- **테마 (보기 → 테마)**: `Light`, `Dark`, `기본` 중에서 고릅니다. 바꾸면 바로 적용되고 다음 실행 때도 유지되며, 열려 있는 원격 연결은 끊기지 않습니다.
  - `기본`은 DeskInfo의 다크 테마 설정을 따릅니다. 창을 만들 때 `sysnet.DeskInfo.GetCurrentTheme` 메시지를 브로드캐스트해 DeskInfo에 묻고, DeskInfo가 보내는 `sysnet.DeskInfo.SetCurrentTheme`(설정이 바뀔 때마다 브로드캐스트됨)에 따라 전환합니다.
  - DeskInfo가 실행 중이 아니면 마지막으로 받은 DeskInfo 테마를 쓰고, 받은 적이 없으면 밝은 테마로 시작합니다.
- **탐색기에서 열기 (File → Open RDP List in Explorer)**: 접속 목록 파일이 있는 폴더를 엽니다.
- **RDP 목록 가져오기 (File → RDP 목록 가져오기)**: 다른 RDP 목록 파일(`rdpList.xml` 형식)을 골라 그 항목들을 지금 목록 끝에 추가합니다.
  - 이름이 이미 있는 항목은 `이름 (2)`, `이름 (3)`처럼 바꿔 추가합니다.
  - 비밀번호는 파일에 있는 그대로 옮깁니다. 다른 Windows 사용자나 PC에서 만든 목록의 비밀번호는 이 PC에서 읽을 수 없어서, 그런 항목은 가져온 뒤 알려 줍니다.
  - 필수 속성(`name`, `ip`, `user`, `password`, `group`)이 빠진 항목은 건너뜁니다.
- **최신 버전 업데이트 (도움말 → 최신 버전 업데이트)**: GitHub의 최신 릴리스를 확인해 새 버전이 있으면 내려받아 설치합니다.
  - zip으로 설치한 경우: 프로그램 폴더의 파일을 새 버전으로 바꾸고 다시 시작합니다. 폴더에 쓰기 권한이 없으면(예: `Program Files`) 릴리스 페이지에서 직접 받도록 안내합니다.
  - MSIX로 설치한 경우: 새 `.msix`를 받아 앱 설치 관리자로 업데이트합니다. 자체 서명 릴리스는 인증서 등록이 먼저 필요하며, 관리자 권한으로 등록할지 묻습니다.
- **정보 (도움말 → 정보)**: 버전, 컴퓨터 이름, 런타임 정보, 실행 파일 경로를 보여 줍니다. 경로를 클릭하면 실행 파일이 있는 폴더를 TinyExplorer(`texp`)로 열고, TinyExplorer가 없으면 Windows 탐색기로 엽니다.
- **DeskInfo 연동**: DeskInfo가 실행 중이면 이 프로세스를 DeskInfo의 Programs 목록에 올리고, 종료할 때 내립니다. DeskInfo가 테마 메시지(`sysnet.DeskInfo.SetCurrentTheme`)의 lParam으로 알려 준 창에 `WM_COPYDATA`(`CMD_ADD_PROGRAM`, `CMD_DEL_PROGRAM`)를 보냅니다. DeskInfo를 다시 시작한 경우에는 다음 테마 메시지를 받을 때 다시 등록합니다.
- **창 상태 기억**: 창 위치와 크기, 최대화 여부, 트리 너비를 기억합니다. 해상도나 모니터 구성이 바뀌어 창이 화면 밖에 있게 되면 화면 안으로 옮깁니다.
- **고해상도 지원 (PerMonitorV2)**: 배율이 다른 모니터로 창을 옮겨도 글꼴과 아이콘이 선명하게 다시 그려집니다.

## 설치

[Releases](../../releases) 페이지에서 둘 중 하나를 받습니다.

### zip (설치 없이 사용)

1. `RDPForms-<버전>.zip`을 원하는 폴더에 풉니다.
2. `RDPForms.exe`를 실행합니다.

`DPAPIEncrypt.exe`도 같은 폴더에 들어 있습니다.

### MSIX (설치형)

시작 메뉴에 등록되고, 설정 → 앱에서 제거할 수 있습니다. 설치하면 터미널에서 `DPAPIEncrypt` 명령으로 비밀번호 암호화 도구를 바로 실행할 수 있습니다.

릴리스에 `RDPForms-<버전>.cer` 파일이 함께 있다면 자체 서명 인증서로 서명된 패키지입니다. 처음 한 번은 이 인증서를 신뢰하도록 등록해야 설치됩니다.

1. 관리자 권한 PowerShell에서 실행합니다.

   ```powershell
   Import-Certificate -FilePath .\RDPForms-<버전>.cer -CertStoreLocation Cert:\LocalMachine\TrustedPeople
   ```

2. `RDPForms-<버전>.msix`를 더블 클릭해 설치합니다.

## 요구 사항

- Windows 10/11
- [.NET 9 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/9.0) (x64). .NET 9가 없으면 설치된 더 높은 버전(예: .NET 10)의 Desktop Runtime으로 실행됩니다.
  - 설치돼 있지 않으면 프로그램을 처음 실행할 때 Windows가 내려받기 안내 창을 띄웁니다.
- 빌드할 때: Visual Studio 2022 17.12 이상(.NET 데스크톱 개발 워크로드)과 .NET 9 SDK

1.0.17 이하(.NET Framework 4.8)에서 업데이트하면, 처음 실행할 때 이전 버전의 설정(접속 목록 파일 위치, 창 위치와 크기 등)을 가져옵니다. 이전 버전을 여러 폴더에 설치해 썼다면 가장 최근에 쓴 설치의 설정을 가져옵니다.

## 빌드

1. `RDPForms.sln`을 Visual Studio로 엽니다.
2. 빌드합니다. NuGet 패키지는 빌드할 때 자동으로 복원됩니다.

원격 데스크톱 컨트롤은 COM 참조(`MSTSCLib`, `AxMSTSCLib`)로 연결되고, 빌드할 때 시스템의 `mstscax.dll`에서 interop 어셈블리가 생성됩니다. COM 참조 때문에 `dotnet build`로는 빌드되지 않으며, Visual Studio의 MSBuild를 써야 합니다.

명령줄에서 빌드할 수도 있습니다(Visual Studio의 `msbuild.exe`).

```powershell
msbuild RDPForms.sln -restore -p:Configuration=Release
```

### 배포 패키지 만들기

`build/package.ps1`이 Release 빌드부터 zip과 MSIX 생성, 서명까지 한 번에 처리합니다. Windows SDK(`makeappx`, `signtool`)가 필요합니다.

```powershell
./build/package.ps1                  # artifacts/ 에 zip, msix, cer 생성 (자체 서명)
./build/package.ps1 -CertificatePath my.pfx -CertificatePassword ****
```

### GitHub 릴리스

`v`로 시작하는 태그를 push하면 GitHub Actions(`.github/workflows/release.yml`)가 위 스크립트로 패키지를 만들어 GitHub Release에 올립니다.

```powershell
git tag v1.0.9          # RDPForms.csproj의 <Version>과 같아야 합니다
git push origin v1.0.9
```

- 태그와 `<Version>`이 다르면 빌드가 실패합니다.
- Actions 탭에서 수동으로 실행하면 릴리스를 만들지 않고 빌드 결과만 워크플로 아티팩트로 올립니다.
- MSIX를 고정된 인증서로 서명하려면 저장소 Secrets에 다음 두 값을 등록합니다. 등록하지 않으면 실행할 때마다 새 자체 서명 인증서로 서명하므로, 사용자가 릴리스마다 인증서를 다시 등록해야 합니다.
  - `MSIX_CERTIFICATE`: `.pfx` 파일을 Base64로 인코딩한 값
  - `MSIX_CERTIFICATE_PASSWORD`: `.pfx` 비밀번호

## 접속 목록 파일 (`rdpList.xml`)

### 파일 위치

| 설정 값 (`보기 → 설정`) | 실제로 읽는 파일 |
|---|---|
| 비어 있음 (기본) | `%USERPROFILE%\RDPForms\<컴퓨터이름>.rdpList.xml` |
| 상대 경로 (예: `work\list.xml`) | `%USERPROFILE%\RDPForms\work\<컴퓨터이름>.list.xml` |
| 절대 경로 (예: `D:\Sync\rdpList.xml`) | `D:\Sync\<컴퓨터이름>.rdpList.xml` |

- 경로에 `%OneDrive%` 같은 환경 변수를 쓸 수 있습니다.
- 파일 이름 앞에 항상 **컴퓨터 이름**이 붙습니다. 그래서 클라우드 동기화 폴더 하나를 여러 PC에서 같이 써도 PC마다 다른 목록을 둘 수 있습니다. DPAPI로 암호화한 비밀번호는 그 PC에서만 풀리므로 PC마다 목록을 나누는 것이 자연스럽습니다.
- 파일이 없으면 처음 실행할 때 빈 목록 파일을 만듭니다.

### 형식

```xml
<?xml version="1.0" encoding="utf-8" ?>
<rdp defaultSharedDrive="D:">
    <item group="개발" name="dev-server" ip="192.168.0.10" user="DOMAIN\me" password="AQAAANCMnd8B..." />
    <item group="개발" name="build-pc" ip="build.example.local" port="3390" user="me" password="generic-credential" />
    <item group="테스트" name="testpc" ip="192.168.0.20" user="testpc\tester" password="" drive="true" printer="true" />
</rdp>
```

`<rdp>` 요소의 속성:

| 속성 | 설명 |
|---|---|
| `defaultSharedDrive` | (선택) `drive` 속성이 없는 항목에서 공유할 로컬 드라이브. 이름이 이 값으로 시작하는 드라이브가 공유됩니다 (예: `D:`). |

`<item>` 요소의 속성:

| 속성 | 필수 | 설명 |
|---|---|---|
| `group` | ✔ | 트리에 표시할 그룹 이름 |
| `name` | ✔ | 항목 이름. 탭 제목이 되며, `generic-credential`을 쓸 때 자격 증명 이름으로도 쓰입니다. 목록 안에서 중복되지 않게 정하세요. |
| `ip` | ✔ | 서버 주소: IP, 호스트 이름, 또는 주소를 응답하는 `http(s)` URL. URL이면 아래 [URL로 호스트 지정](#url로-호스트-지정) 참고 |
| `user` | ✔ | 사용자 이름 (예: `DOMAIN\user`, `PC이름\user`) |
| `password` | ✔ | 아래 [비밀번호 설정](#비밀번호-설정) 참고. 비워 두면 접속할 때 직접 입력합니다. |
| `port` | | 포트 번호. 기본값 `3389` |
| `drive` | | `true`면 모든 로컬 드라이브를 공유하고, `false`면 공유하지 않습니다. 이 속성이 있으면 `defaultSharedDrive`는 무시됩니다. |
| `sharedDrives` | | 모든 드라이브를 공유하지 않을 때 공유할 드라이브 문자 목록. `;`로 구분합니다 (예: `C;E`, 예전 형식 `C:;E:`도 읽음). 편집 창에서는 이 PC의 드라이브를 체크박스로 고릅니다. |
| `printer` | | `true`면 로컬 프린터를 공유합니다. |
| `plugins` | | 원격 데스크톱 가상 채널 플러그인 DLL 목록 (`PluginDlls` 값) |

### URL로 호스트 지정

IP가 자주 바뀌는 컴퓨터는 `ip`에 현재 주소를 알려 주는 `http://` 또는 `https://` URL을 넣을 수 있습니다.

```xml
<item group="집" name="kevin10" ip="https://example.com/kevin10/ip" user="me" password="generic-credential" />
```

- **요청 시점**: 목록을 불러오면 URL에 백그라운드로 요청을 보냅니다. 응답 본문의 첫 줄(앞뒤 공백 제외)을 접속할 주소로 사용하며, IP나 호스트 이름이어야 합니다.
- **트리 표시**: 받은 주소가 트리에 `kevin10/10.0.0.5`처럼 표시됩니다. 고정 주소 항목의 `이름(주소)` 형식과 구분하기 위해 `/`를 씁니다.
  - 요청 중에는 `kevin10/확인 중...`, 실패하면 `kevin10/확인 실패`로 표시됩니다.
  - 항목에 마우스를 올리면 툴팁에 현재 항목 텍스트와 URL, 실패했을 때는 오류 내용이 함께 나옵니다.
- **재사용**: 받은 주소는 이후 연결에 계속 사용합니다.
  - 아직 응답이 오지 않았으면 응답을 기다렸다가 연결합니다.
  - 실패했던 URL은 연결할 때 한 번 더 요청합니다.
- **다시 요청**: 항목을 우클릭 → `Refresh Host`로 그 URL에 바로 다시 요청합니다. 실패하면 오류를 알려 줍니다. 이미 열려 있는 연결은 그대로이고, 새 주소는 다음 접속부터 쓰입니다.
  - `보기 → 설정`에서 목록을 다시 불러와도 모든 URL에 새로 요청합니다.

## 비밀번호 설정

### 방법 1: DPAPI로 암호화

1. `DPAPIEncrypt.exe`를 **인수 없이** 실행합니다.
2. 비밀번호를 입력합니다. 화면에는 표시되지 않습니다.
3. 암호화된 문자열(Base64)이 클립보드에 복사됩니다. 이 값을 `password` 속성에 붙여 넣습니다.

주의할 점:

- 암호화는 Windows의 DPAPI(현재 사용자 범위)로 합니다. 그래서 **암호화한 PC의 같은 Windows 계정**에서만 풀 수 있습니다. 다른 PC로 목록을 옮기면 비밀번호를 다시 만들어야 합니다.
- 인수를 붙여 실행하면 컴퓨터 범위(LocalMachine)로 암호화되는데, RDPForms는 이 값을 풀지 못합니다.
- 복호화에 실패하면 비밀번호 없이 연결을 시도합니다.

### 방법 2: Windows 자격 증명 관리자

1. `password` 속성에 `generic-credential`이라고 적습니다.
2. 항목의 `name`과 같은 이름으로 일반 자격 증명을 만듭니다. 다음 명령을 실행하면 비밀번호를 묻습니다.

   ```powershell
   cmdkey /generic:dev-server /user:DOMAIN\me /pass
   ```

   `제어판 → 자격 증명 관리자 → Windows 자격 증명 → 일반 자격 증명 추가`에서 만들어도 됩니다. 이때 "인터넷 또는 네트워크 주소"에 항목 이름을 넣습니다.

비밀번호가 XML 파일에 전혀 남지 않으므로, 목록 파일을 동기화하거나 백업할 때 더 안전합니다.

## 프로젝트 구성

```
RDPForms.sln
├─ RDPForms/                 메인 프로그램 (WinForms)
│  ├─ MainForm.cs            메인 창: 탭, 연결, 메뉴
│  ├─ XmlStroage.cs          접속 목록 파일 경로 계산과 읽기
│  ├─ SettingsPartial.cs     창 위치·크기 저장과 복원
│  ├─ Entity/RdpItem.cs      접속 항목 모델과 비밀번호 복호화
│  ├─ UI/RdpTreeView.cs      그룹 트리 (DPI별 아이콘, 키보드·마우스 처리)
│  ├─ UI/SettingsForm.cs     설정 창
│  ├─ UI/AboutForm.cs        정보 창
│  └─ rdpList.xml            접속 목록 예시
├─ DPAPIEncrypt/             비밀번호 암호화 도구 (콘솔)
├─ packaging/                MSIX 매니페스트 템플릿과 로고
├─ build/package.ps1         Release 빌드, zip·MSIX 생성과 서명
└─ .github/workflows/        태그 push 시 GitHub Release를 만드는 워크플로
```
