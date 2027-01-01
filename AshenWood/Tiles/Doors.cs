using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.Enums;
using Terraria.GameContent.ObjectInteractions;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace gegwdwdw;

// Открытие, закрытие и отрисовка целиком штатные. Состояния связаны через
// OpenDoorID / CloseDoorID, у обоих один предмет и прежние имена в мире.
public abstract class AshenDoorBase : ModTile
{
    public override string Texture => $"{Mod.Name}/AshenWood/Tiles/{Name}";

    protected void SetDoorDefaults(int model)
    {
        Main.tileFrameImportant[Type] = true;
        Main.tileLavaDeath[Type] = true;
        TileID.Sets.HasOutlines[Type] = true;
        TileID.Sets.DisableSmartCursor[Type] = true;
        AddToArray(ref TileID.Sets.RoomNeeds.CountsAsDoor);
        AdjTiles = new[] { model };
        DustType = DustID.WoodFurniture;
        AddMapEntry(new Color(135, 117, 101), ModContent.GetInstance<AshenWoodDoor>().DisplayName);
    }

    public override bool HasSmartInteract(int i, int j, SmartInteractScanSettings settings) => true;

    public override void NumDust(int i, int j, bool fail, ref int num) => num = 1;

    public override void MouseOver(int i, int j)
    {
        Player player = Main.LocalPlayer;
        player.noThrow = 2;
        player.cursorItemIconEnabled = true;
        player.cursorItemIconID = ModContent.ItemType<AshenWoodDoor>();
    }
}

public sealed class AshenWoodDoorTile : AshenDoorBase
{
    public override void SetStaticDefaults()
    {
        SetDoorDefaults(TileID.ClosedDoor);
        Main.tileBlockLight[Type] = true;
        Main.tileSolid[Type] = true;
        Main.tileNoAttach[Type] = true;
        TileID.Sets.NotReallySolid[Type] = true;
        TileID.Sets.DrawsWalls[Type] = true;
        TileID.Sets.OpenDoorID[Type] = ModContent.TileType<AshenWoodDoorOpenTile>();

        // Закрытая дверь 1x3. Игра выбирает одну из трёх колонок для каждого ряда.
        TileObjectData.newTile.CopyFrom(TileObjectData.GetTileData(TileID.ClosedDoor, 0));
        TileObjectData.addTile(Type);
    }
}

public sealed class AshenWoodDoorOpenTile : AshenDoorBase
{
    public override void SetStaticDefaults()
    {
        SetDoorDefaults(TileID.OpenDoor);
        Main.tileSolid[Type] = false;
        Main.tileNoSunLight[Type] = true;
        TileID.Sets.HousingWalls[Type] = true;
        TileID.Sets.CloseDoorID[Type] = ModContent.TileType<AshenWoodDoorTile>();
        TileID.Sets.DrawTileInSolidLayer[Type] = true;
        RegisterItemDrop(ModContent.ItemType<AshenWoodDoor>(), 0);

        // Данные OpenDoor нельзя копировать как для обычной мебели.
        // В обоих направлениях опоры нужны только на стороне петель.
        TileObjectData data = TileObjectData.newTile;
        data.Width = 2;
        data.Height = 3;
        data.Origin = new Point16(0, 0);
        data.AnchorTop = new AnchorData(AnchorType.SolidTile, 1, 0);
        data.AnchorBottom = new AnchorData(AnchorType.SolidTile, 1, 0);
        data.UsesCustomCanPlace = true;
        data.LavaDeath = true;
        data.CoordinateHeights = new[] { 16, 16, 16 };
        data.CoordinateWidth = 16;
        data.CoordinatePadding = 2;
        data.StyleHorizontal = true;
        data.StyleMultiplier = 2;
        data.StyleWrapLimit = 2;
        data.Direction = TileObjectDirection.PlaceRight;

        // Правая створка, верхний ряд уже задан основной конфигурацией.
        for (short row = 1; row < 3; row++)
        {
            TileObjectData.newAlternate.CopyFrom(data);
            TileObjectData.newAlternate.Origin = new Point16((short)0, row);
            TileObjectData.addAlternate(0);
        }

        // Левая створка, петли во втором столбце, включая оба крепления.
        for (short row = 0; row < 3; row++)
        {
            TileObjectData.newAlternate.CopyFrom(data);
            TileObjectData.newAlternate.Origin = new Point16((short)1, row);
            TileObjectData.newAlternate.AnchorTop = new AnchorData(AnchorType.SolidTile, 1, 1);
            TileObjectData.newAlternate.AnchorBottom = new AnchorData(AnchorType.SolidTile, 1, 1);
            TileObjectData.newAlternate.Direction = TileObjectDirection.PlaceLeft;
            TileObjectData.addAlternate(1);
        }
        TileObjectData.addTile(Type);
    }
}
