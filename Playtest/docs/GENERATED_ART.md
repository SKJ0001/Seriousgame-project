# P7 생성 아트

- 제작: 가족사진은 내장 imagegen, 메시·손 그래픽은 `PolishArt.Apply` 절차 생성.
- 최종 에셋: `RainbowPlaytest/Assets/Playtest/Data/PolishArt/`.
- FamilyPhoto.png: 원본 생성 이미지는 프로젝트에 보관, 런타임 import128×128/Point. Frame60+Picture2삼각형.
- WaterloggedArm.asset: 닫힌 끝·창백한 청록색·조금 휜 손가락, 고어 없음. 340삼각형. LensHand340삼각형에서 256px 정면 그래픽을 한 번 굽고 기존 교체 시간으로 움직임.
- Hook72삼각형 + Rope20삼각형×4조각. 기존 던짐/끌어오기 경로 유지, LineRenderer는 경로 데이터로만 남고 렌더 비활성. 실물/글자 동일 메시·변환.
- 슬롯: SalvageItem.realModel/textModel/inspectModel/slotIcon, HookMeshVisual.hookModel/ropeSegments, LensController.frameGraphic/swapHandAction. 전부 Playtest 소유 에셋, 외부 아트 수정 없음.

## 가족사진 최종 프롬프트

Use case: stylized-concept. Asset type: square family photograph texture for a PS1-style quiet horror game, to be applied flat to a low-poly picture frame and imported at 128x128. Create ONLY the flat photograph, edge to edge, no frame, no perspective, no room around it. An old faded posed family photograph of two parents and one child in front of a plain dark studio backdrop. Cropped at waist, clearly grouped silhouettes. Faces are heavily faded and smeared by water damage, indistinct and shadowed, no visible detailed eyes, no gore. Muted grey sepia with cold green blue water stains, analog grain, worn highlights. The human figures must read clearly as a family when shrunk to 128 pixels. Simple frontal composition. No text, no logos, no border.
