using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.Localization;
using Microsoft.Xna.Framework;

namespace gegwdwdw;

// Встроенные хуки TileObjectData унаследованы от сундука и комода.
// Координаты хранилища всегда соответствуют левому верхнему тайлу.
public abstract class AshStorage : AshFurnitureTile
{
    private bool Dresser => Model == TileID.Dressers;

    protected override void Configure()
    {
        Main.tileContainer[Type] = TileID.Sets.IsAContainer[Type] = true;
        TileID.Sets.BasicChest[Type] = !Dresser;
        TileID.Sets.BasicDresser[Type] = Dresser;
        TileID.Sets.AvoidedByNPCs[Type] = true;
        TileID.Sets.PreventsTileHammeringIfOnTopOfIt[Type] = true;
        if (!Dresser)
        {
            Main.tileSpelunker[Type] = Main.tileShine2[Type] = true;
            Main.tileShine[Type] = 1200;
        }
    }

    private static Point Corner(int i, int j)
    {
        var t = Main.tile[i, j];
        return new Point(i - t.TileFrameX / 18, j - t.TileFrameY / 18);
    }

    public override LocalizedText DefaultContainerName(int frameX, int frameY) => Furniture.DisplayName;

    protected override string MapName(string text, int i, int j)
    {
        Point pos = Corner(i, j);
        int k = Chest.FindChest(pos.X, pos.Y);
        return k >= 0 && !string.IsNullOrEmpty(Main.chest[k].name) ? $"{text} — {Main.chest[k].name}" : text;
    }

    public override bool CanKillTile(int i, int j, ref bool blockDamaged)
    {
        var pos = Corner(i, j);
        return Chest.CanDestroyChest(pos.X, pos.Y);
    }

    public override void KillMultiTile(int i, int j, int frameX, int frameY) => Chest.DestroyChest(i, j);

    public override void ModifySmartInteractCoords(ref int width, ref int height, ref int frameWidth,
        ref int frameHeight, ref int extraY)
    {
        if (Dresser) height = 1;
    }

    public override bool RightClick(int i, int j)
    {
        Player p = Main.LocalPlayer;
        Point c = Corner(i, j);
        Main.mouseRightRelease = false;
        p.sign = -1;
        p.SetTalkNPC(-1);
        Main.editSign = Main.editChest = false;
        Main.npcChatText = "";
        if (p.editedChestName && p.chest >= 0 && Main.chest[p.chest] != null)
        {
            NetMessage.SendData(MessageID.SyncPlayerChest, -1, -1,
                NetworkText.FromLiteral(Main.chest[p.chest].name), p.chest, 1f);
            p.editedChestName = false;
        }

        // У комода верхние ящики открывают инвентарь, нижние меняют одежду.
        if (Dresser && j != c.Y)
        {
            Main.playerInventory = false;
            p.chest = -1;
            Main.interactedDresserTopLeftX = c.X;
            Main.interactedDresserTopLeftY = c.Y;
            Main.OpenClothesWindow();
        }
        else if (p.chest >= 0 && p.chestX == c.X && p.chestY == c.Y)
        {
            p.chest = -1;
            SoundEngine.PlaySound(SoundID.MenuClose);
        }
        else if (Main.netMode == NetmodeID.MultiplayerClient)
        {
            // В сетевой игре содержимое подтверждает сервер.
            NetMessage.SendData(MessageID.RequestChestOpen, -1, -1, null, c.X, c.Y);
            Main.stackSplit = 600;
            return true;
        }
        else
        {
            int k = Chest.FindChest(c.X, c.Y);
            if (k < 0) return false;
            SoundEngine.PlaySound(p.chest == -1 ? SoundID.MenuOpen : SoundID.MenuTick);
            p.OpenChest(c.X, c.Y, k);
        }
        Recipe.FindRecipes();
        return true;
    }
}

public sealed class AshenWoodChestTile : AshStorage
{
    protected override int Model => TileID.Containers;
    public override void AnimateIndividualTile(int type, int i, int j, ref int frameXOffset, ref int frameYOffset)
    {
        Tile t = Main.tile[i,j];
        int k = Chest.FindChest(i - t.TileFrameX / 18, j - t.TileFrameY / 18);
        if (k >= 0) frameYOffset = 38 * Main.chest[k].frame;
    }
}
public sealed class AshenWoodDresserTile : AshStorage { protected override int Model => TileID.Dressers; }
