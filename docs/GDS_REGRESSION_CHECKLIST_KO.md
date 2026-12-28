# Kavita-GDS 배포 전 회귀 검증 체크리스트

작성일: 2026-06-06
정책 갱신: 2026-06-10

이 문서는 새 upstream Kavita 버전으로 포팅하거나 새 GHCR 이미지를 배포하기 전에 반복해야 하는 공개용 회귀 검증 체크리스트다. 실제 작품명, raw id, media path가 필요한 상세 매트릭스는 공개 저장소 밖의 로컬 운영 문서에만 보관한다.

## 기본 배포 gate

배포 전 기본값은 로컬 회귀 매트릭스의 모든 issue class를 판정하는 것이다. "몇 개 샘플만 확인"은 빠른 smoke에만 허용하고, release 또는 production 반영 전에는 로컬 매트릭스의 각 issue class를 `PASS`, `SOURCE/DB DEBT`, `FUTURE POLICY`, `NOT RETESTED WITH REASON`, `FAIL` 중 하나로 분류한다.

- `FAIL`은 release/production 반영을 막는다.
- `NOT RETESTED WITH REASON`은 이유와 재검증 조건을 기록해야 하며, 무기한 PASS처럼 취급하지 않는다.
- source-only 문제도 server가 Fatal/SQLite/database-lock 없이 reader/API/scan 경로를 견디는지 확인한다.
- 새 upstream 버전으로 포팅할 때는 official upstream base 위에 하나의 GDS patch stack을 얹은 형태인지 확인한다. 이전 GDS 릴리스를 장기 base로 삼아 upstream 변경을 부분 복사하는 방식은 release gate를 통과한 것으로 보지 않는다.
- 이번 release 검증 중 새롭게 발견된 code-fixable 회귀나 current-version failure는 기본적으로 차후 릴리즈로 미루지 않는다. 로컬 매트릭스에 기록하고, 필요한 경우 공개 체크리스트에는 익명화된 issue class만 추가한 뒤, 현재 release candidate에 패치하고 재검증한다.
- `FUTURE POLICY`는 명시적인 제품/정책 결정 항목에만 사용한다. correctness, crash, reader/API, scan, cache, SQLite, startup, health, operational stability failure는 현재 candidate에서 수정/검증하거나 `FAIL` release blocker로 남긴다.
- 새 버전마다 공개 저장소 밖의 로컬 감사 문서에 상태표를 남긴다.

상태표 최소 컬럼:

```text
issue class | previous status | current version result | validation method | blocker | follow-up action
```

## 필수 회귀 영역

배포 전에는 최소한 아래 유형을 `kavita-test`에서 확인한다.

