# Deadline:4초 (Deadline 4 Sec)

**적 처치와 아슬아슬한 회피로 생존 시간을 다시 4초로 채우며, 이동 자체를 공격으로 연결하는 3D 액션 러너.**

<img src="Assets/Trailer/Art/PromoPanel_Reference.png" alt="Deadline:4초 전시 포스터" width="420">

- 장르: 싱글 플레이 3D 액션 러너, 무한 진행, 스코어 어택
- 엔진: Unity 6000.3.7f1 (URP 17.3.0), C#
- 플랫폼: Windows (세로 9:16 화면). Android 빌드도 가능
- 개발: 1인 개발, 2026년 2학기
- 전시: 2026-12-03, 신어관 605호

## 1. 실행 방법

### Windows (제출 빌드)

1. 릴리스의 `Deadline4Sec_v1.0_Windows.zip`을 받아 원하는 폴더에 압축을 푼다.
2. 압축을 푼 폴더 안의 `Deadline4Sec.exe`를 실행한다. 설치는 필요 없다.
3. "Windows의 PC 보호" 창이 뜨면 **추가 정보 → 실행**을 누른다. 서명하지 않은 실행 파일이라 뜨는 경고다.

- 요구 사양: Windows 10/11 64비트, DirectX 11을 지원하는 그래픽 카드
- 화면: 모니터 높이에 맞춘 세로 9:16 전체화면으로 뜨고, 양옆은 검은 여백이다.
- 창 모드로 실행하려면 바로 가기의 대상 끝에 `-windowed`를 붙인다.
- 종료: `Alt + F4`
- 저장: 최고 기록·재화·설정은 이 PC에만 저장된다(PlayerPrefs).

### Android (선택)

`Builds/Android/Deadline4Sec-Development.apk`를 폰에 옮겨 설치한다. 개발 빌드라 화면 구석에 "Development Build" 표시가 나온다. 출처를 알 수 없는 앱 설치를 허용해야 한다. Android 7.1(API 25) 이상.

### 프로젝트 열기

Unity Hub에서 Unity **6000.3.7f1**로 이 저장소 폴더를 연다. 시작 씬은 `Assets/Scenes/Loading.unity`, 게임 씬은 `Assets/Scenes/EndlessRun.unity`다. 메뉴 `Deadline 4 Sec > Build Windows`로 `Builds/Windows/`에 빌드한다.

## 2. 조작법

| 행동 | 키보드 | 마우스 / 터치 |
| --- | --- | --- |
| 왼쪽·오른쪽 레인 이동 (옆 레인 적은 이동하며 공격) | `A` `D` 또는 `←` `→` | 좌·우로 드래그(스와이프) |
| 점프 / 공중에서 호밍 공격 | `W`, `↑`, `Space` | 위로 드래그 |
| 슬라이드 / 공중에서 빠른 낙하·그라운드 슬램 | `S` 또는 `↓` | 아래로 드래그 |
| 다시 하기(결과 화면) | `R` | RETRY 버튼 |

- 적의 머리를 밟으면 **스톰프**로 처치하고 다시 튀어 오른다.
- 충분히 높은 곳에서 아래로 내리찍으면 착지할 때 주변 적을 함께 처치한다(**그라운드 슬램**).
- 벽 달리기 구간에서는 열린 벽 쪽으로 스와이프해 벽에 붙는다.
- 처음 시작하면 튜토리얼이 조작을 하나씩 알려 준다.

## 3. 게임 목표

