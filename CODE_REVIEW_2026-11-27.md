# Conquest 코드 점검 — 2026-11-27

## 수정 후 상태

아래 발견사항 표는 수정 전 조사 기록이다. 현재 작업본에서는 해당 경로를 다음과 같이 변경했다.

| 항목 | 적용한 수정 |
|---|---|
| 01–04 | 실제 몬스터 피해 경로가 발동 때 저장한 피해량을 사용한다. 지속 피해·장판·곰팡이·표창도 각 발동의 값을 유지한다. 미사일은 적을 기다릴 때 최신 사거리를 쓰고 한 연사의 설정을 고정한다. 화상·곰팡이 확률은 레벨업 때 갱신하고, 새로 적용할 때만 그 확률을 사용한다. |
| 05–07, 10–14 | 씬 재활성화 때 경험치 합치기를 재시작한다. 다음 등급이 없는 구슬은 제외하고, 재대여된 구슬·유도 대상·지속 피해 대상을 이전 스폰과 구분한다. 겹친 장판의 감속은 현재 접촉 중인 장판 가운데 가장 강한 값으로 계산한다. 곰팡이 반환과 부패 포자의 독 부착을 연결했다. |
| 08–09 | 반복 로딩에 중복 키가 생기지 않도록 변경했다. CSV 숫자는 지정된 형식으로 읽고, 열·레벨 배열이 잘린 경우 오류를 표시하고 이전 데이터를 그대로 둔다. |
| 15–22 | 빈 대상 탐색의 로그와 매 프레임 반복을 줄이고, 유효 대상이 없으면 쿨다운을 시작하지 않는다. 실패한 풀 스폰을 처리하고, 보스 반환·만렙 보류, 화면 안 대체 스폰, 로딩 실패 표시, 중첩 일시정지, 다각형 자기 참조 입력을 방어한다. |
| 23 | 캐릭터 생성 구조를 프리팹 풀로 옮기는 작업은 별도 변경으로 남아 있다. |

검증: 게임·에디터·다각형 어셈블리 4개 로컬 컴파일 오류 0개, 기존 경고 7개. Unity 의존 부분을 대역으로 바꾼 실행 검증에서 발동 수치 보존·재활성화, 중첩 일시정지, CSV 숫자·짧은 배열, 경험치 스캔 재시작·최고 등급 제외·합치기 중 재대여 등 17개 조건을 확인했다. Unity Play Mode에서의 전투·재도전·보스 진행은 별도로 검증해야 한다.

## 범위와 검증

- 현재 작업본의 자체 C# 191개 파일 전체를 정적 검사했다. Assets/Script 178개, Assets/Editor 11개, Packages/com.conquest.polygon-fill 2개다. Roslyn으로 소스 32,824줄을 파싱했고, 메서드·접근자 선언 1,457개 중 1,395개의 제어 흐름을 분석했다. null·도달 불가 검사 후보 23곳은 코드의 방어 조건과 대조했다.
- Unity가 생성한 컴파일 설정과 로컬 의존성으로 에디터용 어셈블리 4개를 임시 경로에 다시 컴파일했다. **오류 0개, 경고 8개**(상속 멤버 이름 가림 6개, 미사용 필드 2개). 이 결과는 Unity Play 실행이나 플랫폼 빌드 성공을 의미하지 않는다.
- **자동 정적 검사는 전 파일**, 수동으로 코드 의미를 추적한 범위는 아래 발견사항의 관련 경로와 씬·프리팹·CSV다. **모든 줄을 수동으로 읽어 검토한 것은 아니다.** 자체 셰이더 8개는 블렌딩·마스킹 패턴을 별도로 확인했다. 외부 Unity 패키지·에셋, 보조 도구·백업, 연습 코드, 모든 씬과 프리팹의 전체 연결은 범위 밖이다.
- **확인**은 현재 코드나 에셋에서 흐름을 확인했다는 뜻이다. **조건부**는 특정 타이밍·설정에서만 재현될 위험이다. Unity Play Mode 재현은 하지 않았다.

## 우선 처리할 문제

