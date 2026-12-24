# 0.9.2.1-1 빌드

공식 nightly 0.9.2.1 기반 커밋은 `40032ff080376b316b4f21ad019b046e1f7efad4`입니다.

Web UI를 한 번 빌드하고 같은 소스로 linux-x64, linux-arm64, linux-arm용 자체 포함 패키지를 생성합니다. 각 패키지에 플랫폼별 kepubify 파일을 체크섬 검증 후 포함합니다. 공통 Dockerfile에서 대상 플랫폼에 맞는 패키지를 선택합니다. 텍스트 표지 렌더링에는 librsvg2-bin과 나눔 글꼴을 사용합니다.
