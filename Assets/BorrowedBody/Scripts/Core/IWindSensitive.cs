using UnityEngine;

namespace BorrowedBody.Core
{
    public interface IWindSensitive
    {
        bool IsReceivingWind { get; }
        Transform WindTargetTransform { get; }
        void OnWindExposureTick(float deltaTime, float normalizedWindIntensity, Vector3 windDirection, Vector3 windOrigin);
    }
}