| ID | 상태 | 발생 조건과 영향 | 근거 |
|---|---|---|---|
| 01 | 확인 | **발사 당시 레벨이 실제 피해에 쓰이지 않는다.** 투사체가 기록한 레벨로 계산한 피해는 사용되지 않는 지역 변수다. 적이 충돌을 처리할 때 현재 레벨 배열을 다시 읽는다. 파이어볼 1단계 발사 후 명중 전에 레벨업하면 같은 탄의 기본 피해가 5→7로 바뀔 수 있다. | [투사체](Assets/Script/Upgrade/HomingProjectile.cs#L183), [실제 피해 처리](Assets/Script/Enemy/EnemyCombat.cs#L408), [증강 데이터](Assets/Resources/TextData/UpgradeData.csv#L3) |
| 02 | 확인 | **화상·곰팡이의 발동 확률이 첫 획득 수치에 머문다.** 최초 코루틴은 확률 저장 후 끝나지만 ID 등록은 남는다. 다음 레벨에서 같은 ID로 호출하면 즉시 반환한다. 데이터는 화상 10→50, 곰팡이 5→25로 변한다. 또한 0~99를 뽑아 설정값 이하인지 검사해 10은 11%, 5는 6%가 된다. | [코루틴 등록](Assets/Script/Manager/UpgradeManager.cs#L1137), [화상](Assets/Script/Manager/UpgradeManager.cs#L1253), [곰팡이](Assets/Script/Manager/UpgradeManager.cs#L1344), [확률 판정](Assets/Script/Enemy/EnemyCombat.cs#L164) |
| 03 | 확인 | **진행 중인 효과에 새 레벨이 섞인다.** 독·화상은 다음 피해 틱을 준비하며 수치를 갱신하고, 장판은 적이 들어올 때, 곰팡이는 폭발할 때 레벨을 읽는다. 표창도 중간에 개수를 늘리는 부분만 제거됐다. 뻗는 연출 이후에 공전 시간을 읽고 적 피격 시에는 현재 피해를 쓴다. | [독](Assets/Script/Upgrade/DotDamage.cs#L228), [화상](Assets/Script/Upgrade/Burn.cs#L205), [장판](Assets/Script/Upgrade/Flooring.cs#L74), [곰팡이](Assets/Script/Upgrade/Mold.cs#L119), [표창](Assets/Script/Upgrade/Orbit.cs#L185) |
| 04 | 확인 | **미사일의 다음 발동까지 이전 수치가 남는다.** 적을 기다리기 전에 수량·범위를 고정한다. 기다리는 동안 2→3단계가 되면 표시상 사거리가 3→4여도 실제로는 3 안에 적이 올 때까지 대기할 수 있다. 연사 횟수·쿨다운과 명중 피해가 서로 다른 단계에서 올 수도 있다. | [미사일 대기](Assets/Script/Manager/UpgradeManager.cs#L1462), [미사일 데이터](Assets/Resources/TextData/UpgradeData.csv#L8) |
| 05 | 확인 | **재도전 후 경험치 구슬 합치기 중단.** 캐시된 Stage1을 숨길 때 씬 루트 ExpManager가 꺼지고 스캔 코루틴도 멈춘다. 같은 오브젝트를 재활성화해도 스캔을 시작하는 Start는 다시 실행되지 않는다. 중단된 합치기 목록을 비우는 코드도 없다. | [씬 숨기기](Assets/Script/Manager/PreparedScene.cs#L39), [스캔 시작](Assets/Script/Manager/ExpManager.cs#L25), [Stage1 설정](Assets/Scenes/Stage1.unity#L33719) |
| 06 | 확인 | **일반 곰팡이가 폭발 후 풀에 반환되지 않는다.** 오브젝트를 끄기만 하므로 대여 중인 목록에 남는다. 한 판에서 반복 생성하면 반환되지 않은 개체가 쌓일 수 있다. 포자 탄두는 별도 반환 경로가 있다. | [일반 곰팡이](Assets/Script/Upgrade/Mold.cs#L173), [풀 관리](Assets/Script/Pool/PoolManager.cs#L235), [포자 탄두](Assets/Script/Upgrade/SporeWarhead.cs#L16) |
| 07 | 확인 | **부패 포자의 독 부착 연결이 없다.** 프리팹 505에 독 부착 컴포넌트는 있지만, PoisonMoldBoom 메서드의 C# 호출 또는 Unity 직렬화 이벤트 등록이 발견되지 않았다. 일반 폭발은 별개 경로다. | [독 부착 메서드](Assets/Script/Upgrade/RottingSpore.cs#L19), [프리팹](Assets/Resources/Prefabs/Upgrade/RottingSpore.prefab#L221) |
| 08 | 확인 | **데이터를 연속 두 번 읽으면 중복 키 예외가 난다.** 첫 로딩으로 데이터가 들어간 뒤 All Data Download를 다시 호출하면, 적·탄환 딕셔너리를 비우지 않고 기존 ID를 Add한다. 가장 먼저 예외가 난 곳에서 이후 로딩도 중단된다. | [전체 로딩](Assets/Script/Manager/DataManager.cs#L133), [적](Assets/Script/Manager/DataManager.cs#L561), [탄환](Assets/Script/Manager/DataManager.cs#L1212) |
| 09 | 조건부 | 적 이동 속도와 증강의 소수점을 OS 숫자 형식으로 읽는다. 소수점을 쉼표로 쓰는 환경에서는 값이 다르게 해석되거나 로딩이 실패할 수 있다. 증강 CSV는 열이 12개 이상인지만 확인한 뒤 24번째까지 접근한다. 현재 CSV 14종의 기본 열 구조와 증강 14행의 24열·레벨별 값 5개는 확인했다. | [적 수치](Assets/Script/Manager/DataManager.cs#L544), [열 검증](Assets/Script/Manager/DataManager.cs#L876), [소수점 읽기](Assets/Script/Manager/DataManager.cs#L921), [마지막 열 읽기](Assets/Script/Manager/DataManager.cs#L1025) |

## 조건에 따라 나타나는 문제

| ID | 상태 | 발생 조건과 영향 | 근거 |
|---|---|---|---|
| 10 | 확인 | 최대 등급 경험치 구슬 302가 한 구역에 10개 모이면 미등록 ID 303을 생성하려 한다. 실패 시 기존 구슬은 남지만 조건이 유지되면 같은 시도가 반복된다. | [최대 등급 설정](Assets/Scenes/Stage1.unity#L33745), [합치기 결과 생성](Assets/Script/Manager/ExpManager.cs#L127) |
| 11 | 조건부 | 합치기 도중 회수한 경험치 구슬이 다음 검사 전에 같은 ID로 재대여되면, 새 스폰을 기존 스폰으로 취급할 수 있다. 풀 세대 번호를 비교하지 않는다. mergeCount가 0이면 별도의 무한 루프도 가능하다. 현재 씬 값은 10이다. | [합치기 반복](Assets/Script/Manager/ExpManager.cs#L66), [대상 유효성](Assets/Script/Manager/ExpManager.cs#L140) |
| 12 | 조건부 | 감속률이 다른 장판이 겹치면 마지막 장판의 속도가 적용된다. 그 장판에서 나와도 다른 장판 안에 있으면 감속률을 재계산하지 않는다. 적이 장판 안에서 풀로 반환·재대여돼도 장판이 이전 적과 새 적을 구분하지 못할 수 있다. | [감속 적용](Assets/Script/Upgrade/Flooring.cs#L66), [감속 해제](Assets/Script/Upgrade/Flooring.cs#L79) |
| 13 | 조건부 | 독·화상이 죽은 적에서 분리된 뒤에도 대상 참조가 남는다. 다음 피해 틱 전에 적 컴포넌트가 같은 풀 객체로 재대여되면, 이전 독·화상이 새 적에 피해를 주거나 풀 반환 때 새 화상 표시를 지울 수 있다. | [사망 시 효과 분리](Assets/Script/Enemy/EnemyCombat.cs#L309), [독의 피해 판단](Assets/Script/Upgrade/DotDamage.cs#L205), [화상 종료](Assets/Script/Upgrade/Burn.cs#L323) |
| 14 | 조건부 | 마법사 유도 투사체는 대상이 풀에서 재대여됐는지 검사하지 않는다. 명중 이력도 Instance ID만 기록해 같은 Unity 오브젝트를 재대여한 새 적을 이전 적으로 취급할 수 있다. 낙뢰 쪽은 SpawnVersion 검사가 있다. | [유도 대상](Assets/Script/Player/MageProjectile.cs#L94), [명중 이력](Assets/Script/Player/MageProjectile.cs#L119), [비교: 낙뢰](Assets/Script/Upgrade/Lightning.cs#L115) |
| 15 | 확인 | 일반 증강 탐색은 적이 없는 동안 매 프레임 물리 조회, 배열·리스트 할당과 로그 두 개를 반복한다. 적 콜라이더만 감지되고 살아 있는 유효 대상이 없다면 발사 없이 쿨다운이 시작될 수 있다. 실제 프레임 영향은 미측정이다. | [탐색·로그](Assets/Script/Upgrade/DetectUpgrade.cs#L52), [공격·쿨다운](Assets/Script/Upgrade/DetectUpgrade.cs#L78) |
| 16 | 조건부 | 풀 생성 실패 후 화염 뇌우 분열, 적의 화상·곰팡이, 부패 포자가 결과를 바로 참조한다. 등록 대상 폴더의 ID 후보 41개는 중복이 없었지만, PooledObject 없는 프리팹이 추가되면 경고 직후 생성 코드가 예외를 낸다. | [풀 생성](Assets/Script/Pool/PoolManager.cs#L226), [적에서 상태 효과 생성](Assets/Script/Enemy/EnemyCombat.cs#L170), [분열](Assets/Script/Upgrade/FireStorm.cs#L113), [부패 포자](Assets/Script/Upgrade/RottingSpore.cs#L35) |
| 17 | 조건부 | 보스가 사망 처리 없이 풀로 반환되면 비활성 객체는 null이 아니며 isDead가 거짓일 수 있다. 웨이브의 보스 대기는 이 상태를 종료 조건으로 보지 않는다. | [보스 처치 대기](Assets/Script/Manager/StageManager.cs#L1578), [풀 반환](Assets/Script/Pool/PoolManager.cs#L248) |
| 18 | 조건부 | 보스 레벨 보상이 여러 건으로 쌓인 상태에서 먼저 만렙이 되면 나머지가 보류 목록에 남는다. StageManager가 이 목록을 기다리는 경로가 멈출 수 있다. 일반 웨이브에서 실제로 여러 건이 쌓이는지는 미확인이다. 현재 마지막 슬라임왕은 보상을 기다리지 않는 별도 클리어 경로다. | [보상 처리 조건](Assets/Script/Manager/LevelManager.cs#L69), [웨이브 보상 대기](Assets/Script/Manager/StageManager.cs#L1640) |
| 19 | 조건부 | 카메라 밖 스폰 후보가 모두 실패하면 대체 지점 선택은 플레이어와 거리만 비교한다. 화면 안인지 다시 확인하지 않아 맵 가장자리나 넓은 화면에서 생성이 보일 수 있다. | [카메라 바깥 검사](Assets/Script/Manager/StageManager.cs#L1141), [대체 지점](Assets/Script/Manager/StageManager.cs#L1165) |
| 20 | 조건부 | 씬 사전 준비 중 로딩이나 지형 준비에서 실패하면 완료 플래그가 설정되지 않는다. 시작 화면은 타임아웃이나 실패 분기 없이 기다리므로 진행 불가 상태가 될 수 있다. | [씬 준비](Assets/Script/Manager/GameSceneManager.cs#L42), [시작 화면 대기](Assets/Script/UI/StartupLoading.cs#L89) |
| 21 | 조건부 | 설정창은 열릴 때의 timeScale을 저장하고 닫힐 때 그대로 복원한다. 합성·증강도 같은 값에 직접 쓴다. 실제 입력으로 두 정지 창을 겹쳐 열 수 있다면, 하나를 닫을 때 잘못 재개하거나 계속 정지할 수 있다. 중첩 가능 여부는 미확인이다. | [설정 열기/닫기](Assets/Script/UI/SettingsPause.cs#L14), [합성 종료](Assets/Script/UI/UpgradeFusionController.cs#L283) |
| 22 | 조건부 | 다각형 UI에서 자기 Corners 컬렉션을 자기 SetCorners에 넘기면, 입력을 열거하기 전에 원본을 비워 꼭짓점이 사라진다. 현재 그런 호출이 실행되는지는 미확인이다. | [꼭짓점 갱신](Packages/com.conquest.polygon-fill/Runtime/PolygonFillGraphic.cs#L124) |
| 23 | 구조 | 기존 검사 오브젝트를 마법사로 바꾸는 구조가 남아 있다. 캐릭터 프리팹 풀로 바꾸려면 초기 활성 순서와 카메라·체력바·대시바·증강·적 대상 갱신이 필요하다. 대시바는 기존 대상이 남아 있으면 다른 플레이어의 활성화 이벤트를 거부한다. | [캐릭터 교체](Assets/Script/Player/SelectedCharacterSetup.cs#L23), [활성 순서](Assets/Script/Manager/PreparedScene.cs#L57), [대시바](Assets/Script/UI/DashBar.cs#L32) |

## 이전 판단 정정

- **화염 뇌우 피해 누락 추정은 철회한다.** FireStorm 자체가 직접 피해를 호출하지는 않지만, Upgrade 태그를 가진 프리팹의 피해를 EnemyCombat.OnTriggerEnter2D에서 처리한다. 발사 당시 단계가 그 실제 피해 경로에 적용되지 않는 문제는 01번이다.
- **Obstacle 씬 덮어쓰기는 현재 작업본에서 삭제돼 있다.** 두 캐릭터 프리팹의 정렬 레이어 ID는 Enemy다. 초기 문제 원인이었던 예전 덮어쓰기와 아직 남은 캐릭터 교체 구조를 구분한다.

## 다음 검증 순서

1. 날아가는 파이어볼, 뻗는 표창, 이미 붙은 독·화상, 이미 생성된 장판·곰팡이가 있는 중에 레벨업하고 기존 발동 수치와 다음 발동 수치를 비교한다. 적을 기다리는 미사일도 별도로 확인한다.
2. 화상·곰팡이 레벨별 발동 확률, 반복 폭발 시 풀 개체 수, 부패 포자의 독 부착을 확인한다.
3. 사망 → 재도전 → 로비 → 캐릭터 변경 → 재진입에서 경험치 합치기 및 카메라·UI 참조를 확인한다. 적·구슬 재대여, 보스 보류, 화면 밖 생성은 각각 조건을 만들어 확인한다.
4. 테스트용 데이터로 연속 두 번 로딩, 소수점 문화권 변경, 잘린 CSV를 검증한다.

## 자동 검사 파일 목록

소스 줄 수는 Roslyn 기준이며 파일 끝의 빈 줄을 포함한다. 아래 목록은 자동 분석 범위다.

| 파일 | 소스 줄 | 메서드·접근자 | 제어 흐름 분석 |
|---|---:|---:|---:|
| [Assets/Editor/CreateJapaneseTmpFont.cs](Assets/Editor/CreateJapaneseTmpFont.cs) | 85 | 1 | 1 |
| [Assets/Editor/CutSceneEditorSetup.cs](Assets/Editor/CutSceneEditorSetup.cs) | 121 | 2 | 2 |
| [Assets/Editor/ImageImportPresets/TextureImportPreset.cs](Assets/Editor/ImageImportPresets/TextureImportPreset.cs) | 229 | 4 | 4 |
| [Assets/Editor/ImageImportPresets/TextureImportPresetQueue.cs](Assets/Editor/ImageImportPresets/TextureImportPresetQueue.cs) | 261 | 17 | 17 |
| [Assets/Editor/ImageImportPresets/TextureImportPresetWindow.cs](Assets/Editor/ImageImportPresets/TextureImportPresetWindow.cs) | 244 | 16 | 16 |
| [Assets/Editor/LocalizationSheetSync.cs](Assets/Editor/LocalizationSheetSync.cs) | 48 | 1 | 1 |
| [Assets/Editor/PixelEnemyAtlasPrebuild.cs](Assets/Editor/PixelEnemyAtlasPrebuild.cs) | 130 | 4 | 4 |
| [Assets/Editor/ReplaceTMPFonts.cs](Assets/Editor/ReplaceTMPFonts.cs) | 33 | 1 | 1 |
| [Assets/Editor/ResetPlayStartScene.cs](Assets/Editor/ResetPlayStartScene.cs) | 13 | 1 | 1 |
| [Assets/Editor/SoundManagerEditor.cs](Assets/Editor/SoundManagerEditor.cs) | 14 | 1 | 1 |
| [Assets/Editor/TmpPercentRepair.cs](Assets/Editor/TmpPercentRepair.cs) | 226 | 7 | 7 |
| [Assets/Script/Anim/AnimationController.cs](Assets/Script/Anim/AnimationController.cs) | 159 | 14 | 14 |
| [Assets/Script/Boss/BossBodyObstacle.cs](Assets/Script/Boss/BossBodyObstacle.cs) | 207 | 9 | 9 |
| [Assets/Script/Boss/BossHealthSource.cs](Assets/Script/Boss/BossHealthSource.cs) | 454 | 12 | 12 |
| [Assets/Script/Boss/OctopusKing.cs](Assets/Script/Boss/OctopusKing.cs) | 286 | 22 | 22 |
| [Assets/Script/Boss/SlimeKing.cs](Assets/Script/Boss/SlimeKing.cs) | 944 | 25 | 25 |
| [Assets/Script/BossPattern/GroundCrack.cs](Assets/Script/BossPattern/GroundCrack.cs) | 32 | 6 | 6 |
| [Assets/Script/BossPattern/HydroPump.cs](Assets/Script/BossPattern/HydroPump.cs) | 57 | 7 | 7 |
| [Assets/Script/BossPattern/OctopusEffectLifetime.cs](Assets/Script/BossPattern/OctopusEffectLifetime.cs) | 18 | 3 | 3 |
| [Assets/Script/BossPattern/OctopusMouthAnchor.cs](Assets/Script/BossPattern/OctopusMouthAnchor.cs) | 33 | 2 | 2 |
| [Assets/Script/BossPattern/OctopusWaterCannonProjectile.cs](Assets/Script/BossPattern/OctopusWaterCannonProjectile.cs) | 27 | 4 | 4 |
| [Assets/Script/BossPattern/WaringSign.cs](Assets/Script/BossPattern/WaringSign.cs) | 39 | 3 | 3 |
| [Assets/Script/Bullet/BulletMove.cs](Assets/Script/Bullet/BulletMove.cs) | 47 | 4 | 4 |
| [Assets/Script/Bullet/PredictionBulletMove.cs](Assets/Script/Bullet/PredictionBulletMove.cs) | 39 | 1 | 1 |
| [Assets/Script/Data/GetAllData.cs](Assets/Script/Data/GetAllData.cs) | 15 | 1 | 1 |
| [Assets/Script/Data/GetData.cs](Assets/Script/Data/GetData.cs) | 117 | 2 | 2 |
| [Assets/Script/Debug/CodexPlaytestAgent.cs](Assets/Script/Debug/CodexPlaytestAgent.cs) | 1122 | 44 | 44 |
| [Assets/Script/Debug/DebugButtonAutoBinding.cs](Assets/Script/Debug/DebugButtonAutoBinding.cs) | 70 | 7 | 7 |
| [Assets/Script/Debug/DebugCameraZSlider.cs](Assets/Script/Debug/DebugCameraZSlider.cs) | 234 | 14 | 14 |
| [Assets/Script/Debug/DevelopmentOnlyCanvas.cs](Assets/Script/Debug/DevelopmentOnlyCanvas.cs) | 31 | 2 | 2 |
| [Assets/Script/Debug/Editor/DebugCameraZSliderEditor.cs](Assets/Script/Debug/Editor/DebugCameraZSliderEditor.cs) | 91 | 5 | 5 |
| [Assets/Script/Enemy/Animations/BombSlimeSpriteAnimation.cs](Assets/Script/Enemy/Animations/BombSlimeSpriteAnimation.cs) | 8 | 1 | 1 |
| [Assets/Script/Enemy/Animations/BullSpriteAnimation.cs](Assets/Script/Enemy/Animations/BullSpriteAnimation.cs) | 2 | 0 | 0 |
| [Assets/Script/Enemy/Animations/CrabSpriteAnimation.cs](Assets/Script/Enemy/Animations/CrabSpriteAnimation.cs) | 4 | 0 | 0 |
| [Assets/Script/Enemy/Animations/EagleSpriteAnimation.cs](Assets/Script/Enemy/Animations/EagleSpriteAnimation.cs) | 2 | 0 | 0 |
| [Assets/Script/Enemy/Animations/GoatSpriteAnimation.cs](Assets/Script/Enemy/Animations/GoatSpriteAnimation.cs) | 2 | 0 | 0 |
| [Assets/Script/Enemy/Animations/OctopusSpriteAnimation.cs](Assets/Script/Enemy/Animations/OctopusSpriteAnimation.cs) | 2 | 0 | 0 |
| [Assets/Script/Enemy/Animations/PufferfishSpriteAnimation.cs](Assets/Script/Enemy/Animations/PufferfishSpriteAnimation.cs) | 2 | 0 | 0 |
| [Assets/Script/Enemy/Animations/RangedEnemySpriteAnimation.cs](Assets/Script/Enemy/Animations/RangedEnemySpriteAnimation.cs) | 8 | 1 | 1 |
| [Assets/Script/Enemy/Animations/SlimeSpriteAnimation.cs](Assets/Script/Enemy/Animations/SlimeSpriteAnimation.cs) | 8 | 1 | 1 |
| [Assets/Script/Enemy/Animations/TurtleSpriteAnimation.cs](Assets/Script/Enemy/Animations/TurtleSpriteAnimation.cs) | 2 | 0 | 0 |
| [Assets/Script/Enemy/BombSlime.cs](Assets/Script/Enemy/BombSlime.cs) | 106 | 4 | 4 |
| [Assets/Script/Enemy/EnemyAnimationData.cs](Assets/Script/Enemy/EnemyAnimationData.cs) | 15 | 0 | 0 |
| [Assets/Script/Enemy/EnemyCombat.cs](Assets/Script/Enemy/EnemyCombat.cs) | 432 | 29 | 21 |
| [Assets/Script/Enemy/EnemyFacing.cs](Assets/Script/Enemy/EnemyFacing.cs) | 42 | 4 | 4 |
| [Assets/Script/Enemy/EnemyKitingMove.cs](Assets/Script/Enemy/EnemyKitingMove.cs) | 167 | 4 | 4 |
| [Assets/Script/Enemy/EnemyMove.cs](Assets/Script/Enemy/EnemyMove.cs) | 333 | 17 | 17 |
| [Assets/Script/Enemy/EnemySpriteAnimation.cs](Assets/Script/Enemy/EnemySpriteAnimation.cs) | 155 | 16 | 16 |
| [Assets/Script/Enemy/IEnemySpriteAnimation.cs](Assets/Script/Enemy/IEnemySpriteAnimation.cs) | 12 | 6 | 0 |
| [Assets/Script/Enemy/MeleeEnemyAttack.cs](Assets/Script/Enemy/MeleeEnemyAttack.cs) | 50 | 5 | 5 |
| [Assets/Script/Enemy/RamgedEnemyAttack.cs](Assets/Script/Enemy/RamgedEnemyAttack.cs) | 115 | 6 | 6 |
| [Assets/Script/Enemy/SlimeJumpSound.cs](Assets/Script/Enemy/SlimeJumpSound.cs) | 21 | 2 | 2 |
| [Assets/Script/Enemy/SplitEnemy.cs](Assets/Script/Enemy/SplitEnemy.cs) | 130 | 6 | 6 |
| [Assets/Script/Exp/Exp.cs](Assets/Script/Exp/Exp.cs) | 118 | 6 | 6 |
| [Assets/Script/Info/BossPatternInfo.cs](Assets/Script/Info/BossPatternInfo.cs) | 9 | 0 | 0 |
| [Assets/Script/Info/BulletInfo.cs](Assets/Script/Info/BulletInfo.cs) | 10 | 0 | 0 |
| [Assets/Script/Info/EnemyInfo.cs](Assets/Script/Info/EnemyInfo.cs) | 15 | 0 | 0 |
| [Assets/Script/Info/ExpInfo.cs](Assets/Script/Info/ExpInfo.cs) | 9 | 0 | 0 |
| [Assets/Script/Info/ImageInfo.cs](Assets/Script/Info/ImageInfo.cs) | 8 | 0 | 0 |
| [Assets/Script/Info/PlayerInfo.cs](Assets/Script/Info/PlayerInfo.cs) | 16 | 0 | 0 |
| [Assets/Script/Info/SkillInfo.cs](Assets/Script/Info/SkillInfo.cs) | 16 | 0 | 0 |
| [Assets/Script/Info/UpgradeInfo.cs](Assets/Script/Info/UpgradeInfo.cs) | 8 | 0 | 0 |
| [Assets/Script/Info/UpgradeUiInfo.cs](Assets/Script/Info/UpgradeUiInfo.cs) | 51 | 1 | 1 |
| [Assets/Script/Item/HealthPickup.cs](Assets/Script/Item/HealthPickup.cs) | 35 | 3 | 3 |
| [Assets/Script/Item/MagnetPickup.cs](Assets/Script/Item/MagnetPickup.cs) | 31 | 2 | 2 |
| [Assets/Script/Item/PickupSpawnData.cs](Assets/Script/Item/PickupSpawnData.cs) | 7 | 0 | 0 |
| [Assets/Script/Localizetion/LanguageDropdown.cs](Assets/Script/Localizetion/LanguageDropdown.cs) | 104 | 8 | 8 |
| [Assets/Script/Localizetion/LocalizationManager.cs](Assets/Script/Localizetion/LocalizationManager.cs) | 180 | 8 | 8 |
| [Assets/Script/Localizetion/LocalizedDropdownOptions.cs](Assets/Script/Localizetion/LocalizedDropdownOptions.cs) | 79 | 8 | 8 |
| [Assets/Script/Localizetion/LocalizedFont.cs](Assets/Script/Localizetion/LocalizedFont.cs) | 75 | 5 | 5 |
| [Assets/Script/Localizetion/LocalizedText.cs](Assets/Script/Localizetion/LocalizedText.cs) | 92 | 10 | 10 |
| [Assets/Script/Manager/CharacterManager.cs](Assets/Script/Manager/CharacterManager.cs) | 23 | 1 | 1 |
| [Assets/Script/Manager/DataManager.cs](Assets/Script/Manager/DataManager.cs) | 1604 | 38 | 38 |
| [Assets/Script/Manager/ExpManager.cs](Assets/Script/Manager/ExpManager.cs) | 154 | 7 | 7 |
| [Assets/Script/Manager/GameManager.cs](Assets/Script/Manager/GameManager.cs) | 64 | 3 | 3 |
| [Assets/Script/Manager/GameSceneManager.cs](Assets/Script/Manager/GameSceneManager.cs) | 114 | 13 | 7 |
| [Assets/Script/Manager/LevelManager.cs](Assets/Script/Manager/LevelManager.cs) | 176 | 8 | 8 |
| [Assets/Script/Manager/PlaySoundOnEnable.cs](Assets/Script/Manager/PlaySoundOnEnable.cs) | 12 | 1 | 1 |
| [Assets/Script/Manager/PreparedScene.cs](Assets/Script/Manager/PreparedScene.cs) | 74 | 5 | 3 |
| [Assets/Script/Manager/SfxAudioSourceVolume.cs](Assets/Script/Manager/SfxAudioSourceVolume.cs) | 50 | 4 | 4 |
| [Assets/Script/Manager/SoundEntry.cs](Assets/Script/Manager/SoundEntry.cs) | 27 | 0 | 0 |
| [Assets/Script/Manager/SoundIds.cs](Assets/Script/Manager/SoundIds.cs) | 44 | 0 | 0 |
| [Assets/Script/Manager/SoundManager.cs](Assets/Script/Manager/SoundManager.cs) | 517 | 45 | 35 |
| [Assets/Script/Manager/StageManager.cs](Assets/Script/Manager/StageManager.cs) | 1720 | 20 | 20 |
| [Assets/Script/Manager/UpgradeManager.cs](Assets/Script/Manager/UpgradeManager.cs) | 1946 | 94 | 92 |
| [Assets/Script/Odin/ConquestSerializedMonoBehaviour.cs](Assets/Script/Odin/ConquestSerializedMonoBehaviour.cs) | 7 | 0 | 0 |
| [Assets/Script/Odin/ConquestSerializedScriptableObject.cs](Assets/Script/Odin/ConquestSerializedScriptableObject.cs) | 7 | 0 | 0 |
| [Assets/Script/Player/MageProjectile.cs](Assets/Script/Player/MageProjectile.cs) | 255 | 11 | 11 |
| [Assets/Script/Player/PlayerCombat.cs](Assets/Script/Player/PlayerCombat.cs) | 387 | 17 | 13 |
| [Assets/Script/Player/PlayerController.cs](Assets/Script/Player/PlayerController.cs) | 8 | 0 | 0 |
| [Assets/Script/Player/PlayerMove.cs](Assets/Script/Player/PlayerMove.cs) | 428 | 20 | 20 |
| [Assets/Script/Player/SelectedCharacterSetup.cs](Assets/Script/Player/SelectedCharacterSetup.cs) | 75 | 3 | 3 |
| [Assets/Script/Pool/PoolManager.cs](Assets/Script/Pool/PoolManager.cs) | 401 | 24 | 18 |
| [Assets/Script/Pool/PooledObject.cs](Assets/Script/Pool/PooledObject.cs) | 44 | 7 | 3 |
| [Assets/Script/Progression/CharacterEnhancementTable.cs](Assets/Script/Progression/CharacterEnhancementTable.cs) | 150 | 7 | 7 |
| [Assets/Script/Progression/CharacterProgression.cs](Assets/Script/Progression/CharacterProgression.cs) | 209 | 22 | 22 |
| [Assets/Script/Progression/CharacterProgressionPanel.cs](Assets/Script/Progression/CharacterProgressionPanel.cs) | 94 | 7 | 7 |
| [Assets/Script/Progression/CharacterProgressionSettings.cs](Assets/Script/Progression/CharacterProgressionSettings.cs) | 40 | 2 | 2 |
| [Assets/Script/Progression/ProgressionWalletView.cs](Assets/Script/Progression/ProgressionWalletView.cs) | 75 | 6 | 6 |
| [Assets/Script/Progression/RunRewardView.cs](Assets/Script/Progression/RunRewardView.cs) | 363 | 10 | 10 |
| [Assets/Script/Skill/SkillSpawner.cs](Assets/Script/Skill/SkillSpawner.cs) | 340 | 17 | 17 |
| [Assets/Script/UI/BossHpBar.cs](Assets/Script/UI/BossHpBar.cs) | 90 | 4 | 4 |
| [Assets/Script/UI/CharacterCardVisual.cs](Assets/Script/UI/CharacterCardVisual.cs) | 54 | 5 | 5 |
| [Assets/Script/UI/CharacterDetailsPreview.cs](Assets/Script/UI/CharacterDetailsPreview.cs) | 158 | 9 | 9 |
| [Assets/Script/UI/CharacterSummaryStats.cs](Assets/Script/UI/CharacterSummaryStats.cs) | 88 | 7 | 7 |
| [Assets/Script/UI/CharacterTitleAlignment.cs](Assets/Script/UI/CharacterTitleAlignment.cs) | 56 | 3 | 3 |
| [Assets/Script/UI/CutSceneController.cs](Assets/Script/UI/CutSceneController.cs) | 308 | 20 | 20 |
| [Assets/Script/UI/DamageNumberDisplay.cs](Assets/Script/UI/DamageNumberDisplay.cs) | 138 | 10 | 10 |
| [Assets/Script/UI/DashBar.cs](Assets/Script/UI/DashBar.cs) | 55 | 6 | 6 |
| [Assets/Script/UI/DropdownDismissOnClick.cs](Assets/Script/UI/DropdownDismissOnClick.cs) | 56 | 7 | 7 |
| [Assets/Script/UI/DropdownListOccluder.cs](Assets/Script/UI/DropdownListOccluder.cs) | 131 | 9 | 9 |
| [Assets/Script/UI/DropdownScaleTarget.cs](Assets/Script/UI/DropdownScaleTarget.cs) | 6 | 0 | 0 |
| [Assets/Script/UI/DropdownSelectedOptionVisual.cs](Assets/Script/UI/DropdownSelectedOptionVisual.cs) | 80 | 8 | 8 |
| [Assets/Script/UI/ExpBar.cs](Assets/Script/UI/ExpBar.cs) | 2324 | 46 | 46 |
| [Assets/Script/UI/ExpBarRightEdgeGlow.cs](Assets/Script/UI/ExpBarRightEdgeGlow.cs) | 76 | 4 | 4 |
| [Assets/Script/UI/ExpBubbleFlow.cs](Assets/Script/UI/ExpBubbleFlow.cs) | 745 | 6 | 6 |
| [Assets/Script/UI/ExperienceLevelLabel.cs](Assets/Script/UI/ExperienceLevelLabel.cs) | 53 | 4 | 4 |
| [Assets/Script/UI/FollowTarget.cs](Assets/Script/UI/FollowTarget.cs) | 13 | 1 | 1 |
| [Assets/Script/UI/GameEndScreenController.cs](Assets/Script/UI/GameEndScreenController.cs) | 487 | 25 | 25 |
| [Assets/Script/UI/Hover.cs](Assets/Script/UI/Hover.cs) | 44 | 4 | 4 |
| [Assets/Script/UI/HpBar.cs](Assets/Script/UI/HpBar.cs) | 325 | 20 | 18 |
| [Assets/Script/UI/ICombat.cs](Assets/Script/UI/ICombat.cs) | 11 | 4 | 0 |
| [Assets/Script/UI/LobbyButtonTextAnchor.cs](Assets/Script/UI/LobbyButtonTextAnchor.cs) | 92 | 4 | 4 |
| [Assets/Script/UI/LobbyController.cs](Assets/Script/UI/LobbyController.cs) | 174 | 19 | 17 |
| [Assets/Script/UI/OpenAndClose.cs](Assets/Script/UI/OpenAndClose.cs) | 31 | 2 | 2 |
| [Assets/Script/UI/OptionEvent.cs](Assets/Script/UI/OptionEvent.cs) | 21 | 1 | 1 |
| [Assets/Script/UI/OptionHover.cs](Assets/Script/UI/OptionHover.cs) | 71 | 6 | 6 |
| [Assets/Script/UI/OptionSelect.cs](Assets/Script/UI/OptionSelect.cs) | 58 | 5 | 5 |
| [Assets/Script/UI/ParabolicDottedRoute.cs](Assets/Script/UI/ParabolicDottedRoute.cs) | 96 | 5 | 5 |
| [Assets/Script/UI/PersistentTMPDropdownList.cs](Assets/Script/UI/PersistentTMPDropdownList.cs) | 233 | 10 | 10 |
| [Assets/Script/UI/QuitConfirmationDialog.cs](Assets/Script/UI/QuitConfirmationDialog.cs) | 38 | 3 | 3 |
| [Assets/Script/UI/ResolutionDropdown.cs](Assets/Script/UI/ResolutionDropdown.cs) | 110 | 9 | 9 |
| [Assets/Script/UI/SceneBrightnessController.cs](Assets/Script/UI/SceneBrightnessController.cs) | 95 | 9 | 9 |
| [Assets/Script/UI/ScreenHitFlash.cs](Assets/Script/UI/ScreenHitFlash.cs) | 79 | 5 | 5 |
| [Assets/Script/UI/ScreenModeDropdown.cs](Assets/Script/UI/ScreenModeDropdown.cs) | 146 | 12 | 12 |
| [Assets/Script/UI/SettingsEscapeInput.cs](Assets/Script/UI/SettingsEscapeInput.cs) | 55 | 5 | 5 |
| [Assets/Script/UI/SettingsLayout.cs](Assets/Script/UI/SettingsLayout.cs) | 193 | 9 | 9 |
| [Assets/Script/UI/SettingsOptionRowLayout.cs](Assets/Script/UI/SettingsOptionRowLayout.cs) | 150 | 3 | 3 |
| [Assets/Script/UI/SettingsPause.cs](Assets/Script/UI/SettingsPause.cs) | 37 | 2 | 2 |
| [Assets/Script/UI/SharedCanvasDropdown.cs](Assets/Script/UI/SharedCanvasDropdown.cs) | 94 | 8 | 8 |
| [Assets/Script/UI/SliderInputBounds.cs](Assets/Script/UI/SliderInputBounds.cs) | 46 | 4 | 4 |
| [Assets/Script/UI/SliderPercentText.cs](Assets/Script/UI/SliderPercentText.cs) | 80 | 7 | 7 |
| [Assets/Script/UI/SliderPlusMinus.cs](Assets/Script/UI/SliderPlusMinus.cs) | 129 | 11 | 11 |
| [Assets/Script/UI/SliderStepHold.cs](Assets/Script/UI/SliderStepHold.cs) | 102 | 10 | 10 |
| [Assets/Script/UI/SoundVolumeSlider.cs](Assets/Script/UI/SoundVolumeSlider.cs) | 74 | 2 | 2 |
| [Assets/Script/UI/StagePlanetButton.cs](Assets/Script/UI/StagePlanetButton.cs) | 100 | 11 | 11 |
| [Assets/Script/UI/StagePlanetMenu.cs](Assets/Script/UI/StagePlanetMenu.cs) | 212 | 13 | 13 |
| [Assets/Script/UI/StartupLoading.cs](Assets/Script/UI/StartupLoading.cs) | 245 | 14 | 14 |
| [Assets/Script/UI/SurvivalTimeDisplay.cs](Assets/Script/UI/SurvivalTimeDisplay.cs) | 79 | 4 | 4 |
| [Assets/Script/UI/TokenPortrait.cs](Assets/Script/UI/TokenPortrait.cs) | 70 | 3 | 3 |
| [Assets/Script/UI/UIInitializer.cs](Assets/Script/UI/UIInitializer.cs) | 6 | 0 | 0 |
| [Assets/Script/UI/UiSoundEmitter.cs](Assets/Script/UI/UiSoundEmitter.cs) | 57 | 9 | 7 |
| [Assets/Script/UI/UiSoundEvents.cs](Assets/Script/UI/UiSoundEvents.cs) | 72 | 12 | 12 |
| [Assets/Script/UI/UpgradeAppeared.cs](Assets/Script/UI/UpgradeAppeared.cs) | 90 | 4 | 4 |
| [Assets/Script/UI/UpgradeCombineAvailability.cs](Assets/Script/UI/UpgradeCombineAvailability.cs) | 51 | 5 | 5 |
| [Assets/Script/UI/UpgradeCooldownHud.cs](Assets/Script/UI/UpgradeCooldownHud.cs) | 646 | 26 | 26 |
| [Assets/Script/UI/UpgradeFusionBurst.cs](Assets/Script/UI/UpgradeFusionBurst.cs) | 45 | 1 | 1 |
| [Assets/Script/UI/UpgradeFusionController.cs](Assets/Script/UI/UpgradeFusionController.cs) | 334 | 19 | 15 |
| [Assets/Script/UI/UpgradeHover.cs](Assets/Script/UI/UpgradeHover.cs) | 410 | 15 | 15 |
| [Assets/Script/UI/UpgradeHudRendering.cs](Assets/Script/UI/UpgradeHudRendering.cs) | 75 | 3 | 3 |
| [Assets/Script/Upgrade/Boom.cs](Assets/Script/Upgrade/Boom.cs) | 100 | 5 | 5 |
| [Assets/Script/Upgrade/Burn.cs](Assets/Script/Upgrade/Burn.cs) | 354 | 7 | 7 |
| [Assets/Script/Upgrade/Chain.cs](Assets/Script/Upgrade/Chain.cs) | 147 | 4 | 4 |
| [Assets/Script/Upgrade/DetectUpgrade.cs](Assets/Script/Upgrade/DetectUpgrade.cs) | 415 | 11 | 11 |
| [Assets/Script/Upgrade/DotDamage.cs](Assets/Script/Upgrade/DotDamage.cs) | 391 | 10 | 10 |
| [Assets/Script/Upgrade/FireBall.cs](Assets/Script/Upgrade/FireBall.cs) | 16 | 1 | 1 |
| [Assets/Script/Upgrade/FireStorm.cs](Assets/Script/Upgrade/FireStorm.cs) | 174 | 4 | 4 |
| [Assets/Script/Upgrade/Flooring.cs](Assets/Script/Upgrade/Flooring.cs) | 134 | 8 | 8 |
| [Assets/Script/Upgrade/HeatWave.cs](Assets/Script/Upgrade/HeatWave.cs) | 80 | 3 | 3 |
| [Assets/Script/Upgrade/HomingProjectile.cs](Assets/Script/Upgrade/HomingProjectile.cs) | 217 | 10 | 10 |
| [Assets/Script/Upgrade/LavaField.cs](Assets/Script/Upgrade/LavaField.cs) | 59 | 2 | 2 |
| [Assets/Script/Upgrade/Lightning.cs](Assets/Script/Upgrade/Lightning.cs) | 160 | 9 | 9 |
| [Assets/Script/Upgrade/Misslie.cs](Assets/Script/Upgrade/Misslie.cs) | 56 | 3 | 3 |
| [Assets/Script/Upgrade/MisslieProjectile.cs](Assets/Script/Upgrade/MisslieProjectile.cs) | 325 | 6 | 6 |
| [Assets/Script/Upgrade/Mold.cs](Assets/Script/Upgrade/Mold.cs) | 192 | 6 | 6 |
| [Assets/Script/Upgrade/Orbit.cs](Assets/Script/Upgrade/Orbit.cs) | 373 | 6 | 6 |
| [Assets/Script/Upgrade/Poison.cs](Assets/Script/Upgrade/Poison.cs) | 85 | 6 | 6 |
| [Assets/Script/Upgrade/RottingSpore.cs](Assets/Script/Upgrade/RottingSpore.cs) | 44 | 2 | 2 |
| [Assets/Script/Upgrade/SelectIcon.cs](Assets/Script/Upgrade/SelectIcon.cs) | 26 | 1 | 1 |
| [Assets/Script/Upgrade/SelectUpgrade.cs](Assets/Script/Upgrade/SelectUpgrade.cs) | 985 | 18 | 18 |
| [Assets/Script/Upgrade/Shuriken.cs](Assets/Script/Upgrade/Shuriken.cs) | 15 | 1 | 1 |
| [Assets/Script/Upgrade/Snail.cs](Assets/Script/Upgrade/Snail.cs) | 8 | 0 | 0 |
| [Assets/Script/Upgrade/SporeWarhead.cs](Assets/Script/Upgrade/SporeWarhead.cs) | 56 | 3 | 3 |
| [Assets/Script/Upgrade/UpgradeCombine.cs](Assets/Script/Upgrade/UpgradeCombine.cs) | 60 | 2 | 2 |
| [Assets/Script/Upgrade/UpgradeCombineResult.cs](Assets/Script/Upgrade/UpgradeCombineResult.cs) | 57 | 3 | 3 |
| [Assets/Script/Upgrade/UpgradeFusionRules.cs](Assets/Script/Upgrade/UpgradeFusionRules.cs) | 66 | 5 | 5 |
| [Assets/Script/Upgrade/UpgradeImageSet.cs](Assets/Script/Upgrade/UpgradeImageSet.cs) | 77 | 6 | 6 |
| [Assets/Script/Upgrade/UpgreadeSelectConfirm.cs](Assets/Script/Upgrade/UpgreadeSelectConfirm.cs) | 107 | 3 | 3 |
| [Assets/Script/Vfx/PixelFxEffect.cs](Assets/Script/Vfx/PixelFxEffect.cs) | 31 | 3 | 3 |
| [Packages/com.conquest.polygon-fill/Editor/PolygonFillGraphicEditor.cs](Packages/com.conquest.polygon-fill/Editor/PolygonFillGraphicEditor.cs) | 274 | 7 | 7 |
| [Packages/com.conquest.polygon-fill/Runtime/PolygonFillGraphic.cs](Packages/com.conquest.polygon-fill/Runtime/PolygonFillGraphic.cs) | 431 | 23 | 23 |
| 합계: 191개 | 32,824 | 1,457 | 1,395 |
