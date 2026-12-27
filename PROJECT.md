# Hotzone Converter 프로젝트 기록

작업을 시작할 때 먼저 읽고, 끝나면 고칩니다. 기능과 사용법은 [README](README.md), 버전별 내용은 [CHANGELOG](CHANGELOG.md)에 있습니다.

**무엇:** 탐색기에서 끌던 파일을 스페이스 한 번으로 변환하는 Windows 트레이 앱. 명령줄 도구 `hzc`도 들어 있습니다.

## 지금 상태 (2026-12-28 확인)

- 나온 버전은 0.4.0입니다(설치 파일, 원판 아이콘). 태그 `v0.4.0` = `16a8a54`, 공개 저장소입니다.
- 노트북에는 릴리스에서 받은 0.4.0이 설치돼 있습니다. 설정과 작업 기록은 0.3.0에서 이어졌습니다.

## 정한 것

- 설치 위치, 변환 중 기다리는 시간, 0.3.0을 강제로 끄지 않는 까닭은 [docs/기록-cloud.md](docs/기록-cloud.md)에 있습니다.
- push, `main` 병합, 릴리스는 Addy가 정합니다.
- GitHub의 Merge 버튼은 쓰지 않습니다. 커밋에 개인 메일이 들어갑니다. `main`이 앞서 있지 않을 때 `git push origin <브랜치>:main`으로 올리고, 강제 push는 하지 않습니다.
- 커밋과 태그의 메일은 GitHub noreply 주소만 씁니다. 새로 받은 폴더에서는 `git config --local user.email`부터 정합니다.
- 릴리스 순서: PR의 CI 통과 → `hotzone-setup`의 zip 두 개 확인 → `main` → 태그 → 초안 릴리스에 zip과 `docs/release-notes/`의 글 → 공개 → 로그인하지 않고 받아 SHA-256 비교.

## 남은 일

- [ ] 시안 그림을 찾으면 `preview`와 비교
- [ ] 아직 못 본 화면: 배율 125~200%, 고대비, SmartScreen 경고 등. 목록은 [docs/기록-notebook.md](docs/기록-notebook.md)에 있습니다.
- [ ] Peddy의 업데이트 버튼으로 이 앱이 업데이트되는지 보기(바꿀 곳은 기록-cloud.md)
- [ ] 노트북의 `hotzone-backup`과 0.3.0 폴더는 Addy가 괜찮다고 하면 정리

## 최근 작업

- 2026-12-28 0.4.0 릴리스. 받은 zip의 SHA-256이 CI의 것과 같았고, 노트북에 설치했습니다.
- 2026-12-28 노트북에서 0.4.0 화면 확인: [기록-notebook.md](docs/기록-notebook.md)
- 2026-12-27 클라우드에서 설치 프로그램과 새 아이콘: [기록-cloud.md](docs/기록-cloud.md)
