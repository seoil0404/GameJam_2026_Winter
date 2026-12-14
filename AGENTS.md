# 작업 원칙

-   Blender MCP, Unity MCP, Blender Python API, Unity Editor API 및 파일
    시스템을 작업 특성에 따라 적절히 활용한다.
-   에디터 상태 확인, 실시간 조작 및 결과 검증에는 MCP를 우선 활용한다.
-   복잡하거나 반복적인 작업은 스크립트 및 일괄 실행을 활용하여 도구
    호출을 최소화한다.
-   복잡한 작업은 계획을 수립한 후 단계적으로 진행한다.
-   명시되지 않은 구현 세부사항은 합리적으로 판단한다.

# 에셋 제작

-   3D 에셋은 별도의 지시가 없는 한 Blender 모델링부터 Unity Prefab
    제작까지 완료한다.
-   수정 가능한 Blender 원본은 Assets 외부에 보존한다.
-   Blender와 Unity 간 호환되지 않는 요소는 Bake하거나 Unity에서 직접
    구현한다.
-   프로젝트의 Render Pipeline과 기존 에셋 구조를 준수한다.
-   기존 시스템과 리소스를 우선적으로 활용한다.

# 제한사항

-   요청과 관련 없는 파일 및 프로젝트 설정을 변경하지 않는다.
-   기존 에셋을 임의로 삭제하지 않는다.
-   외부 패키지를 임의로 설치하지 않는다.
-   별도의 지시가 없다면 코드에 주석을 작성하지 않는다.
-   불필요한 분석, 도구 호출, 반복 작업 및 과도한 설계를 지양한다.

# 검증 및 보고

-   작업 규모에 맞는 수준으로 결과물을 검증한다.
-   시각적 결과물은 가능한 경우 Unity에서 직접 확인한다.
-   발견된 주요 문제를 수정한다.
-   결과물의 경로, 구현 사항, 검증 결과 및 남은 문제를 간결하게
    보고한다.
-   MCP 연결 실패 시 적절한 대체 방법을 활용하고 이를 보고한다.
-   수행하지 않은 작업을 완료했다고 보고하지 않는다.
<!-- UNITY CODE ASSIST INSTRUCTIONS START -->
- Project name: GameJam_2026_Winter
- Unity version: Unity 6000.7.0f1
- Active game object:
  - Name: Player.Root
  - Tag: Untagged
  - Layer: Default
<!-- UNITY CODE ASSIST INSTRUCTIONS END -->