# Deadline:4초 기획 대비 달성도 보고서

> 비교 기준: 중간 기획서 [game-design.md](design/game-design.md) (기준일 2026-10-26, 기준 리비전 `c393916`)
> 최종 빌드: Windows x64 `2bd76ad` (2026-12-18), Android 개발 빌드 `9c9d78b` (2026-12-19) · 모두 일반 모드
> 개발 형태: 1인 개발 · 저장소: https://github.com/yusun1115/Deadline-4Sec

## 달성도 표기

| 표기 | 뜻 |
| --- | --- |
| 달성 | 기획서에 적은 내용대로 구현하고 근거가 남아 있다 |
| 초과 달성 | 기획 범위보다 더 많이 구현했다 |
| 부분 달성 | 일부만 구현했거나 검증 기록이 부족하다 |
| 변경 | 다른 방법으로 바꿔 구현했다. 변경 사유를 적는다 |
| 미달성 | 하지 못했다. 이유와 근거를 적는다 |
| 제외 유지 | 기획서에서 제외한 항목이고 그대로 제외했다 |

근거 칸의 커밋은 GitHub 저장소의 커밋 ID이고, 테스트는 `Assets/AcceptanceTests/`의 Unity Test Framework 테스트 클래스다. 설계 메모의 날짜별 기록은 [POLISH_NOTES.md](../POLISH_NOTES.md)에 있다.

## 요약

기획서의 핵심 게임 규칙(4초 회복, 이동이 곧 공격, 니어 미스)과 MVP의 게임 내용은 모두 구현했다. 가장 큰 변경은 세 가지다.

1. **목표 플랫폼: Android 세로 화면 → Windows 세로 9:16 빌드.** 2026-12-03 신어관 605호 전시회가 PC에서 열려 전시용 Windows 빌드를 주 플랫폼으로 삼았다. 터치 스와이프 입력은 코드에 그대로 남아 있고, 최종 Android 빌드도 폰에서 실행을 확인했다(3장).
2. **온라인 순위: Google Play 리더보드 → 로컬 전시 랭킹.** 기획서에서 이미 출시 범위에서 제외했고, 전시 관람객이 순위를 볼 수 있도록 오프라인 랭킹을 새로 만들었다.
3. **난이도 체계: 경과 시간에 따른 등급 상승 → 지역(Area)·강도 곡선(Pacing)·초반 학습 구간(Beginner Phase).** 배경에 변화가 없다는 교수님 피드백, 난이도가 한 방향으로만 오르는 문제, 전시회에서 초반 이탈이 많았던 문제에 대응해 PCG 구조를 바꿨다.

못 한 항목은 Git 브랜치·PR 운영과 AI 오류 기록의 지속 작성이다. 각각의 이유는 아래 표에 적었다.

## 1. 컨셉과 플랫폼

