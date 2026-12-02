using System;
using UnityEngine;

namespace NeonKouba
{
    [Serializable]
    public struct TaxiStopInfo
    {
        public int id;
        public string stopName;
        public string district;
        public Vector3 position;
        public int tier; // 0 = Rue (Étage 0), 1 = 2ème Étage (Route Surélevée)
    }

    [Serializable]
    public struct TrafficLaneInfo
    {
        public Vector3 startPos;
        public Vector3 direction;
        public float length;
        public float speed;
        public int carsInLane;
    }

    [Serializable]
    public struct DroneOrbitInfo
    {
        public Vector3 center;
        public float radius;
        public float angularSpeed;
        public float phase;
    }

    [Serializable]
    public struct BoostRingInfo
    {
        public Vector3 position;
        public Quaternion rotation;
    }

    [Serializable]
    public struct LaserGateInfo
    {
        public Vector3 position;
        public Quaternion rotation;
        public float width;
        public float height;
        public float phaseOffset;
    }

    [Serializable]
    public struct RoadBarrierInfo
    {
        public Vector3 position;
        public Quaternion rotation;
    }

    [Serializable]
    public struct JumpHurdleInfo
    {
        public Vector3 position;
        public Quaternion rotation;
    }

    [Serializable]
    public struct MovingBeamInfo
    {
        public Vector3 position;
        public Quaternion rotation;
        public float width;
        public float phaseOffset;
    }
}
