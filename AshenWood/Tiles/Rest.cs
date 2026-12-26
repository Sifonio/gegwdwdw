using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.DataStructures;
using Terraria.GameContent.ObjectInteractions;
using Terraria.Localization;

namespace gegwdwdw;

public abstract class AshSeat : AshFurnitureTile
{
    protected override void Configure()
    {
        TileID.Sets.CanBeSatOnForPlayers[Type] = true;
        TileID.Sets.CanBeSatOnForNPCs[Type] = Model != TileID.Benches;
    }

    private static bool Near(int i, int j) => Main.LocalPlayer.IsWithinSnappngRangeToTile(i, j, 40);
    public override bool HasSmartInteract(int i, int j, SmartInteractScanSettings settings) => Near(i, j);

    public override void ModifySittingTargetInfo(int i, int j, ref TileRestingInfo info)
    {
        Tile tile = Main.tile[i, j];
        // При клике по нижней половине садимся на ту же высоту, что и при клике по спинке.
        info.AnchorTilePosition = new Point(i, j - tile.TileFrameY / 18);
        if (Model == TileID.Benches)
        {
            info.TargetDirection = info.RestingEntity?.direction ?? 1;
            info.DirectionOffset = 0;
            info.VisualOffset.Y = 4;
        }
        else
        {
            info.TargetDirection = tile.TileFrameX >= 18 ? 1 : -1;
            info.ExtraInfo.IsAToilet = Model == TileID.Toilets;
        }
    }

    public override bool RightClick(int i, int j)
    {
        if (!Near(i, j)) return false;
        Player p = Main.LocalPlayer;
        p.GamepadEnableGrappleCooldown();
        p.sitting.SitDown(p, i, j);
        return true;
    }

    public override void MouseOver(int i, int j)
    {
        if (Near(i,j)) base.MouseOver(i, j);
    }
}

public sealed class AshenWoodChairTile : AshSeat { protected override int Model => TileID.Chairs; }
public sealed class AshenWoodToiletTile : AshSeat { protected override int Model => TileID.Toilets; }
public sealed class AshenWoodSofaTile : AshSeat { protected override int Model => TileID.Benches; }

public sealed class AshenWoodBedTile : AshFurnitureTile
{
    protected override int Model => TileID.Beds;
    protected override void Configure()
    {
        TileID.Sets.CanBeSleptIn[Type] = true;
        TileID.Sets.IsValidSpawnPoint[Type] = true;
    }

    public override void ModifySmartInteractCoords(ref int width, ref int height, ref int frameWidth,
        ref int frameHeight, ref int extraY) => width = 2;

    public override bool RightClick(int i, int j)
    {
        Player p = Main.LocalPlayer;
        // Изголовье отвечает за сон. Встроенный метод учитывает направление кровати.
        if (!Player.IsHoveringOverABottomSideOfABed(i, j))
        {
            if (!p.IsWithinSnappngRangeToTile(i, j, 96)) return false;
            p.GamepadEnableGrappleCooldown();
            p.sleeping.StartSleeping(p, i, j);
            return true;
        }

        // Изножье меняет точку возрождения только в подходящей комнате.
        Tile t = Main.tile[i, j];
        int x = i - t.TileFrameX % 72 / 18 + (t.TileFrameX < 72 ? 2 : 1);
        int y = j - t.TileFrameY / 18 + 2;
        p.FindSpawn();
        if (p.SpawnX == x && p.SpawnY == y)
        {
            p.RemoveSpawn();
            Main.NewText(Language.GetTextValue("Game.SpawnPointRemoved"), 255, 240, 20);
        }
        else if (Player.CheckSpawn(x, y))
        {
            p.ChangeSpawn(x, y);
            Main.NewText(Language.GetTextValue("Game.SpawnPointSet"), 255, 240, 20);
        }
        return true;
    }

    public override void MouseOver(int i, int j)
    {
        base.MouseOver(i, j);
        if (!Player.IsHoveringOverABottomSideOfABed(i, j))
            Main.LocalPlayer.cursorItemIconID = ItemID.SleepingIcon;
    }
}

public sealed class AshenWoodClockTile : AshFurnitureTile
{
    protected override int Model => TileID.GrandfatherClocks;
    protected override void Configure() => TileID.Sets.Clock[Type] = true;

    public override bool RightClick(int i, int j)
    {
        // Отсчёт дня в Terraria начинается в 04:30, ночи в 19:30.
        int m = ((int)(Main.time / 60) + (Main.dayTime ? 270 : 1170)) % 1440;
        Main.NewText($"{m / 60:00}:{m % 60:00}", 160, 245, 232);
        return true;
    }
}