- 캐릭터는 자동으로 앞으로 달린다. 화면 위의 **생존 타이머는 4초**에서 줄어든다.
- **적을 처치**하거나 장애물을 **아슬아슬하게 피하면(Near Miss)** 타이머가 다시 4.00초로 찬다.
- 타이머가 0이 되거나, 적·장애물에 부딪히거나, 코스 밖으로 떨어지면 끝난다.
- 엔딩이 없는 무한 러너라서, **이전 최고 점수를 넘는 것**이 목표다. 연속 처치로 콤보를 쌓으면 점수가 커진다.
- 모드: **Deadline**(4초 타이머) / **Classic**(타이머 없이 충돌·낙하만). 최고 기록은 모드별로 따로 저장한다.
- 달리며 모은 Soul로 파워업 강화, 무기 스킨, 소모 아이템을 산다. 업적과 일일 퀘스트가 있다.

## 4. AI 소개

이 게임의 AI는 **게임 흐름을 관리하는 FSM**과 **코스를 만드는 PCG(절차적 생성)**, 그리고 PCG가 실제로 통과 가능한지 검사하는 **자동 플레이 봇**이다.

### 4-1. FSM: 게임 흐름 상태 기계

[GameFlowManager.cs](Assets/Script/GameFlowManager.cs)의 `GameState` 12개 상태로 화면과 입력을 관리한다.

```
Title ─▶ Ready ─▶ Playing ─▶ Dying ─┬─▶ RevivePrompt ─▶ Playing (부활)
  │                                 └─▶ GameOver ─▶ Result ─┬─▶ Ready (다시 하기)
  │                                                         ├─▶ GiftBoxes (보상 상자)
  │                                                         └─▶ Title
  ├─▶ Tutorial (첫 실행)
  └─▶ Settings / Upgrades / Skins (메뉴 화면)
```

- 상태마다 받을 수 있는 입력을 제한해, 사망 연출 중 재시도나 결과 화면에서의 중복 입력을 막는다.
- 전시 모드에서는 결과 → 닉네임 등록 → 랭킹까지 다른 입력을 잠그는 상태(`ExhibitionResultLocked`)를 더했다.

### 4-2. PCG: 코스 절차적 생성

코스는 미리 만든 **패턴 조각 39개**([Assets/Prefab/Pattern/](Assets/Prefab/Pattern))를 이어 붙여 만든다. 다음 패턴은 [PatternSpawner.cs](Assets/Script/PatternSpawner.cs)가 아래 규칙으로 후보를 거른 뒤 고른다.

| 규칙 | 내용 |
| --- | --- |
| 연결 | 앞 패턴의 출구(지상·공중·상층)와 다음 패턴의 입구가 이어져야 한다 |
| 공정성 | 타이머를 채울 기회(적·니어 미스) 사이 간격이 현재 속도에서 **3.5초**를 넘지 않아야 한다 |
| 가독성 | 슬라이드 장애물 뒤 같은 레인의 다음 위협은 14m 이상 떨어져야 한다 |
| 다양성 | 직전 3개 패턴 제외, 같은 종류(전투·장애물·기차 등) 3연속 금지 |
| 해금 | 20초 전에는 Easy만, 45초 전에는 Hard 없음 |

- **지역(Area/Biome)**: [AreaDirector](Assets/Script/AreaDirector.cs)가 Soul Railway → Broken Cathedral → Clockwork Abyss를 돈다. 지역마다 패턴 묶음, 특수 구간(성당은 벽 달리기, 심연은 상층 코스), 장애물 모양이 다르고 터널로 넘어간다.
- **강도 곡선(Pacing)**: [PacingDirector.cs](Assets/Script/PacingDirector.cs)가 BuildUp(1→4), Recovery(3→1), Spike(2→5→2) 같은 강도 블록을 이어 "다음 패턴은 강도 몇"을 정한다. 난이도가 계속 오르기만 하지 않고 긴장과 휴식이 번갈아 온다.
- **초반 학습 구간(Beginner Phase)**: 매 판 첫 30초는 한 번에 하나씩 배우도록 강도 2~3 이하, 단순한 패턴만 나오고 타이머 회복 기회 간격을 2.75초로 좁힌다.
- **시드**: 모든 무작위 선택은 시드 기반이라 같은 시드로 같은 코스를 다시 만들 수 있다.

