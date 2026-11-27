using UnityEngine;
using UnityEngine.Rendering;

namespace Nightfall
{
    // Reuse one magazine's worth of surface marks. Each follows the collider that was hit.
    internal sealed class ShotImpactMarks : MonoBehaviour
    {
        struct Mark
        {
            public Transform visual, surface;
            public Vector3 point, normal;
            public float expires;
        }

        readonly Mark[] marks = new Mark[WeaponState.Capacity];
        Mesh disc;
        Material material;
        int next;

        void Awake()
        {
            const int sides = 10;
            var vertices = new Vector3[sides + 1];
            var triangles = new int[sides * 3];
            for (int i = 0; i < sides; i++)
            {
                float angle = i * 2f * Mathf.PI / sides;
                vertices[i + 1] = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * .035f;
                triangles[i * 3 + 1] = i + 1;
                triangles[i * 3 + 2] = (i + 1) % sides + 1;
            }
            disc = new Mesh { name = "Impact mark", vertices = vertices, triangles = triangles };
            disc.RecalculateBounds();
            material = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { color = new Color(.15f, .13f, .12f) };
            material.SetFloat("_Cull", (float)CullMode.Off);
        }

        public void Place(RaycastHit hit)
        {
            ref var mark = ref marks[next];
            if (!mark.visual)
            {
                var obj = new GameObject("Shot impact", typeof(MeshFilter), typeof(MeshRenderer));
                obj.GetComponent<MeshFilter>().sharedMesh = disc;
                var renderer = obj.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                mark.visual = obj.transform;
            }
            mark.surface = hit.collider.transform;
            mark.point = mark.surface.InverseTransformPoint(hit.point);
            mark.normal = mark.surface.localToWorldMatrix.transpose.MultiplyVector(hit.normal);
            mark.expires = Time.time + 5f;
            mark.visual.gameObject.SetActive(true);
            Position(mark);
            next = (next + 1) % marks.Length;
        }

        static void Position(Mark mark)
        {
            // Keep a round mark even on moving surfaces with non-uniform scale.
            var normal = mark.surface.worldToLocalMatrix.transpose.MultiplyVector(mark.normal).normalized;
            mark.visual.SetPositionAndRotation(mark.surface.TransformPoint(mark.point) + normal * .002f,
                Quaternion.FromToRotation(Vector3.forward, normal));
        }

        void LateUpdate()
        {
            foreach (var mark in marks)
            {
                if (!mark.visual || !mark.visual.gameObject.activeSelf) continue;
                if (!mark.surface || !mark.surface.gameObject.activeInHierarchy || Time.time >= mark.expires)
                    mark.visual.gameObject.SetActive(false);
                else Position(mark);
            }
        }

        void OnDestroy()
        {
            foreach (var mark in marks)
                if (mark.visual) Destroy(mark.visual.gameObject);
            if (material) Destroy(material);
            if (disc) Destroy(disc);
        }
    }
}