- GDS EPUB page-count: `1/1`로 고정되던 EPUB이 `book-info` 진입 후 실제 page count로 보정되는지 확인.
- duplicate EPUB manifest: duplicate item id 또는 duplicate `href + media-type` EPUB이 `book-info`, TOC, page, resource fetch에서 실패하지 않는지 확인.
- missing NAV EPUB: EPUB3 NAV item이 없어도 fallback TOC/page 경로가 정상 응답하는지 확인.
- cover-only EPUB: 원본에 본문 XHTML이 없는 파일은 reader 실패가 아니라 source-file 한계로 분류되는지 확인.
- single-spine TOC EPUB: 하나의 XHTML spine 안에 여러 TOC anchor가 있을 때 backend virtual pages가 유지되는지 확인.
- TXT pagination: 긴 TXT와 사용자 보고 TXT fixture가 첫 page와 마지막 page 모두 정상 응답하는지 확인.
- ZIP/CBZ reader: `chapter-info`, file dimensions, image, thumbnail, negative page clamp가 정상인지 확인.
- WebUI unnamed metadata filter default: metadata filter에서 smart filter 이름을 비운 상태로 정렬/필터를 저장하면 현재 route의 기본 filter로 저장되고, 같은 route 재진입 시 해당 기본값이 적용되는지 확인한다. 이름을 입력한 smart filter 저장 동작은 기존처럼 유지되어야 한다.
- PDF reader: raw PDF serving과 extracted image rendering이 모두 정상인지 확인.
- cover fallback: folder/YAML/TXT/ZIP-CBZ first-page cover fallback이 source media mount에 쓰지 않고 config cover storage만 사용하는지 확인.
- TXT YAML cover precedence/refresh: TXT-only 신규 import에서 `kavita.yaml`의 file-level base64 cover가 title fallback cover보다 우선되는지, 기존 TXT title cover가 있는 상태에서도 강제 refresh로 실제 교체되는지 확인.
- mixed EPUB+TXT representative cover: 같은 normalized series 안에 TXT와 EPUB이 함께 있을 때 TXT title fallback이 EPUB/YAML/media cover를 대표 series/volume cover에서 밀어내지 않는지 확인. chapter cover는 각 source file 기준으로 유지되고, series cover와 volume cover는 folder/YAML/media cover를 TXT title fallback보다 우선해야 한다.
- cover update WebUI cache: cover refresh 또는 series scan 후 backend 대표 cover가 바뀌었을 때 home/list/detail view가 고정 이미지 URL의 stale browser cache를 재사용하지 않는지 확인한다. cover image URL은 갱신 event 이후 cache-buster를 포함해야 하며, cover endpoints는 no-cache headers를 반환해야 한다.
- valid EPUB cover extraction: OPF/spine과 cover asset이 정상인 EPUB chapter에서 chapter cover가 비어 있지 않고 representative cover 후보로 사용되는지 확인.
- malformed-but-readable EPUB tolerance: 0-byte가 아닌 EPUB의 OPF manifest/spine/cover resource 이상이 scan 전체 실패나 server exception으로 번지지 않고 source issue 또는 tolerant fallback으로 분류되는지 확인.
- large book-category scan warnings: 대형 책 카테고리 scan 후 `Unable to determine page count`, EPUB manifest, PDF parse warning을 샘플링해 source defect와 reader/parser regression을 구분하는지 확인.
- mixed-root series scan safety: 여러 library/root/category의 파일이 한 series에 붙은 경우 `/api/series/scan`이 상위 category root를 광범위하게 재귀 스캔하지 않는지 확인한다. 실제 기존 file parent directories만 scan root로 사용하고, library root는 targeted scan root로 쓰지 않아야 한다.
- GDS mixed-format scan batching: 기존 GDS series에 TXT/EPUB/PDF/archive 파일이 함께 붙어 있는 경우 format이 다르다는 이유로 parsed groups 일부가 누락되지 않는지 확인한다.
- series scan completion logging: targeted series scan이 file scan/update 후 `scan work completed`와 post-scan cleanup enqueue 로그를 즉시 남기고, abandoned metadata cleanup이 다음 scan을 막지 않는지 확인한다.
- bulk cover normalization safety: 운영 또는 production-clone에서 stale representative cover를 대량 정규화할 때는 WebUI health latency gate, 작은 batch size, scan completion log 대기를 적용한다. 연속 series scan 후 .NET ThreadPool CPU가 해소되지 않거나 home/list API가 초 단위로 느려지면 즉시 중단하고 원인을 기록한다.
- mixed-format series: 같은 작품 폴더의 ZIP/EPUB/TXT/PDF가 format별 별도 series로 갈라지지 않는지 확인.
- word-count mixed files: EPUB-format series 안의 PDF/TXT 파일이 EPUB word-count 경로로 열리지 않는지 확인.
- loose web-novel images: cover/capture loose `.jpg`가 bogus series로 ingest되지 않는지 확인.
- malformed sidecar YAML: broken `kavita.yaml`이 media import 전체를 막지 않는지 확인.
- GDS scan memory: file discovery와 post-scan DB/cover/word-count 단계에서 OOM/restart가 없는지 확인.
- GDS targeted ScanSeries follow-up work: GDS 시리즈 단위 스캔 후 word-count 분석과 전역 metadata/cache cleanup이 실행되지 않고, series-local cleanup만 남는지 확인.
- release documentation sync: GHCR/GitHub Release publish 후 `README.md`, `docs/USAGE_KO.md`, `docs/BUILD_NOTES_KO.md`, `docs/NEXT_RELEASE_CHECKLIST_KO.md`, compose 예시, `RELEASE_NOTES.md`, `docs/CHANGELOG_KO.md`의 current version, pull 예시, digest, platform list가 모두 같은 릴리스 태그를 가리키는지 확인한다. GitHub Release tag도 최종 문서 커밋을 가리켜야 한다.
- Web UI production bundle: runtime `.js/.html/.css`에 `localhost:5000`, `:5000/api`, Angular development-mode 문자열이 없는지 확인.
- ARM runtime: `linux/arm64`와 `linux/arm/v7`가 pushed GHCR image에서 `/api/health` 200에 도달하는지 확인. qemu startup은 Docker healthcheck보다 느릴 수 있으므로 `/api/health` 200을 우선 판정하고 Docker health는 참고값으로 기록한다.

