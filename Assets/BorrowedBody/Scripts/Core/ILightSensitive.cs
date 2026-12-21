using UnityEngine;

namespace BorrowedBody.Core
{
    public interface ILightSensitive
    {
        bool IsIlluminated { get; }
        Transform LightTargetTransform { get; }
        void OnLightExposureTick(float deltaTime, float intensity, Vector3 lightOrigin);
    }
}
