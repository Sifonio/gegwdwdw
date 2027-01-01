using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace gegwdwdw.MarshSpirits;

// Версия модуля и общая версия мода отображаются отдельно.
// Build обозначает набор скриптов духов. Значение Mod.Version читается из build.txt проекта.

// Проверяем именно код, который запущен сейчас. Команда не меняет мир.
public sealed class MarshVersion : ModCommand
{
    internal static string Build => Language.GetTextValue("Mods.gegwdwdw.MarshBuild", 7);
    public override string Command => "marshversion";
    public override CommandType Type => CommandType.Chat;
    public override string Description => "Версия модуля болотных духов";
    public override void Action(CommandCaller caller, string input, string[] args)
    {
        caller.Reply($"{Build}  •  {Mod.Name} v{Mod.Version}", Color.Aquamarine);
    }
}

// При первом входе после загрузки модов показываем короткую подпись.
// На выделенном сервере графический интерфейс не используется.
public sealed class MarshWelcome : ModPlayer
{
    // Флаг общий для всех персонажей. После перезагрузки мода Unload разрешает показ снова.
    private static bool shown;
    public override void OnEnterWorld()
    {
        if (shown || Main.netMode == NetmodeID.Server || Player.whoAmI != Main.myPlayer)
            return;
        shown = true;
        Main.NewText(MarshVersion.Build, Color.Aquamarine);
    }
    public override void Unload() => shown = false;
}
