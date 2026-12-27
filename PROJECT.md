# Hotzone Converter 프로젝트 기록

작업을 시작할 때 먼저 읽고, 끝나면 고칩니다. 기능과 사용법은 [README](README.md), 버전별 내용은 [CHANGELOG](CHANGELOG.md)에 있습니다.

**무엇:** 탐색기에서 끌던 파일을 스페이스 한 번으로 변환하는 Windows 트레이 앱. 명령줄 도구 `hzc`도 들어 있습니다.

## 지금 상태 (2026-12-28 확인)

- 나온 버전은 0.3.0입니다. `main` = `0228d88`.
- 0.4.0(설치 파일, 원판 아이콘)은 `setup-installer`에 있고 초안 PR #6이 열려 있습니다. 아직 합치거나 릴리스하지 않았습니다.
- 0.4.0은 GitHub의 Windows 시험과 노트북 화면 확인을 마쳤습니다. 노트북은 다시 0.3.0을 씁니다.

## 정한 것

- 설치 위치, 변환 중 기다리는 시간, 0.3.0을 강제로 끄지 않는 까닭은 [docs/기록-cloud.md](docs/기록-cloud.md)에 있습니다.
- push, `main` 병합, 릴리스는 Addy가 정합니다.

## 남은 일

- [ ] Addy 최종 검토, 그다음 push·병합·릴리스(태그 `v0.4.0`, zip 두 개)
- [ ] 시안 그림을 찾으면 `preview`와 비교
- [ ] 아직 못 본 화면: 배율 125~200%, 고대비, SmartScreen 경고 등. 목록은 [docs/기록-notebook.md](docs/기록-notebook.md)에 있습니다.
- [ ] 릴리스한 다음 Peddy의 업데이트 버튼(바꿀 곳은 기록-cloud.md)
- [ ] 노트북의 `hotzone-backup`과 0.3.0 폴더는 Addy가 괜찮다고 하면 정리

## 최근 작업

- 2026-12-28 노트북에서 0.4.0 화면 확인: [기록-notebook.md](docs/기록-notebook.md)
- 2026-12-27 클라우드에서 설치 프로그램과 새 아이콘: [기록-cloud.md](docs/기록-cloud.md)
