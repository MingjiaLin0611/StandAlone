using UnityEngine;

namespace Nightfall
{
    [DefaultExecutionOrder(120)]
    [RequireComponent(typeof(SkinnedMeshRenderer))]
    public sealed class CharacterArmSkin : MonoBehaviour
    {
        public Mesh arms;
        SkinnedMeshRenderer skin;
        Transform eye;
        bool originalOcclusion, originalOffscreen;

        public void SetView(Camera camera)
        {
            if (!skin)
            {
                skin = GetComponent<SkinnedMeshRenderer>();
                originalOcclusion = skin.allowOcclusionWhenDynamic;
                originalOffscreen = skin.updateWhenOffscreen;
            }
            eye = camera ? camera.transform : null;
            skin.allowOcclusionWhenDynamic = !eye && originalOcclusion;
            skin.updateWhenOffscreen = eye || originalOffscreen;
            if (eye) LateUpdate();
            else skin.ResetBounds();
        }

        void LateUpdate()
        {
            // View arms are camera-local. The full-body importer bounds and its root
            // bone can be behind the near plane after Humanoid IK or a steep pitch.
            if (eye)
                skin.bounds = new Bounds(eye.position + eye.forward * .35f, Vector3.one * 2.4f);
        }
    }
}
