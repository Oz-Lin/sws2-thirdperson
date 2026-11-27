using SwiftlyS2.Shared;
using SwiftlyS2.Shared.Commands;

namespace ThirdPerson;

public partial class ThirdPerson
{
    [Command("thirdperson", registerRaw: false)]
    public void OnThirdPersonCommand(ICommandContext context)
    {
        HandleThirdPersonToggle(context);
    }

    [Command("mirror", registerRaw: false)]
    public void OnMirrorCommand(ICommandContext context)
    {
        HandleThirdPersonToggle(context, true);
    }

    private void RegisterCustomCommand()
    {
        // Unregister previous command if exists
        if (_customCommandGuid.HasValue)
        {
            Core.Command.UnregisterCommand(_customCommandGuid.Value);
            _customCommandGuid = null;
        }

        if (!string.IsNullOrEmpty(Config.CustomTPCommand) && 
            Config.CustomTPCommand != "thirdperson" &&
            !string.Equals(Config.CustomTPCommand, "mirror", StringComparison.OrdinalIgnoreCase))
        {
            _customCommandGuid = Core.Command.RegisterCommand(Config.CustomTPCommand, (context) =>
            {
                HandleThirdPersonToggle(context);
            }, registerRaw: false, permission: Config.UseTpPermission);
        }
    }

    private void HandleThirdPersonToggle(ICommandContext context, bool mirror = false)
    {
        var player = context.Sender;
        if (player == null) return;

        if (Core.ConVar.Find<bool>("thirdperson_enabled")?.Value != true)
        {
            player.SendChat($"{Helper.ChatColors.Red}{Core.Localizer["tp.prefix"]}{Helper.ChatColors.Default} {Core.Localizer["tp.disabled"]}");
            return;
        }

        // Check permissions if permission is set
        if (!string.IsNullOrEmpty(Config.UseTpPermission) && !Core.Permission.PlayerHasPermission(player.SteamID, Config.UseTpPermission))
        {
            player.SendChat($"{Helper.ChatColors.Red}{Core.Localizer["tp.prefix"]}{Helper.ChatColors.Default} {Core.Localizer["tp.no_permission"]}");
            return;
        }

        // Check if player is alive
        if (!player.Controller.PawnIsAlive)
        {
            player.SendChat($"{Helper.ChatColors.Red}{Core.Localizer["tp.prefix"]}{Helper.ChatColors.Default} {Core.Localizer["tp.must_be_alive"]}");
            return;
        }

        // Reuse the active camera when switching modes. The selected pool governs its lifetime
        // even if the smooth-camera setting changed while that camera was active.
        if (TrySwitchCameraMode(player, mirror)) return;
        if (_smoothThirdPersonPool.ContainsKey(player.PlayerID))
        {
            ToggleSmoothThirdPerson(player, mirror);
            return;
        }
        if (_thirdPersonPool.ContainsKey(player.PlayerID))
        {
            ToggleDefaultThirdPerson(player, mirror);
            return;
        }

        // Toggle third person based on config
        if (Config.UseSmoothCam)
        {
            ToggleSmoothThirdPerson(player, mirror);
        }
        else
        {
            ToggleDefaultThirdPerson(player, mirror);
        }
    }
}