## 표준 실행 절차

1. 로컬 회귀 매트릭스, 최신 로컬 full-matrix audit, 이 공개 체크리스트를 읽고 시작 로그에 문서 목록을 남긴다.
2. official upstream base ref/commit과 fork patch stack head commit을 기록한다.
3. patch-stack summary/privacy scan을 실행하고, export/apply self-test가 같은 base에서 tree equality `PASS`를 내는지 확인한다.
4. unit/service tests를 먼저 실행한다.
5. 운영 `kavita`는 건드리지 않는다.
6. `kavita-test`만 새 이미지로 재생성한다.
7. production DB clone과 원본 GDS 상대 폴더 구조를 보존한 copied fixture를 사용한다.
8. GDS fixture와 source mount는 read-only bind로 유지한다.
9. extended verifier와 로컬 매트릭스 issue class별 상태표를 실행/작성한다.
10. 운영 targeted validation은 필요한 항목만 수행한다.
11. 운영 broad scan/full verifier는 CPU, health, WebUI, Plex/Jellyfin, host I/O gate를 통과하고 필요성이 있을 때만 수행한다.
12. `linux/arm64`와 `linux/arm/v7` smoke test를 실행한다.
13. GHCR version tag와 `latest` manifest를 확인한다.
14. `kavita-test`, ARM smoke containers, BuildKit을 정지한다.
15. 결과를 release notes와 검증 기록에 남긴다.

CT101에서 별도 Docker daemon으로 smoke test할 때 data-root와 socket 분리만으로는 충분하지 않습니다. 운영 daemon과 같은 network namespace에서 `docker0`를 공유하지 마세요. 기본 검증 경로는 datapool의 DB clone과 후보 바이너리를 별도 포트에서 직접 실행하는 방식이며, 별도 daemon이 필요하면 고유 bridge를 가진 독립 network namespace를 사용해야 합니다.

## Upstream Base + GDS Patch Stack Gate

새 upstream 버전으로 올릴 때는 다음을 release blocker로 취급한다.

- source branch가 official upstream base에서 시작되었고, GDS 변경이 fork-only patch stack으로만 올라가 있는지 확인한다.
- upstream scanner/auth/migration/reader/UI 변경은 기본적으로 보존하고, GDS 회귀 매트릭스가 요구하는 동작만 override한다.
- patch-stack helper self-test가 export, apply, public-doc privacy scan, same-base tree equality를 통과해야 한다.
- architecture별 차이는 source patch가 아니라 RID package와 Docker `TARGETPLATFORM` 선택으로만 처리한다.
- 어떤 architecture도 `/api/health` runtime smoke가 통과하기 전에는 GHCR version/latest manifest에 포함하지 않는다.

## Extended Verifier

release image 검증 예:

```bash
pct push 101 /path/to/verify-0907-gds-extended.sh /tmp/verify-gds-extended.sh
pct exec 101 -- bash -lc 'chmod +x /tmp/verify-gds-extended.sh && EXPECTED_IMAGE=ghcr.io/suikano1304/kavita-gds:<version> EXPECTED_VERSION=<official-version> /tmp/verify-gds-extended.sh'
```