| 기획서 항목 | 달성도 | 변경 사유 | 근거 |
| --- | --- | --- | --- |
| 3D 액션 러너, 무한 진행, 스코어 어택 | 달성 | | `RunManager.cs`, `PatternSpawner.cs` |
| 목표 플랫폼 Android 세로 화면 | 변경 | 전시회 PC에서 시연하게 되어 Windows 빌드로 전환했다. 가로로 긴 모니터(3440x1440)에서도 세로 레이아웃이 깨지지 않도록 화면 높이에 맞춘 9:16 레터박스 전체화면을 쓴다. Direct3D 12에서 이 화면이 어둡게 나와 Direct3D 11로 고정했다. 전시회: 2026-12-03, 신어관 605호 | [#1](https://github.com/yusun1115/Deadline-4Sec/issues/1), `f93c259`, `1c28d36`, `ee6ff84`, `2bd76ad`, `PortraitWindow.cs`, `Assets/Editor/WindowsBuild.cs`, `PlaytestTuningAcceptanceTests` |
| PC 키보드는 개발·검증용 입력 | 변경 | Windows가 주 플랫폼이 되어 키보드가 실제 조작 수단이 됐다. 튜토리얼에 키 안내를 함께 표시한다 | `35eae41`(튜토리얼 조작 표기), `MobileSwipeInput.cs` |
| 후드 사신과 낫, 시계탑, 검정·보라·분홍 고딕 판타지 | 초과 달성 | 시각 테마 1종 목표에서 지역 3종(Soul Railway, Broken Cathedral, Clockwork Abyss)으로 늘었다 | `0a3eacc`, `58b2295`, `87c873a`, `VisualUpgradeAcceptanceTests` |
| 차별점: 4초 생존 타이머 회복 규칙 | 달성 | | `GameTimer.cs`, `3cca35f` |

## 2. 핵심 게임플레이 규칙

| 기획서 항목 | 달성도 | 변경 사유 | 근거 |
| --- | --- | --- | --- |
| 좌우 스와이프: 3레인 이동과 레인 공격 | 달성 | 12/1 플레이 테스트 피드백을 반영해 지상 적의 측면 공격 시작을 0.75m 늦췄다 | `3cca35f`, `1c28d36`, `RuntimeAcceptanceTests` |
| 위 스와이프: 점프, 공중에서는 호밍 공격 | 달성 | | `3cca35f`, `PlayerController.cs` |
| 아래 스와이프: 슬라이드, 공중에서는 빠른 낙하·그라운드 슬램 | 달성 | 게임 안의 빠른 낙하는 유지했다. 튜토리얼에서는 빠른 낙하 단계를 뺐다(아래 6장) | `0865ca2`, `3b0b1e5` |
| 적 머리 윗면 접촉 시 스톰프와 바운스 | 달성 | 고프레임 빌드에서 튜토리얼 스톰프 단계가 실패하던 문제를 고쳤다 | `ea8ac04`, `TutorialAcceptanceTests` |
| 처치·니어 미스 시 타이머를 4.00초로 초기화 | 달성 | 니어 미스 판정을 개편했고, 슬라이드 장애물 직전 슬라이드에서 니어 미스가 안 나던 문제를 고쳤다 | `3b0b1e5`, `45d35f5`, `SlideNearMissAcceptanceTests` |
| 실패 조건: 시간 만료, 적·장애물 충돌, 코스 낙하 | 달성 | | `c393916`(낙하 판정), `FallDeathTrigger.cs` |
| 아이템: 시간 정지, 최대 시간 확장 | 달성 | | `966bbe2`, `PowerUpBalance.cs` |
| 벽 달리기 중 타이머 정지 | 달성 | 부활 직후 무적 시간에도 같은 방식으로 타이머를 멈추게 확장했다 | `c393916`, `35eae41`, `WallRunAcceptanceTests` |
| Classic 모드(타이머 없음)와 모드별 최고 기록 | 달성 | | `fe580c4`, `GameMode.cs`, `ModeSelectUI.cs` |
| 목표: 최고 점수 갱신 | 달성 | 점수는 낮고 거리만 기록일 때도 NEW BEST가 뜨던 문제를 고쳐, NEW BEST는 점수 기준으로만 표시한다 | `b521833`, `ExhibitionResultFlowAcceptanceTests` |

## 3. 기말 MVP (반드시 완성)

| 기획서 항목 | 달성도 | 변경 사유 | 근거 |
| --- | --- | --- | --- |
| Android에서 시작·튜토리얼·Deadline 런·결과·재시도를 끊김 없이 실행 | 변경 | 같은 흐름을 Windows 빌드에서 완성했다(1장 플랫폼 변경 참고). 빌드에서만 첫 판 적 처치 때 예외가 나 튜토리얼이 막히던 문제를 고쳤다. 12/18 최종 리비전의 Android 개발 빌드를 폰에서 실행해 메인 화면과 게임이 동작하는 것을 확인했다. 이때 두 문제를 찾아 고쳤다. 첫째, 9:16보다 긴 폰 화면에서 타이틀 위쪽 띠가 화면 끝에 닿지 않아 틈이 보였다. 띠와 로고를 화면 위쪽 기준으로 배치해 고쳤다. 둘째, 프레임 레이트를 지정하지 않아 Android 기본값인 30fps로 돌아 PC보다 덜 부드러웠다. 모바일에서 60fps를 쓰도록 고쳤다. 12/19 수정한 APK를 다시 설치해 두 문제가 모두 해결된 것을 폰에서 확인했다 | [#21](https://github.com/yusun1115/Deadline-4Sec/issues/21), `9c9d78b`, `4671d57`, `f93c259`, `LoadingSceneAcceptanceTests`, `TutorialAcceptanceTests`, `MobileFrameRate.cs` |
| 캐릭터 1종, 시각 테마 1종, 기본 패턴 A~E 보장 | 초과 달성 | 캐릭터 1종에 무기 스킨을 더했고, 테마 3종, 코스 패턴 프리팹 39개다. 통과가 어려운 Train Wagon 패턴은 기획서 위험 대응대로 제외했다 | [#6](https://github.com/yusun1115/Deadline-4Sec/issues/6), `ccd83f8`, `7a4d864`, `Assets/Prefab/Pattern/`, `ObstaclePatternReworkAcceptanceTests` |
| 4초 회복 규칙, 핵심 이동·전투, 니어 미스, 점수·콤보, 로컬 최고 기록 | 달성 | | 2장 표, `ffe8aeb`(콤보 HUD) |
| FSM 전이 재검증, 일반/사망/재시도 흐름의 중복 처리 방지 | 달성 | 전시 결과 화면에서 버튼을 빨리 누르면 랭킹 등록을 건너뛰던 문제가 나와, 결과부터 랭킹까지 다른 입력을 잠그는 상태를 추가했다 | `GameFlowManager.cs`(`GameState`, `ExhibitionResultLocked`), `b521833`, `ExhibitionResultFlowAcceptanceTests` |
| PCG 패턴 연결과 보상(리셋 기회) 간격 재검증 | 달성 | 고정 시드 봇 리플레이로 3분 주행 중 리셋 기회 간격이 최대 3.47초임을 확인했고, 초반 30초는 2.75초 이하로 제한했다 | `ccd83f8`, `9f64747`, `CourseReplayAcceptanceTests`, `PacingAcceptanceTests` |
| 튜토리얼·런·결과·재도전을 약 10분 안에 경험 | 달성 | 전시회에서 튜토리얼, 런, 결과(닉네임·랭킹), 재도전 흐름으로 시연했고, 실기기(Android)에서도 같은 흐름을 확인했다 | `35eae41`, [시연 영상](https://drive.google.com/file/d/1eHxXn2DOymbm9oVVO_ftzSsyUgpFlNV1/view) |
| 실기기 조작 회귀와 10분 연속 구동 기록 | 달성 | 최종 Android 빌드를 폰에서 실행해 스와이프 조작과 시작·튜토리얼·런·결과·재시도 흐름을 확인했고, 10분 이상 연속으로 구동했다. 확인 중 찾은 화면 위쪽 틈과 30fps 제한을 고친 뒤 다시 확인했다 | [#21](https://github.com/yusun1115/Deadline-4Sec/issues/21), `9c9d78b`, `Verification/android-build.json` |
| 30 FPS 이상 검증(실측과 구분) | 달성 | 목표 검증: 30/60 FPS로 고정한 리플레이 테스트를 통과했다. 실기기 검증: Android 폰에서 기본값 30fps에 묶여 있던 것을 찾아 60fps로 올렸고, 폰에서 끊김 없이 동작하는 것을 확인했다 | `Verification/course-replay-30fps.txt`, `tutorial-replay-30fps.txt`, `9c9d78b`, `MobileFrameRate.cs` |

## 4. 시간이 되면 완성

| 기획서 항목 | 달성도 | 변경 사유 | 근거 |
| --- | --- | --- | --- |
| Classic 모드 품질 향상 | 달성 | Deadline과 같은 코스·초반 완화를 공유한다 | `fe580c4`, `9f64747` |
| 상층 코스·벽 달리기 품질 향상 | 달성 | 무작위로 섞이던 특수 구간을 지역별 특수 풀(성당=벽 달리기, 심연=상층 코스)로 정리했다. 첫 벽 달리기에 스와이프 안내를 붙였다 | `ccd83f8`, `b0382bd`, `AirRouteAcceptanceTests`, `WallRunAcceptanceTests` |
| 파워업·강화 품질 향상 | 달성 | 업그레이드 창 전체 스크롤, 창 스타일 통일 | `249048b`, `EditableMenuAcceptanceTests` |
| 스킨·업적·일일 퀘스트 품질 향상 | 달성 | 무기 스킨 모델·상점을 개편하고 스킨별 고유 VFX를 넣었다 | `f7c86cd`, `c03c7a7`, `WeaponSkinAcceptanceTests`, `WeaponSkinVfxAcceptanceTests` |
| 신규 대형 시스템보다 안정화 우선 | 부분 달성 | 전시 모드와 Area/Pacing을 새로 만들었다. 둘 다 전시 운영과 플레이 테스트 결과에 대응하려는 것이었고, 각각 자동 테스트를 붙였다 | `35eae41`, `ccd83f8` |

## 5. 이번 기말 범위에서 제외

| 기획서 항목 | 달성도 | 변경 사유 | 근거 |
| --- | --- | --- | --- |
| 멀티플레이, 오픈 월드, 스토리·보스 | 제외 유지 | | |
| 실시간 LLM NPC | 제외 유지 | | |
| 실제 광고·결제 운영 | 제외 유지 | 광고 부활 버튼은 로그만 남긴다 | `GameFlowManager.ClickRewardedAd()` |
| Google Play 온라인 리더보드 출시 | 제외 유지, 대체 구현 | 연동 코드는 남아 있으나 리더보드 ID가 비어 있다. 대신 전시용 로컬 랭킹(닉네임당 최고점, 100명 보관)을 만들었다 | [#2](https://github.com/yusun1115/Deadline-4Sec/issues/2), `30ca556`, `35eae41`, `5f1f7cb`, `Assets/Resources/GooglePlay/GooglePlaySettings.asset`, `ExhibitionAcceptanceTests` |
| 스토어 정식 출시 | 제외 유지 | | |

## 6. 기획에 없던 추가·변경 구현

| 추가 항목 | 이유 | 근거 |
| --- | --- | --- |
| 전시 모드(관람객 튜토리얼 강제, 무료 부활 1회, 닉네임, 로컬 랭킹, 관리자 초기화) | 2026-12-03 전시회에서 관람객이 번갈아 플레이하고 순위를 겨룰 수 있게 | [#2](https://github.com/yusun1115/Deadline-4Sec/issues/2), `35eae41`, `b521833`, `1c28d36`, `Assets/Script/Exhibition/` |
| Area/Biome 3개 지역과 터널 전환 | 배경에 변화가 없다는 교수님 피드백. 진행에 따라 풍경과 장애물 모양이 바뀌도록 했다 | [#3](https://github.com/yusun1115/Deadline-4Sec/issues/3), `ccd83f8`, `58b2295`, `AreaAcceptanceTests` |
| Pacing Director(강도 곡선 BuildUp·Recovery·Spike) | 난이도가 Hard까지 오른 뒤 계속 머물러 긴장과 완화가 없었다 | `ccd83f8`, `PacingDirector.cs`, `PacingAcceptanceTests` |
| Beginner Phase(첫 30초 학습 구간) | 12/3 전시회에서 관람객 절반 정도가 규칙을 이해하기 전에 죽고 이탈했다 | [#4](https://github.com/yusun1115/Deadline-4Sec/issues/4), `9f64747`, `EarlyGameAcceptanceTests` |
| 런 초반 적 타겟 표시와 "!" 경고 | 플레이 테스트 피드백. 옆 레인 공격으로 처치할 수 있는 구간이 0.2초 남짓이라 타이밍을 잡기 어려웠다 | `b0382bd`, `e01a19a`, `RunAssistAcceptanceTests` |
| 튜토리얼 화자 연출과 입력 대기 정지 | 스와이프할 순간에 게임을 멈추고 그 방향 입력만 받아, 처음 하는 사람도 따라 할 수 있게 | `3b0b1e5`, `d2d3906` |
| 튜토리얼 빠른 낙하 단계 삭제 | 빠른 낙하는 게임 진행에 꼭 필요한 조작이 아니어서 튜토리얼에는 불필요한 단계라고 판단했다. 게임 안에서는 계속 쓸 수 있다 | [#5](https://github.com/yusun1115/Deadline-4Sec/issues/5), `ea8ac04` |
| 부활 무적 시간 연출(장애물 통과, 깜빡임, 속도 복귀) | 부활 직후 장애물에 막혀 멈춰 서는 어색함 | `35eae41` |
| 메인 화면 3D 배경 | 타이틀 뒤쪽 레일이 화면 중간에서 끊겨 보였다 | `87c873a`, `MainMenuBackdropAcceptanceTests` |
| 홍보 트레일러 자동 촬영·합성 도구 | 전시용 홍보 영상 제작 | `9ccbb29`, [홍보 영상](https://drive.google.com/file/d/1l_vRX6kj-RTyj-O8MnacRc8QmIXRSBb-/view) |

## 7. 생성형 AI 활용 계획

| 기획서 항목 | 달성도 | 변경 사유 | 근거 |
| --- | --- | --- | --- |
| 기획: ChatGPT로 규칙·범위·문서 초안 | 달성 | | [game-design.md](design/game-design.md) 4장 |
| 프로그래밍: Codex, Claude Code(Unity MCP)로 C#·FSM·PCG·UI 보조 | 달성 | Codex는 1~6주차, 7주차(10/13~)부터는 Claude Code + Unity MCP로 바꿨다. 10/31 이후 커밋은 메시지에 Claude를 공동 작성자로 표기했다 | `git log --grep="Co-Authored-By: Claude"` |
| 2D·3D 아트: ChatGPT/Codex imagegen 시안 후 리터칭, Tripo 3D 모델 | 달성 | Tripo로 적 2종·장애물 3종을 만들고 폴리곤을 줄였다. 메인 아트는 ChatGPT로 생성한 뒤 직접 리터칭했고, 트레일러와 전시 포스터에 썼다 | [asset-register.md](design/asset-register.md), POLISH_NOTES "Tripo 사용 기록", `Assets/Trailer/Art/` |
| 사운드: Suno BGM | 달성 | | `Assets/Sound/BGM/` |
| AI 오류를 `ai-error-log.md`에 형식대로 기록 | 미달성 | 중간 이후 발견한 문제는 커밋 메시지와 POLISH_NOTES에 원인·수정·테스트로 남겼지만, 기록 형식(도구·프롬프트·재현 조건)에 맞춰 옮기지 않았다 | `docs/design/ai-error-log.md`(1건), POLISH_NOTES |

## 8. Git 기록 규칙

| 기획서 항목 | 달성도 | 변경 사유 | 근거 |
| --- | --- | --- | --- |
| `codex/<작업명>` 브랜치로 작업, `main`은 실행 가능한 기준 | 미달성 | 1인 개발이라 모든 작업을 `main`에 직접 커밋했다. 대신 주요 커밋에 자동 테스트를 함께 추가했다 | 브랜치 `main` 1개 |
| 1인 PR(변경 이유·범위·실행 결과) | 미달성 | 위와 같은 이유. 대신 커밋 본문에 변경 이유·범위·테스트를 적었다 | 커밋 본문 (`9f64747` 등) |
| 커밋 접두어 `feat:` `fix:` `docs:` `test:` | 달성 | | 커밋 목록 |
| 범위·수치·규칙 변경 시 Issue에 이유와 영향 기록 | 부분 달성 | 개발 중에는 Issue를 쓰지 않았다. 제출 전에 커밋과 POLISH_NOTES 기록으로 기획 변경 6건([#1](https://github.com/yusun1115/Deadline-4Sec/issues/1)~[#6](https://github.com/yusun1115/Deadline-4Sec/issues/6)), 기능 6건, 버그 6건 등 20건을 사후 정리해 커밋에 연결했고, 남은 제출 작업 5건([#21](https://github.com/yusun1115/Deadline-4Sec/issues/21)~[#25](https://github.com/yusun1115/Deadline-4Sec/issues/25))을 열어 두었다. 변경 당시에 기록하지 못한 점은 아쉬움으로 남긴다 | [Issues](https://github.com/yusun1115/Deadline-4Sec/issues?q=is%3Aissue), 라벨 `기획 변경`, 마일스톤 `v1.0` |
| 씬·프리팹은 `.meta`와 함께, Library·빌드 산출물 제외 | 달성 | | `.gitignore` |
| Tripo Bridge 로컬 경로 의존성을 실행 경로와 분리 | 달성 | `Packages/manifest.json`이 개발 PC의 로컬 경로를 가리켜 다른 PC에서 프로젝트를 열면 패키지를 찾지 못했다. 모델 생성이 끝나 Tripo Bridge가 더는 필요 없어 제출 전에 패키지에서 뺐다. 게임 코드는 이 패키지를 참조하지 않는다 | `Packages/manifest.json` |

## 9. 8~15주차 일정

개강일 2026-09-01(화)을 1주차 시작으로 보고 화요일~월요일을 한 주로 나눴다. 중간 기획서 제출(10/29)은 9주차다.

| 주차 | 기획 목표 | 달성도 | 실제 진행과 변경 사유 | 근거 |
| --- | --- | --- | --- | --- |
| 8주 (10/20~10/26) | 코어 게임플레이 안정화 | 달성 | 벽 달리기·낙하 판정·체크포인트 부활을 구현하고 중간 기획서를 작성했다 | `c393916` |
| 9주 (10/27~11/2) | 모드·기록 시스템 완성 | 달성 | 모드 분리와 모드별 기록은 중간 전에 끝나서(`fe580c4`), 중간 기획서 제출, 무기 스킨 모델·상점 개편, 튜토리얼 화자 연출·니어 미스 개편, 창 스타일 통일을 했다 | `7471caf`, `f7c86cd`, `3b0b1e5`, `249048b`, `a3c5481` |
| 10주 (11/3~11/9) | 코스·지형 변화 확장 | 초과 달성 | 배경에 변화가 없다는 교수님 피드백으로 Area/Biome 3지역과 Pacing을 만들었다. Windows 빌드 검은 화면과 빌드 첫 판 예외를 고쳤다 | `ccd83f8`, `f93c259`, `4671d57`, `d2d3906` |
| 11주 (11/10~11/16) | 성장·보상 시스템 완성 | 달성 | 성장 루프는 중간 전에 구현됐다. 이 주에는 전시회에 대비해 전시 모드·로컬 랭킹, 런 초반 타겟 표시, 지역별 비주얼을 만들었다 | `35eae41`, `b0382bd`, `58b2295`, `5f1f7cb` |
| 12주 (11/17~11/23) | 업적·일일 퀘스트·저장 검증 | 부분 달성 | 업적·일일 퀘스트는 중간 전에 구현됐다. 이 주에는 무기 스킨 VFX, 장애물 패턴 재작업, 전시 결과 흐름·NEW BEST 수정을 했다. 저장 데이터만 따로 검증한 기록은 없다 | `c03c7a7`, `7a4d864`, `45d35f5`, `b521833`, `a4c3206` |
| 13주 (11/24~11/30) | 연출·사운드 완성도 | 달성 | 히트 스톱·카메라 셰이크는 이미 있었다. 타겟 표시 강화, 메인 화면 3D 배경, 전시 트레일러를 만들었다 | `e01a19a`, `87c873a`, `9ccbb29`, `CameraFeedbackController.cs` |
| 14주 (12/1~12/7) | 모바일 최적화·전체 QA | 변경 | 12/3 전시회가 PC에서 열려 모바일 최적화(Safe Area 등) 대신 전시 PC 대응(9:16 전체화면, D3D11)과 튜토리얼·적 판정 수정을 했다 | `ea8ac04`, `1c28d36`, `ee6ff84` |
| 15주 (12/8~12/14) | 기능 동결·최종 빌드 | 부분 달성 | 전시회에서 초반 이탈이 많아 Beginner Phase를 추가하느라 기능 동결이 늦어졌다. 최종 빌드는 16주(12/18)에 만들었다 | `9f64747` |
| 16주 (12/15~, 계획 외) | | | 작업 트리 정리, 최종 Windows·Android 빌드, Android 폰 확인과 화면·프레임 수정, 제출 문서 작성 | `9ccbb29`, `2bd76ad`, `9c9d78b` |

## 10. 위험 관리

| 기획서 위험 | 실제 발생 여부와 대응 | 근거 |
| --- | --- | --- |
| 1인 개발 일정 초과 | 14주차 기능 동결 계획보다 한 주 늦게(15주, 12/13) 마지막 기능이 들어갔다. 메타 기능은 줄이지 않았다 | `9f64747` |
| 4초 안에 성공할 수 없는 코스 | 실제로 발생했다(B_JumpSlide, Train Wagon). 봇 리플레이로 찾아 패턴 길이를 고치거나 빼는 플랜 B를 적용했다 | `7a4d864`, `ObstaclePatternReworkAcceptanceTests` |
| 모델·이펙트로 성능 저하 | Tripo 모델(약 140만 폴리곤)을 버텍스 컬러로 구운 뒤 줄였다. Android 폰에서 60fps로 끊김 없이 동작하는 것을 확인했다 | POLISH_NOTES "Tripo 사용 기록", `9c9d78b` |
| AI 코드 오류·입력/상태 충돌 | 주요 기능·수정 커밋에 자동 테스트를 함께 추가해 회귀를 막았다. 수용 테스트 클래스 35개, 이 중 25개가 중간 이후 추가·수정됐다 | `Assets/AcceptanceTests/` |
| 외부 에셋 권리·도입 이력 부족 | 일부 미해결. Callifont Sharpie 폰트는 숫자 폰트로 쓰이지만 출처 확인이 안 됐다. Demonic Dynamic Music pack은 게임에서 참조하지 않아 빌드에 들어가지 않는다 | [asset-register.md](design/asset-register.md) |
| 온라인 SDK·로컬 경로 의존성 | 온라인 기능은 빼고 로컬 기록·전시 랭킹으로 제출했다. Tripo Bridge 로컬 경로 의존성은 패키지에서 뺐다(8장) | |
