학교 맵 Unity 가져오기 안내

1. Unity_Export 폴더 전체(School_Map.fbx + Textures 폴더)를 Assets 안에 그대로 넣기
   (FBX가 Textures\ 상대 경로로 텍스처를 찾으므로 폴더 구조 유지)

2. School_Map.fbx 선택 > Inspector
   - Model 탭: Bake Axis Conversion 체크 (회전 -90 방지), Generate Lightmap UVs 체크(라이트맵 쓸 경우)
   - Materials 탭: Extract Textures > Extract Materials

3. 텍스처 Import 설정
   - T_*_Normal.png : Texture Type = Normal map
   - T_*_MetallicSmoothness.png : sRGB 체크 해제
   - T_*_BaseColor.png : 기본값(sRGB) 그대로

4. 재질(URP Lit / Standard)에 연결
   - Base Map  <- T_이름_BaseColor
   - Metallic Map <- T_이름_MetallicSmoothness (Smoothness Source = Metallic Alpha)
   - Normal Map <- T_이름_Normal (있는 재질만)
   - 재질 이름 = 텍스처 이름의 '이름' 부분 (예: Concrete -> T_Concrete_*)
   - Tiling은 1,1 그대로 (UV에 실제 크기 반영돼 있음)

5. 특이사항
   - TreeLeaf: Alpha Clipping 켜기 (Threshold 0.5 정도), Render Face = Both
   - BrokenGlass: Base Map <- broken_glass_atlas.png
   - 텍스처 없는 재질(LockerMetal, Frame, DoorBronze, Glass 등)은 FBX의 단색이 그대로 들어옴
   - 블렌더 조명/카메라는 포함 안 됨. 달빛 조명은 Unity에서 새로 배치
   - 문 경첩용 Empty(Door_1F_C01 등)가 포함되어 있어 문 회전 피벗으로 사용 가능
