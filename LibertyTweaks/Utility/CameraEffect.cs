using CCL.GTAIV;
using IVSDKDotNet;
using LibertyTweaks;
using System;
using System.Numerics;
using static IVSDKDotNet.Native.Natives;
internal class CameraEffect
{
    public Vector3 Offset { get; private set; } = Vector3.Zero;
    public Vector3 TargetOffset { get; private set; } = Vector3.Zero;
    public float DecaySpeed { get; private set; } = 0.05f;
    public bool IsActive { get; private set; } = false;
    public float MaxOffset { get; private set; } = 0.1f;
    public float MinOffset { get; private set; } = -0.1f;

    public CameraEffect(float decaySpeed, float maxOffset = 0.1f)
    {
        DecaySpeed = decaySpeed;
        MaxOffset = maxOffset;
    }

    public void AddOffset(Vector3 offset)
    {
        TargetOffset += offset;

        if (IS_CHAR_DUCKING(Main.PlayerHandle))
        {
            TargetOffset *= 0.75f;
        }

        if (PlayerHelper.IsPlayerInOrNearCombat())
        {
            TargetOffset *= 2f;
        }

        TargetOffset = new Vector3(
            CommonHelpers.Clamp(TargetOffset.X, MinOffset, MaxOffset),
            CommonHelpers.Clamp(TargetOffset.Y, MinOffset, MaxOffset),
            CommonHelpers.Clamp(TargetOffset.Z, MinOffset, MaxOffset)
        );

        IsActive = true;
    }

    public void Update()
    {
        if (!IsActive) return;

        if (IS_CHAR_DEAD(Main.PlayerHandle))
        {
            Offset = Vector3.Zero;
            TargetOffset = Vector3.Zero;
            IsActive = false;
            return;
        }

        Offset = CommonHelpers.SmoothStepVector3(Offset, TargetOffset, DecaySpeed);

        TargetOffset = CommonHelpers.SmoothStepVector3(TargetOffset, Vector3.Zero, DecaySpeed);
        DecaySpeed = Math.Max(DecaySpeed, 0.001f);

        if (Offset.LengthSquared() < 0.0001f && TargetOffset.LengthSquared() < 0.0001f)
        {
            Offset = Vector3.Zero;
            TargetOffset = Vector3.Zero;
            IsActive = false;
        }
    }
}