PASS 기준:

- container health `healthy`
- expected image/version 일치
- SQLite integrity before/after `ok`
- GDS bind가 read-only
- health/version API HTTP 200
- representative cover API HTTP 200
- TXT, archive, EPUB, PDF sections 전부 PASS
- repeated cache hits HTTP 200
- recent MediaError count 0
- 새 404/500/Fatal/SQLite/database-lock/disk I/O 로그 없음

## Cover Regression Fixture

GDS cover refactor 또는 cover fallback을 건드린 릴리스에서는 local fixture 기반 cover regression을 별도로 반복 실행한다.

```bash
pct push 101 /path/to/prepare-cover-regression-test-config.sh /tmp/prepare-cover-regression-test-config.sh
pct push 101 /path/to/validate-cover-regression-fixture.py /tmp/validate-cover-regression-fixture.py
pct push 101 /path/to/run-cover-regression-validation-gated.sh /tmp/run-cover-regression-validation-gated.sh
pct exec 101 -- bash -lc 'IMAGE=ghcr.io/suikano1304/kavita-gds:<version> SQLITE_IMAGE=ghcr.io/suikano1304/kavita-gds:<version> MAX_IO_FULL_AVG10=8 PASSES=2 bash /tmp/run-cover-regression-validation-gated.sh'
```

PASS 기준:

- fixture library가 원본 GDS 상대 폴더 구조와 sidecar 배치를 보존한다.
- local cover regression library가 2회 force scan을 통과한다.
- YAML base64 cover가 적용되어야 하는 샘플은 cover reference와 cover API bytes가 존재한다.
- `cover: TEXT` 또는 invalid base64 샘플은 TXT title fallback으로 분류된다.
- mixed EPUB+TXT 샘플은 media/YAML cover가 TXT title fallback보다 representative cover에서 우선된다.
- duplicate broken/valid EPUB row 샘플은 첫 DB row가 0-byte 또는 `Pages=0`이어도 reader/cache가 non-zero, non-empty EPUB row를 선택한다.
- cover update 후 같은 entity의 image API URL 또는 응답 헤더가 stale browser cache를 막고, home/list view가 refresh 전 cover bytes로 되돌아가지 않는다.
- mixed-root copied fixture 또는 production-clone test는 실제 file directory roots만 스캔하고 broad category/library root로 확장되지 않는다.
- GDS targeted series scan 로그에 word-count skip과 global post-scan cleanup skip이 남고, `WordCountAnalyzerService` 후속 로그가 없어야 한다.
- GDS targeted series scan 완료 후 30초 이상 container CPU와 `/api/health`를 확인해 ThreadPool CPU spin이 없어야 한다.
- GDS filename completion markers such as `(완결)`, `(완)`, and `(完)` set completed publication metadata after scan or controlled backfill, while ordinary title text containing completion-like words does not.
- Default-sorted card-list JumpBar keys scroll the virtualized list; JumpBar remains disabled for actual non-default/custom sort states.
- Korean locale labels must distinguish `Completed` from `Ended` without rendering `Ended` as missing/lost data.
- release publication consistency check: GHCR image push만으로 릴리스를 완료 처리하지 않는다. `README.md`, `RELEASE_NOTES.md`, changelog, usage/build docs의 version/digest/platform 표기가 모두 새 release tag와 일치해야 하며, `git ls-remote --tags origin <release-tag>`, `gh release view <release-tag>`, `gh release view`, `docker buildx imagetools inspect ghcr.io/suikano1304/kavita-gds:<version>`, `docker buildx imagetools inspect ghcr.io/suikano1304/kavita-gds:latest`가 모두 같은 release version과 expected manifest digest를 가리켜야 한다.
- 0-byte EPUB, malformed EPUB, 본문/cover source가 없는 샘플은 expected source-data issue로만 남고 server exception으로 실패하지 않는다.
- SQLite `quick_check`가 `ok`다.

