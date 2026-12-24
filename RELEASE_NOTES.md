# Kavita-GDS 0.9.2.1-1

공식 nightly 0.9.2.1 기반입니다. Kobo 동기화와 이미지 관리, 변경 감지 관련 업스트림 변경을 통합했습니다.

- GDS에서 내장 메타데이터 사용을 끈 EPUB도 폴더와 권수로 인식합니다. 누락된 OPF 접두사는 임시 복사본에서 복구합니다.
- 혼합 형식의 증분 스캔에서 기존 파일을 보존하고, 동명 작품의 작가가 다르면 구분합니다.
- SQLite 테이블 재생성 시 기존 한글 검색 데이터와 콘텐츠 수정 시각을 보존합니다.
- 표지 갱신과 독서 중 페이지 수 보정이 동시에 실행될 때 오래된 값이 저장되지 않도록 했습니다.

업그레이드 전 구성 디렉터리와 표지를 백업하세요. 첫 기동에 DB 이전 시간이 필요하며 시작 후 표지 검사가 이어집니다.

## 검증

서버 테스트 4,576건 통과, 21건 제외. EPUB 읽기 순서, OPDS 이어 읽기, 혼합 포맷 증분 스캔, SQLite 이전과 재시작을 검사했습니다. amd64 및 QEMU 기반 arm64와 arm/v7에서 서버와 웹 UI의 HTTP 200 응답을 확인했습니다. ARM 실기기는 확인하지 않았습니다.

## Docker

`docker pull ghcr.io/suikano1304/kavita-gds:0.9.2.1-1`

빌드 소스 [97e7462d9](https://github.com/suikano1304/Kavita-GDS/commit/97e7462d9fa82a4271e89f7dbcd61dd19a86d1c8)

- index `sha256:edde8034e66fa2d0edaee2928c2abf37d40e5fdbb1f4b6b7990db44bde9e253d`
- amd64 `sha256:923abd49e02d346521fe62e4bba2654c3ca3ded3308dd3799a81a69afbf1b127`
- arm64 `sha256:8ef2acab2351817c113fd08bbc115997f6e34eac365df3285a2f248892b82bac`
- arm `sha256:e31bd843bd7a619cbdc2cb093bd452951ecb914a16aa4415a269b1b8b451ab30`
