using SwiftlyS2.Shared.Natives;
using SwiftlyS2.Shared.Players;
using SwiftlyS2.Shared.SchemaDefinitions;
using SwiftlyS2.Shared.Services;

namespace ThirdPerson;

public partial class ThirdPerson
{
    private bool IsMirrorActive(IPlayer player) =>
        _mirrorSessions.TryGetValue(player.PlayerID, out var sessionId) && sessionId == player.SessionId;

    private void SetCameraMode(IPlayer player, bool mirror)
    {
        if (mirror) _mirrorSessions[player.PlayerID] = player.SessionId;
        else _mirrorSessions.Remove(player.PlayerID);
    }

    private static void RestoreFirstPerson(IPlayer player)
    {
        if (player.Pawn?.CameraServices is not { } services) return;
        services.ViewEntity.Raw = uint.MaxValue;
        services.ViewEntityUpdated();
    }

    private bool TrySwitchCameraMode(IPlayer player, bool mirror)
    {
        if (IsMirrorActive(player) == mirror) return false;
        if (!_smoothThirdPersonPool.TryGetValue(player.PlayerID, out var handle) &&
            !_thirdPersonPool.TryGetValue(player.PlayerID, out handle)) return false;
        if (!handle.IsValid || handle.Value is not { IsValid: true } camera)
        {
            CleanupPlayer(player);
            return false;
        }
        if (!IsSafeToCreateCamera(player)) return true;
        if (!TryInitialCameraPose(player, mirror, out var position, out var angle))
        {
            player.SendChat($"{Core.Localizer["tp.prefix"]} {Core.Localizer["tp.too_close_wall"]}");
            return true; // Leave the existing view intact when the requested view cannot fit.
        }

        camera.Teleport(position, angle, Vector.Zero);
        SetCameraMode(player, mirror);
        player.SendChat($"{Core.Localizer["tp.prefix"]} {Core.Localizer[mirror ? "tp.mirror.activated" : "tp.activated"]}");
        return true;
    }

    private bool TryInitialCameraPose(IPlayer player, bool mirror, out Vector position, out QAngle angle)
    {
        if (mirror) return TryMirrorPose(player, out position, out angle);
        position = CalculatePositionInFront(player, -Config.ThirdPersonDistance, Config.ThirdPersonHeight);
        angle = player.Pawn?.V_angle ?? new QAngle();
        return !IsWallInFront(player, 40f);
    }

    private bool TryMirrorPose(IPlayer player, out Vector position, out QAngle angle)
    {
        position = default;
        angle = default;
        if (player.Pawn is not { IsValid: true } pawn || pawn.AbsOrigin is not { } origin) return false;
        return TraceMirrorPose(Core.Trace, origin, pawn.V_angle.Y, pawn, Config.ThirdPersonDistance, out position, out angle);
    }

    private static bool TraceMirrorPose(ITraceManager traces, Vector origin, float yaw, CEntityInstance? pawn,
        float distance, out Vector position, out QAngle angle)
    {
        position = default;
        angle = default;
        if (!float.IsFinite(yaw) || !float.IsFinite(distance)) return false;
        float range = Math.Clamp(distance, 40f, 180f);
        float radians = yaw * MathF.PI / 180f;
        Vector forward = new(MathF.Cos(radians), MathF.Sin(radians), 0);
        Vector focus = origin + new Vector(0, 0, 46);
        Vector pivot = focus + new Vector(0, 0, 12);
        Vector ideal = pivot + forward * range;
        var bounds = new BBox_t { Mins = new Vector(-4,-4,-4), Maxs = new Vector(4,4,4) };
        var filter = CameraTraceParams(pawn, MaskTrace.Solid | MaskTrace.WorldGeometry | MaskTrace.Window);
        var trace = traces.TracePlayerBBox(pivot, ideal, bounds, filter);

        if (trace.StartInSolid || !float.IsFinite(trace.Fraction)) return false;
        // Hull fraction represents camera travel, unlike the surface hit point. Pull back
        // before the collision; if the model doesn't fit, don't put a camera inside it.
        float travel = trace.DidHit ? Math.Clamp(trace.Fraction, 0f, 1f) * range - 5f : range;
        if (travel < 24f) return false;
        position = pivot + forward * travel;
        float pitch = MathF.Atan2(12f, travel) * (180f / MathF.PI);
        float rearYaw = MathF.IEEERemainder(yaw + 180f, 360f);
        angle = new QAngle(pitch, rearYaw, 0);
        return true;
    }
}