## ARM Smoke

필요 시 binfmt를 등록한다.

```bash
pct exec 101 -- docker run --rm --privileged tonistiigi/binfmt --install arm64,arm
```

`linux/arm64`와 `linux/arm/v7`를 각각 `--platform`으로 기동하고 `/api/health` 200을 확인한다. qemu startup은 수 분 걸릴 수 있고 Docker healthcheck가 먼저 `starting` 또는 `unhealthy`를 찍을 수 있으므로 최종 `/api/health` 200과 container exit 여부를 함께 기록한다.

## Manifest Check

```bash
pct exec 101 -- docker buildx imagetools inspect ghcr.io/suikano1304/kavita-gds:<version>
pct exec 101 -- docker buildx imagetools inspect ghcr.io/suikano1304/kavita-gds:latest
```

PASS 기준:

- version tag와 `latest`가 같은 multi-arch digest를 가리킨다.
- `linux/amd64`, `linux/arm64`, `linux/arm/v7` manifest가 모두 있다.
- ARM manifest는 ARM smoke test에서 `/api/health` 200을 확인한 뒤에만 publish manifest에 포함한다.

## 로컬 상세 매트릭스

실제 작품명, raw id, media path, fixture path가 필요한 경우 공개 저장소 밖의 로컬 상세 매트릭스를 확인한다. 이 로컬 문서는 공개 GitHub 문서에 복사하지 않는다.

## 0.9.0.12-5 추가 회귀 체크

- 대형 GDS broad scan에서 파일/디렉터리 열거 후에도 RSS가 계속 증가해 OOM에 접근하지 않는지 확인한다.
- 큰 `kavita.yaml`/`kavita.yml` sidecar가 있어도 필요한 metadata/page hint만 읽고 scan이 완료되는지 확인한다.
- metadata가 비어 있거나 일부만 있는 sidecar가 매 scan마다 재처리 대상으로 반복 분류되지 않는지 확인한다.
- mixed-format GDS series가 대표 format 차이 때문에 매 scan마다 fingerprint miss를 일으키지 않는지 확인한다.
- no-change GDS scan 완료 후 post-scan cleanup CPU tail 없이 idle 상태로 돌아오는지 확인한다.
- 한국어 `N부 M권` 형태의 part/volume 구성이 같은 `01권`으로 합쳐지지 않는지 확인한다.
- 외부에서 파일을 다른 library root로 이동한 뒤 source/destination scan을 수행하면 이전 경로를 가리키는 검색 중복 series가 남지 않고, 새 series의 reader API가 HTTP 200을 반환하는지 확인한다.

## 0.9.1.4 포팅 추가 회귀 항목

- 시리즈 설명의 문자 그대로인 `\n`·`\r\n`, 실제 개행, YAML `|`·`>` 및 빈 문단이 올바르게 표시되는지 확인한다. 기존 DB 설명은 재스캔 없이 표시되어야 하고 HTML 정화는 유지되어야 한다.
- 큰 표지 payload가 있는 sidecar도 metadata만 제한된 크기로 해석하고, 잘못된 Base64 표지는 거부해야 한다.
- 시리즈 이름 변경 후 GDS scan cleanup이 원래 이름·현지화 이름으로 같은 시리즈를 유지하는지 확인한다.
- UTC 읽기 기록 집계가 로컬 날짜 경계(+09:00/-07:00)에서 세션을 누락하지 않는지 확인한다.
- 기존 Android 게임패드 snapshot 갱신 및 EPUB 상·하 스크롤 패치를 유지하고 새 UI에서 검증한다.

### 라이브러리 공급자 검증

- GDS와 Book 라이브러리는 외부 메타데이터 공급자 없이 생성·설정 저장할 수 있어야 합니다.
- 공급자를 지원하는 다른 라이브러리 유형은 유효성 검증을 유지해야 합니다.

### 기존 DB의 수동 마이그레이션

