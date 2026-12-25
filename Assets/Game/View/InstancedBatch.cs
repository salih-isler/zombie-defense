using UnityEngine;

namespace ZombieDefense.View
{
    /// <summary>RenderMeshInstanced çağrılarını 500'lük gruplara böler. Bellek ayırmaz.</summary>
    public sealed class InstancedBatch
    {
        private const int Max = 500;
        private static readonly int TintId = Shader.PropertyToID("_Tint"), MotionId = Shader.PropertyToID("_Motion");
        private readonly Mesh _mesh; private readonly Matrix4x4[] _m = new Matrix4x4[Max]; private readonly Vector4[] _tint = new Vector4[Max], _motion = new Vector4[Max]; private RenderParams _p; private int _n;

        public InstancedBatch(Mesh mesh, Material material)
        {
            _mesh = mesh;
            _p = new RenderParams(material) { matProps = new MaterialPropertyBlock(), worldBounds = new Bounds(new Vector3(80, 0, 60), new Vector3(400, 100, 400)), shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off, receiveShadows = false };
        }
        public void Add(in Matrix4x4 m, Vector4 tint, Vector4 motion) { if (_n == Max) Flush(); _m[_n] = m; _tint[_n] = tint; _motion[_n] = motion; _n++; }
        public void Flush()
        {
            if (_n == 0) return;
            _p.matProps.SetVectorArray(TintId, _tint); _p.matProps.SetVectorArray(MotionId, _motion);
            Graphics.RenderMeshInstanced(_p, _mesh, 0, _m, _n); _n = 0;
        }
    }
}
