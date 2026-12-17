using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Rainbow.Playtest.V3Art;

public sealed partial class SurfaceV2
{
    RawImage recallOutline;
    RenderTexture recallMask;
    Material maskPaint;
    CommandBuffer maskCommands;
    MeshFilter[] hoveredMeshes;
    int hoverMark = -1;

    void SetRecallHover(int index)
    {
        if (hoverMark == index) return;
        hoverMark = index;
        if (index < 0)
        {
            if (recallOutline) recallOutline.enabled = false;
            return;
        }
        var target = index == 11 ? neck : Pose(picked[index]);
        hoveredMeshes = target ? target.GetComponentsInChildren<MeshFilter>() : null;
        if (!recallOutline)
        {
            var rect = UiBits.Rect("회고 테두리",hud.transform);
            UiBits.Stretch(rect);
            rect.SetSiblingIndex(half.transform.GetSiblingIndex()+1);
            recallOutline = rect.gameObject.AddComponent<RawImage>();
            recallOutline.raycastTarget = false;
            var shader = Resources.Load<Shader>("FinalArt68/RecallOutline");
            recallOutline.material = Own(new Material(shader));
            maskPaint = Own(new Material(shader));
            maskPaint.SetFloat("_Paint",1);
            maskCommands = new CommandBuffer {name="회고 물건 실루엣"};
        }
        recallOutline.enabled = true;
    }

    void DrawRecallOutline()
    {
        if (hoverMark < 0 || !recallOutline || hoveredMeshes == null) return;
        int h = 540, w = Mathf.Max(1, Mathf.RoundToInt(h*stage.aspect));
        if (!recallMask || recallMask.width != w)
        {
            if (recallMask) { recallMask.Release(); Destroy(recallMask); }
            recallMask = new RenderTexture(w,h,0,RenderTextureFormat.ARGB32) {filterMode=FilterMode.Point};
            recallOutline.texture = recallMask;
        }
        maskCommands.Clear();
        maskPaint.SetMatrix("_MaskVP",GL.GetGPUProjectionMatrix(stage.projectionMatrix,true)*stage.worldToCameraMatrix);
        maskCommands.SetRenderTarget(recallMask);
        maskCommands.ClearRenderTarget(false,true,Color.clear);
        foreach (var filter in hoveredMeshes)
        {
            if (!filter || filter.gameObject.layer==31 || !filter.sharedMesh) continue;
            for (int sub=0;sub<filter.sharedMesh.subMeshCount;sub++)
                maskCommands.DrawMesh(filter.sharedMesh,filter.transform.localToWorldMatrix,maskPaint,sub,0);
        }
        var previous = RenderTexture.active;
        Graphics.ExecuteCommandBuffer(maskCommands);
        RenderTexture.active = previous;
        recallOutline.material.SetFloat("_Lens",fit);
    }
}