- 기존 GDS 라이브러리가 포함된 DB로 실제 서버를 기동해 공급자 기본값 마이그레이션이 완료되는지 확인합니다.
- EF 스키마 마이그레이션만으로 기동 검증을 대체하지 않습니다. 재실행 시 이력 중복과 외부 메타데이터 매칭 자동 활성화가 없어야 합니다.

- [ ] `scan-folder` API: 상위 FolderPath가 같은 두 작품에서 원래 요청 경로를 보존하고 요청한 작품만 스캔한다. 미일치 시 AbortOnNoSeriesMatch 설정과 기존 폴더 감시 동작을 유지한다.

### OPDS·프로필·폰트 회귀 검증

- [ ] 챕터·읽기 목록 acquisition을 표지보다 먼저 제공하고 실제 응답의 MIME·파일명·페이지 수와 일치시킨다. 합본 생성 전 크기는 미확정으로 표시한다.
- [ ] CBZ는 표준 MIME과 `.zip` acquisition 별칭, `.cbz` 저장 파일명을 제공한다. 기존 URL 및 EPUB/TXT/PDF 다운로드도 유지한다.
- [ ] 여러 원본 압축파일·낱장 이미지의 전체 바이트와 자연정렬을 검증한다. 동시 다운로드와 Range 요청에서도 완성된 동일 파일을 반환하고 임시 파일을 정리한다.
- [ ] Panels 여부와 진행률 저장 허용의 네 조합을 DB로 확인한다. 다른 사용자의 진행률은 바뀌지 않는다.
- [ ] 두 계정·두 기기에서 자동 저장, 연결 프로필, 라이브러리, 기본값 우선순위를 확인한다. 타인 프로필·기기 ID의 조회/변경/삭제/연결 요청은 거부한다.
- [ ] 이미지 맞춤을 명시적으로 바꾼 경우 자동·상위 저장과 재열기에 반영한다. 초기화나 읽기 모드 변경만으로 기존 Automatic을 덮어쓰지 않는다.
- [ ] 로그아웃·계정 전환 시 이전 계정의 화면 상태와 지연 저장 요청을 폐기한다.
- [ ] EPUB의 중첩 요소와 inline `!important`에도 선택 폰트를 적용한다. 기본값은 원래 선언과 우선순위를 복원한다. 본문 밖 스타일은 보존한다.
- [ ] 한글 지원 기본/업로드 폰트로 EPUB·TXT의 실제 glyph, 챕터 이동·재열기·폰트 로딩 후 위치 보존을 확인한다.
- [ ] 스캔 완료 캐시 정리가 본문 읽기와 겹쳐도 원본이 남아 있으면 캐시 재생성으로 EPUB/TXT 본문을 반환한다. 지속적인 I/O 오류는 무한 재시도하지 않는다.
- [ ] 서버 테스트 외에 실제 Angular→API→DB→재열기와 두 Android OPDS 앱의 내부/HTTPS 다운로드·스트리밍·회전 검증을 완료한 뒤 배포한다.

## OPDS successor preparation and user settings

- Actual OPDS image responses may prepare exactly one accessible successor using web-reader ordering and the shared extraction lock. Catalogue requests must not extract media or enqueue successor chains.
- Test with both volumes absent from the media cache: cold current-volume read, bounded wait for I/O pressure to settle, successor preparation, and first client request for the successor. Distinguish server response latency from client rendering latency.
- Prefer the reader's cgroup-v2 I/O pressure; fall back to host PSI where unavailable. Verify container namespace paths, disk headroom, persistent-pressure retry bounds, cancellation, permission revalidation, and deduplication. Never bypass load protection in release acceptance tests.
- Prefetch alone must not create reading progress or modify reading profiles. Explicit page requests retain the documented Panels/saveProgress behavior.
- Administrator user edits must allow role/library updates with unchanged legacy blank or malformed email, reject newly entered invalid email, and recover the save button after API failure.
- Non-administrator settings must match server permissions: Read Only blocks language/profile/age edits; permitted accounts retain settings after re-login, and existing OPDS keys continue to work after role changes. Confirm foreign profile/device IDs are denied without DB mutation.

