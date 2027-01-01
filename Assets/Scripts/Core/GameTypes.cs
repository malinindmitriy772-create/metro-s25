using System;
using UnityEngine;

namespace MetroS25.Core
{
    public enum AmmoType : byte
    {
        Dirty = 0,
        MilitaryGrade = 1
    }

    public enum WeaponFireMode : byte
    {
        FullAuto = 0,
        SingleBarrel = 1,
        DoubleBarrel = 2
    }

    public enum AIState : byte
    {
        Patrol = 0,
        Suspicious = 1,
        Combat = 2,
        FleeFromLight = 3
    }

    public enum S25QualityPreset : byte
    {
        Quality60 = 0,
        Performance120 = 1
    }

    public enum PooledVfxType : byte
    {
        Bullet = 0,
        Tracer = 1,
        MuzzleFlash = 2,
        ShellCasing = 3,
        Spark = 4,
        WallDecal = 5
    }

    public interface IDamageable
    {
        bool IsAlive { get; }
        void ApplyDamage(float amount, Vector3 hitPoint, Vector3 hitNormal, GameObject instigator);
    }

    public interface IInteractable
    {
        string PromptLabel { get; }
        void Interact(GameObject interactor);
    }

    public interface IPoolable
    {
        void OnSpawnFromPool();
        void OnReturnToPool();
    }

    [Serializable]
    public struct DamageInfo
    {
        public float Amount;
        public Vector3 HitPoint;
        public Vector3 HitNormal;
        public AmmoType AmmoType;
        public GameObject Instigator;
    }

    public static class LayerMasks
    {
        public const int DefaultRaycastMask = ~0;
    }
}
