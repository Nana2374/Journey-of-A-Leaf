#region Using statements

using UnityEngine;

#endregion

namespace Bitgem.VFX.StylisedWater
{
    public class WateverVolumeFloater : MonoBehaviour
    {
        #region Public fields

        public WaterVolumeHelper WaterVolumeHelper = null;

        [Tooltip("Raise or lower the object relative to the water surface")]
        public float heightOffset = 0.05f;

        [Header("Optional bobbing")]
        public bool bob = true;
        public float bobAmount = 0.03f;
        public float bobSpeed = 1.5f;

        #endregion

        private float phaseOffset;

        void Start()
        {
            // Random phase so multiple pads don't bob in sync
            phaseOffset = Random.value * 10f;
        }

        #region MonoBehaviour events

        void Update()
        {
            var instance = WaterVolumeHelper ? WaterVolumeHelper : WaterVolumeHelper.Instance;
            if (!instance)
            {
                return;
            }

            float? height = null;
            try
            {
                height = instance.GetHeight(transform.position);
            }
            catch (System.NullReferenceException)
            {
                // Volume is mid-rebuild this frame, skip and try again next frame
                return;
            }

            float y = (height ?? transform.position.y) + heightOffset;

            if (bob)
            {
                y += Mathf.Sin(Time.time * bobSpeed + phaseOffset) * bobAmount;
            }

            transform.position = new Vector3(transform.position.x, y, transform.position.z);
        }

        #endregion
    }
}