## OPDS progress and continuation regression

- OPDS library feeds default to latest content modification first, with stable ID ties across pagination and real modification timestamps in Atom entries. Volume/chapter lists retain reading order.
- Series, volume and reading-list acquisition entries have unique identities and canonical order. Continue-reading shortcuts are navigation links to a forward-only suffix, never duplicate acquisitions; exhausted sequences are empty and absent from On Deck. Verify both direct catalogue and On Deck entry paths, including reading-list pagination.
- PSE image indexes are zero-based while saved lastRead is one-based: first image saves 1 and final image saves N. Reject out-of-range requests, retain UTC progress timestamps, never regress progress on neighbour/prefetch requests, and derive chapter ownership from stored identity. Feed responses must not reuse stale shared caches.

- Reopening a completed streamed chapter must preserve its saved completion and modification time when neighbouring image requests arrive backwards or concurrently. Image retrieval must not create reading-session activity; Panels and `saveProgress=false` remain excluded from progress writes.
- Web and OPDS continuation must follow the furthest chapter with progress. Earlier incomplete chapters or newer manual edits must not pull the recommendation backwards. At 90%, recommend the next chapter without rewriting the stored position or exact completion; at the end, omit OPDS continuation and safely handle HTTP 204 in the web client.
- Explicit web rewind, unread status and direct rereading must remain available. Verify two users' records independently, live OPDS client reopening, and scoped restoration of all test-induced reading-state changes.

## EPUB·압축 캐시·웹 다운로드 통합 회귀

- EPUB 2/3의 존재하지 않는 선택적 NCX 링크만 제외하고 유효한 목차와 본문을 보존한다. 선언된 EPUB 3 nav 리소스가 없어도 정상 spine에서 대체 목차를 만든다.
- 표지 메타데이터가 XHTML을 가리키면 실제 이미지 참조를 해석한다. 선택적 표지/목차 실패와 실제 본문 부재를 구분한다.
- 중복 manifest/spine의 모든 본문 발생을 보존하며 페이지 수, 페이지 인덱스와 목차가 같은 순서를 사용한다. 일반 링크는 첫 발생으로 연결한다.
- 중첩된 단일 본문을 실제 앵커 경계로 나누고 상위 태그, 첫 장 이전 내용, 각 장의 고유 본문이 보존되는지 검사한다.
- 상대·퍼센트 인코딩·대소문자 경로를 실제 ZIP 항목으로 해석한다. CSS import와 이미지·폰트 URL의 전체 `file` 쿼리 값을 한 번 인코딩한다.
- 기존 0페이지 메타데이터를 1페이지 및 다중 페이지로 자동 갱신한다. 선택한 파일과 관련 합계만 변경하고 동시/반복 요청으로 합계가 중복 증가하지 않아야 한다.
- Windows에서 실패한 EPUB 열기의 파일 핸들이 닫히는지 확인한다. 같은 원본 버전의 검증된 보정본은 공유하고, 원본 변경과 사용 중 정리에서도 활성 독자를 보존한다.
- 실제 이미지로 중복 ZIP 경로, 루트/하위 폴더 충돌, 자연정렬 키 동률을 검증한다. 모든 항목을 보존하고 동률에는 ZIP 등장 순서를 유지한다.
- 여러 압축파일과 낱장 이미지가 섞인 챕터에서 입력 순서 양쪽을 시험한다. 웹 페이지와 OPDS의 이미지 수·순서·해시가 일치해야 한다.
- 추출 완료 표식은 검증 후에만 게시한다. 중간 실패, 손실된 캐시 페이지, 연결 파일 목록 변경, 취소와 디스크 부족 후 부분 캐시를 재사용하지 않는다.
- 웹 다운로드는 요청별 파일을 만들고 전체 원본을 보존한다. 원본 변경 후 재다운로드, 동시 요청, 취소, 정확한 Range 바이트와 실패 시 정리를 확인한다.
- 시리즈·권·외전·소수 권·복수 파일의 다운로드 이름은 메타데이터로 만든다. Windows 금지문자, 예약 이름, 후행 점/공백과 대소문자 무시 충돌을 처리한다.
- 처리 파일 수에 따라 준비 진행률을 증가시키고 ZIP 완성 전 완료를 알리지 않는다. 실패 요청은 완료 이벤트를 보내지 않는다.
- 캐시 정리와 EPUB 이미지·폰트 요청을 경쟁시킨다. 캐시 소실만 한 번 재시도하고 원본 부재나 지속 오류에는 무한 재시도하지 않는다.
- 메서드 테스트에 더해 격리 DB의 API→Angular→재열기, Linux 경로/오류 처리와 배포할 각 아키텍처를 확인한다. 기존 사용자 완료 상태·책갈피·프로필은 보존한다.
- 북마크·로그 ZIP도 응답 종료·취소 후 요청별 임시 파일을 정리한다. 작성 중인 로그는 시작 시점의 길이로 제한해 스냅샷을 만든다.
- 선택적 외부 메타데이터 ID가 없는 북마크 조회 결과를 그대로 다운로드 요청으로 보낼 수 있어야 한다. 빈 북마크 선택은 정상적인 400 응답으로 처리한다.
- 느린 표지 생성 작업과 리더의 페이지 수 보정을 경쟁시킨다. 표지 저장이 오래된 페이지 수를 덮어쓰지 않아야 하며, 파일 수만 보정되고 챕터 합계가 0/1로 남은 상태도 관련 합계를 한 번만 갱신해 복구한다.

