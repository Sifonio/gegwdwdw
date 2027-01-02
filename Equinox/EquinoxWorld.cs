using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Chat;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace gegwdwdw.Equinox;

// Первая попытка призвать Лунного лорда в ещё не пройденном мире вызывает Астера.
// После победы пропускаем все следующие призывы. Побеждённый ранее Лунный лорд
// тоже открывает проход, чтобы старый мир не терял уже достигнутый прогресс.
public sealed class EquinoxWorld : ModSystem
{
    internal static bool Cleared { get; private set; }
    internal static bool Pending { get; private set; }
    private static int delay;
    private static bool inBattle;
    internal static bool Busy => delay > 0 || NPC.AnyNPCs(ModContent.NPCType<Aster>());
    private static bool Client => Main.netMode == NetmodeID.MultiplayerClient;

    public override void Unload() => SkyArt.Clear();

    public override void ClearWorld()
    {
        Cleared = Pending = inBattle = false;
        delay = 0;
    }

    public override void SaveWorldData(TagCompound tag)
    {
        if (Cleared) tag["AsterDefeated"] = 1;
        if (Pending) tag["AsterPending"] = 1;
    }
    public override void LoadWorldData(TagCompound tag)
    {
        Cleared = tag.ContainsKey("AsterDefeated");
        Pending = tag.ContainsKey("AsterPending") && !Cleared;
    }
    public override void NetSend(BinaryWriter writer)
    {
        writer.Write(Cleared);
        writer.Write(Pending);
        writer.Write((short)delay);
    }
    public override void NetReceive(BinaryReader reader)
    {
        Cleared = reader.ReadBoolean();
        Pending = reader.ReadBoolean();
        delay = reader.ReadInt16();
    }

    private static void Sync()
    {
        if (Main.netMode == NetmodeID.Server) NetMessage.SendData(MessageID.WorldData);
    }

    internal static void Tell(string key)
    {
        string path = "Mods.gegwdwdw.Equinox." + key;
        Color tint = key is "Moon" or "Alone" ? SkyArt.Ice : SkyArt.Pearl;
        if (Main.netMode == NetmodeID.Server)
            ChatHelper.BroadcastChatMessage(NetworkText.FromKey(path), tint);
        else if (!Client) Main.NewText(Language.GetTextValue(path), tint);
    }

    internal static void Victory()
    {
        if (Client) return;
        bool resume = Pending;
        Cleared = true;
        Pending = inBattle = false;
        delay = 0;
        // Возвращаем именно штатный отсчёт. Игроки получают минуту на лечение.
        if (resume && !NPC.AnyNPCs(NPCID.MoonLordCore)) WorldGen.StartImpendingDoom(3600);
        Sync();
    }

    internal static bool CanSummon() =>
        (Pending || Cleared || NPC.downedMoonlord) && !NPC.LunarApocalypseIsUp &&
        NPC.MoonLordCountdown <= 0 && !Busy && !NPC.AnyNPCs(NPCID.MoonLordCore);

    public override void PreUpdateEntities()
    {
        if (Client) return;
        // Не трогаем опоры и их добычу. Перехватываем только начавшийся отсчёт.
        if (!Cleared && !NPC.downedMoonlord && NPC.MoonLordCountdown > 0)
        {
            NPC.MoonLordCountdown = 0;
            Pending = true;
            if (Main.netMode == NetmodeID.Server) NetMessage.SendData(MessageID.MoonlordHorror);
            if (!Busy)
            {
                delay = 300;
                Tell("Omen");
            }
            Sync();
        }
        if (!Pending) return;
        if (NPC.AnyNPCs(ModContent.NPCType<Aster>()))
        {
            inBattle = true;
            delay = 0;
            return;
        }
        if (inBattle)
        {
            inBattle = false;
            Tell("Retry");
        }
        // После поражения или перезапуска мира печать даёт повторную попытку
        // без новой зачистки башен. Не создаём босса над точкой возрождения.
        if (delay <= 0 || --delay > 0) return;
        foreach (Player p in Main.ActivePlayers)
        {
            if (p.dead || p.ghost) continue;
            NPC.SpawnOnPlayer(p.whoAmI, ModContent.NPCType<Aster>());
            break;
        }
        inBattle = NPC.AnyNPCs(ModContent.NPCType<Aster>());
        if (!inBattle) Tell("Retry");
        Sync();
    }
}

// Многоразовый призыв на повторный бой. Используем серверный запрос Terraria.
public sealed class Seal : ModItem
{
    public override string Texture => $"{Mod.Name}/Equinox/Art/Seal";
    public override void SetStaticDefaults()
    {
        Item.ResearchUnlockCount = 1;
        ItemID.Sets.SortingPriorityBossSpawns[Type] = 18;
    }
    public override void SetDefaults()
    {
        Item.width = 32;
        Item.height = 34;
        Item.rare = ItemRarityID.Red;
        Item.useStyle = ItemUseStyleID.HoldUp;
        Item.useTime = Item.useAnimation = 30;
        Item.consumable = false;
        Item.UseSound = SoundID.Item29;
    }
    public override bool CanUseItem(Player player) => EquinoxWorld.CanSummon();
    public override bool? UseItem(Player player)
    {
        if (player.whoAmI != Main.myPlayer || !EquinoxWorld.CanSummon()) return false;
        int type = ModContent.NPCType<Aster>();
        if (Main.netMode == NetmodeID.SinglePlayer) NPC.SpawnOnPlayer(player.whoAmI, type);
        else NetMessage.SendData(MessageID.SpawnBossUseLicenseStartEvent, number: player.whoAmI, number2: type);
        return true;
    }

    public override void AddRecipes() => CreateRecipe().AddIngredient(ItemID.SoulofLight, 5)
        .AddIngredient(ItemID.SoulofNight, 5).AddTile(TileID.LunarCraftingStation).Register();
}