### 4-3. 자동 플레이 봇 (QA)

[CourseReplayAcceptanceTests](Assets/AcceptanceTests/CourseReplayAcceptanceTests.cs)의 리플레이 봇이 고정 시드 코스를 30/60 FPS로 최대 3분 동안 실제 입력으로 달린다. 모든 패턴이 통과 가능한지, 타이머 회복 간격이 규칙을 지키는지 확인한다. 이 봇으로 통과할 수 없는 패턴(Train Wagon 등)을 찾아 고치거나 뺐다.

## 5. 팀원 역할

1인 개발이다.

| 이름 | 역할 |
| --- | --- |
| yusun1115 | 기획, C# 프로그래밍(FSM·PCG·UI), 씬 구성, 2D 리터칭, 3D 모델 최적화, 사운드 선택, QA, 문서, 전시 운영 |

## 6. 전시·영상

- 전시: 2026-12-03, 신어관 605호
- 시연 영상(빌드 실행 화면): [Google Drive](https://drive.google.com/file/d/1eHxXn2DOymbm9oVVO_ftzSsyUgpFlNV1/view)
- 홍보 트레일러: [Google Drive](https://drive.google.com/file/d/1l_vRX6kj-RTyj-O8MnacRc8QmIXRSBb-/view)

## 7. 생성형 AI 사용 표기

모든 결과물은 개발자가 직접 검토·수정해서 채택했다. 파일별 출처와 라이선스는 [에셋 등록부](docs/design/asset-register.md)에 있다.

| 도구 | 사용한 곳 |
| --- | --- |
| ChatGPT | 기획 규칙·범위 정리와 기획서 초안. UI·컨셉 이미지와 UI 에셋 원안(아래). 메인 아트(포스터·트레일러) 생성 후 직접 리터칭 |
| Codex | 1~6주차(~2026-10-12) C# 코드 작성·오류 분석 보조, 문서 초안, imagegen으로 UI 시안 |
| OpenRouter (이미지 생성 모델) | 메뉴 아이콘 4개 생성(`Assets/Art/2D/Generated/UI/AI/`). 지금 게임에 쓰는 것은 설정 아이콘 `ai_icon_settings.png` 1개다. 뒤로 가기·업그레이드 아이콘은 직접 그린 `icon_back.png`, `icon_upgrade.png`로 바꿨고, 스킨 아이콘은 `ai_icon_skin.png` 파일에 직접 그린 그림을 덮어써서 파일 이름만 남았다 |
| Claude Code (Unity MCP) | 7주차(2026-10-13~)부터 C# 코드 작성·수정과 Unity 에디터 작업 보조(2026-10-31 이후 커밋은 메시지에 `Co-Authored-By: Claude`로 표기), 트레일러 제작 도구, 제출 문서(이 README, 달성도 보고서) 초안 |
| Tripo | 3D 모델 생성(`Assets/Art/3DModel/`). 폴리곤을 줄이고 재질·크기를 직접 조정 |
| Suno | 배경 음악 2곡(`Assets/Sound/BGM/BGM_MainScreen.mp3`, `BGM_InGame.mp3`) |

UI 에셋(재화·파워업·랭킹·업적·업그레이드 아이콘, 로딩 바, 일일 퀘스트·재화 상점 화면)은 AI(ChatGPT·Codex) 생성 결과물을 직접 리터칭하거나 처음부터 직접 그렸다.

효과음은 Unity Asset Store의 FREE Casual Game SFX Pack, 폰트는 GFC Red Spirit·HiKR 하이커체 등 외부 에셋이다(생성형 AI 아님).

## 8. 문서

- [중간 기획서](docs/design/game-design.md)
- [기획 대비 달성도 보고서](docs/achievement-report.md)
- [포스트모템](docs/postmortem.md)
- [에셋 등록부](docs/design/asset-register.md), [AI 오류 기록](docs/design/ai-error-log.md)