- OPDS progress symbols must follow the chapter/list title, so title-sorting clients keep volume order as progress changes. Verify a completed fourth volume still recommends a partially read fifth, not the sixth. Apply the same access/age eligibility when selecting reading-list continuation and rendering its items.

## 0.9.2 스키마 이전과 파일 보존

- 이전 버전 DB에서 업그레이드하고 재시작한 뒤 한글 검색 열, GDS 변경 감지 값, 파일 생성 시각, 진행 기록과 서재 권한을 이전 값과 비교한다.
- 폴더명과 파일명이 같은 EPUB, 연도 접미사, 소수 권수, 저자가 다른 동명 작품과 잘못된 단일 페이지 힌트를 확인한다.
- 선언되지 않은 OPF 속성 접두사는 복사본에서만 보정하고 다른 XML 오류는 숨기지 않는다.
- 기존 TXT를 그대로 둔 채 다른 경로의 EPUB을 추가하고 두 파일 및 기존 독서 기록의 보존을 확인한다.
- 표지 이전 후 이미지 참조, 텍스트 표지 생성과 실제 응답을 확인한다.

- EPUB, TXT, PDF 및 압축 만화의 빈 캐시에서 첫 열기와 재열기를 확인한다. 임시 폴더를 게시한 뒤 같은 파일을 다시 추출하지 않는다.

- 혼합 포맷에서 생성 제목 표지가 먼저 있어도 같은 장과 다른 장의 실제 표지를 우선한다. 잠금과 업로드는 보존한다.

- 장이 공유 중인 이전 버전 표지 파일을 이동하지 않는다. 대표 표지와 장 표지의 실제 파일 및 HTTP 응답을 각각 대조한다.

## GDS 압축파일 등록과 표지 대기열

- 대량 회차의 등록 완료가 표지 전체 완료를 기다리지 않는지 확인한다.
- 정상 압축과 빈 압축을 함께 등록하고 대표 표지, 나머지 장 표지, 오류 수를 비교한다.
- 대기 중 재시작, 중복 등록, 지연 재시도, 표지 갱신 중 독서 페이지 수정, 혼합 포맷을 검사한다.

- GDS에서 첫 표지의 JPEG 디코딩이 실패해도 다음 정상 회차를 대표 이미지로 선택하는지 확인합니다.

- 기본 프로필 누락 시 읽기 진입과 저장, GDS 웹툰의 한두 장 회차 세로 스크롤, 기기별 명시적 설정 우선 및 일반 라이브러리 격리를 확인합니다.
