# Unity Force Shield VFX — Setup Guide

Three.js `flow-shield-effect` → Unity URP HLSL 변환본

---

## 📁 파일 구조

```
UnityForceShield/
├── Shaders/
│   └── ForceShield.shader          ← HLSL 셰이더 (GLSL 완전 이식)
├── Scripts/
│   ├── ForceShieldController.cs    ← 메인 컨트롤러 (C#)
│   └── ShieldHitDetector.cs        ← 히트 감지 예제
└── README.md
```

---

## ⚙️ Unity 세팅 순서

### 1. 파일 임포트
```
Assets/ForceShield/Shaders/ForceShield.shader
Assets/ForceShield/Scripts/ForceShieldController.cs
Assets/ForceShield/Scripts/ShieldHitDetector.cs
```

### 2. Material 생성
- `Project 창` → 우클릭 → `Create > Material`
- 이름: `ForceShieldMat`
- Shader: `Custom/ForceShield` 선택

### 3. GameObject 생성
```
Hierarchy → Create → 3D Object → Sphere
Scale: (3.6, 3.6, 3.6)   ← 반지름 1.8 기준
```

### 4. 컴포넌트 추가
- `MeshRenderer` → Material 슬롯에 `ForceShieldMat` 드래그
- `Add Component` → `ForceShieldController`
- `Add Component` → `Sphere Collider` (히트 감지용)

### 5. 렌더 파이프라인 확인
- **URP (Universal Render Pipeline)** 필수
- `Edit > Project Settings > Graphics` → URP Asset 설정 확인

---

## 🎮 사용 방법 (코드)

```csharp
public ForceShieldController shield;

// 쉴드 활성화 (reveal 애니메이션)
shield.Activate();

// 쉴드 비활성화 (dissolve 애니메이션)
shield.Deactivate();

// 히트 등록 (projectile 충돌 지점 전달)
shield.RegisterHit(hitWorldPosition);

// 체력 회복
shield.ResetLife();
```

---

## 🎨 프리셋

| 프리셋 | 설명 |
|--------|------|
| `Default` | 파란 헥사곤 쉴드 (기본) |
| `Droideka` | 반투명 파란 쉴드 (스타워즈 스타일) |

Inspector에서 `Preset` 드롭다운으로 전환 가능.

---

## ✨ Three.js → Unity 변환 내역

| 항목 | Three.js | Unity |
|------|----------|-------|
| 셰이더 언어 | GLSL | HLSL |
| 시간 변수 | `uTime` (JS uniform) | `_Time.y` (Unity 내장) |
| Fresnel | `dot(vNormal, vViewDir)` | `dot(normalWS, viewDirWS)` |
| Additive Blending | `THREE.AdditiveBlending` | `Blend One One` |
| Discard | `discard` | `clip(value)` |
| Hit Buffer | JS array → uniform | `SetVectorArray / SetFloatArray` |
| Reveal 애니메이션 | `THREE.MathUtils.lerp` | `Mathf.Lerp` + `Time.deltaTime` |

---

## ⚠️ 주의사항

- **URP 전용** — Built-in 또는 HDRP는 셰이더 수정 필요
- `_HitPos` / `_HitTime` 배열은 **MAX_HITS = 6** 슬롯 고정
- 셰이더 내 `_Time.y`는 Unity가 자동으로 제공 (별도 설정 불필요)
- `Cull Front` 설정 → 오브젝트 안에 쉴드가 있을 때 적합.
  바깥에서만 보이게 하려면 `Cull Back` 으로 변경

---

## 🔧 커스터마이징 팁

**쉴드 색상 변경:**
```csharp
mat.SetColor("_Color", new Color(1f, 0.3f, 0f));  // 주황색
```

**히트 강도 조정:**
```csharp
mat.SetFloat("_HitIntensity", 6f);   // 더 밝은 히트 반응
mat.SetFloat("_HitDuration",  2.5f); // 히트 링 지속시간 연장
```

**헥사곤 ON/OFF:**
```csharp
mat.SetFloat("_ShowHex", 0f);  // 헥사곤 숨기기
```
