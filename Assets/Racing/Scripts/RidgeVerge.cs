using System;
using UnityEngine;
using UnityEngine.Rendering;

[ExecuteAlways]
public sealed class RidgeVerge : MonoBehaviour
{
    [Serializable]
    public class Patch
    {
        public Mesh mesh;
        public Mesh distantMesh;
        public Material material;
        public float range;
        public float minimumRange;
        public Vector3[] positions;
        public Quaternion[] rotations;
        public Vector3[] scales;
        [NonSerialized] public Matrix4x4[] matrices;
    }

    public const float TreeDistance = 225f;
    public Patch[] patches;
    public Bounds bounds;
    private readonly Matrix4x4[] near = new Matrix4x4[511];
    private readonly Matrix4x4[] far = new Matrix4x4[511];
    private readonly Plane[] planes = new Plane[6];

    private void OnEnable() => RenderPipelineManager.beginCameraRendering += Draw;
    private void OnDisable() => RenderPipelineManager.beginCameraRendering -= Draw;

    private void Draw(ScriptableRenderContext context, Camera camera)
    {
        if (patches == null || (camera.cameraType != CameraType.Game && camera.cameraType != CameraType.SceneView))
            return;
        GeometryUtility.CalculateFrustumPlanes(camera, planes);
        if (!GeometryUtility.TestPlanesAABB(planes, bounds)) return;
        Vector3 eye = camera.transform.position;
        foreach (var patch in patches)
        {
            if (patch.mesh == null || patch.material == null || bounds.SqrDistance(eye) > patch.range * patch.range)
                continue;
            if (patch.matrices == null)
            {
                patch.matrices = new Matrix4x4[patch.positions.Length];
                for (int i = 0; i < patch.positions.Length; i++)
                    patch.matrices[i] = Matrix4x4.TRS(patch.positions[i], patch.rotations[i], patch.scales[i]);
            }
            var settings = new RenderParams(patch.material) {
                camera = camera, worldBounds = bounds, receiveShadows = true,
                shadowCastingMode = patch.mesh.name == "Trunk" || patch.mesh.name == "Crown" ? ShadowCastingMode.TwoSided : ShadowCastingMode.Off, lightProbeUsage = LightProbeUsage.Off
            };
            var blur = patch.mesh.name == "Crown" || patch.mesh.name == "Trunk"
                ? RidgeAirflow.TreePass(camera) : null;
            void DrawNear(int count)
            {
                Graphics.RenderMeshInstanced(settings, patch.mesh, 0, near, count);
                if (!blur) return;
                var overlay = settings;
                overlay.material = blur;
                overlay.shadowCastingMode = ShadowCastingMode.Off;
                Graphics.RenderMeshInstanced(overlay, patch.mesh, 0, near, count);
            }
            int closeCount = 0, farCount = 0;
            for (int i = 0; i < patch.positions.Length; i++)
            {
                float d = (patch.positions[i] - eye).sqrMagnitude;
                if (d > patch.range * patch.range || d < patch.minimumRange * patch.minimumRange) continue;
                if (patch.distantMesh && d > TreeDistance * TreeDistance)
                {
                    far[farCount++] = patch.matrices[i];
                    if (farCount == far.Length)
                    {
                        Graphics.RenderMeshInstanced(settings, patch.distantMesh, 0, far, farCount);
                        farCount = 0;
                    }
                }
                else
                {
                    near[closeCount++] = patch.matrices[i];
                    if (closeCount == near.Length)
                    {
                        DrawNear(closeCount);
                        closeCount = 0;
                    }
                }
            }
            if (closeCount > 0) DrawNear(closeCount);
            if (farCount > 0) Graphics.RenderMeshInstanced(settings, patch.distantMesh, 0, far, farCount);
        }
    }
}


