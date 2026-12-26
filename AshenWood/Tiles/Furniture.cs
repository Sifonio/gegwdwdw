using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ObjectData;
using Terraria.GameContent.ObjectInteractions;

namespace gegwdwdw;

// Размеры, точки крепления, повороты и правила размещения берём у аналога из Terraria.
// Текстуры и предметы свои. У открытой двери тот же предмет, что и у закрытой.
public abstract class AshFurnitureTile : ModTile
{
    protected abstract int Model { get; }
    protected virtual string ItemName => Name[..^4];
    protected ModItem Furniture => Mod.Find<ModItem>(ItemName);
    public override string Texture => $"{Mod.Name}/AshenWood/Tiles/{Name}";

    public sealed override void SetStaticDefaults()
    {
        int n = Model;
        Main.tileFrameImportant[Type] = true;
        Main.tileNoAttach[Type] = Main.tileNoAttach[n];
        Main.tileLavaDeath[Type] = Main.tileLavaDeath[n];
        Main.tileWaterDeath[Type] = Main.tileWaterDeath[n];
        Main.tileObsidianKill[Type] = Main.tileObsidianKill[n];
        Main.tileTable[Type] = Main.tileTable[n];
        Main.tileSolidTop[Type] = Main.tileSolidTop[n];
        Main.tileSolid[Type] = Main.tileSolid[n];
        Main.tileBlockLight[Type] = Main.tileBlockLight[n];
        TileID.Sets.HasOutlines[Type] = TileID.Sets.HasOutlines[n];
        TileID.Sets.DisableSmartCursor[Type] = TileID.Sets.DisableSmartCursor[n];
        TileID.Sets.IgnoredByNpcStepUp[Type] = TileID.Sets.IgnoredByNpcStepUp[n];
        TileID.Sets.InteractibleByNPCs[Type] = TileID.Sets.InteractibleByNPCs[n];
        DustType = DustID.WoodFurniture;
        AdjTiles = new[] { n };

        // Жильё NPC проверяется отдельно от рецептов.
        MatchHousing(ref TileID.Sets.RoomNeeds.CountsAsChair);
        MatchHousing(ref TileID.Sets.RoomNeeds.CountsAsTable);
        MatchHousing(ref TileID.Sets.RoomNeeds.CountsAsDoor);
        MatchHousing(ref TileID.Sets.RoomNeeds.CountsAsTorch);

        TileObjectData.newTile.CopyFrom(TileObjectData.GetTileData(n, 0));
        Configure();
        TileObjectData.addTile(Type);
        RegisterItemDrop(Furniture.Type);
        AddMapEntry(MapColor, Furniture.DisplayName, MapName);
    }

    private void MatchHousing(ref int[] list)
    {
        if (Array.IndexOf(list, Model) >= 0) AddToArray(ref list);
    }

    protected virtual void Configure() { }
    protected virtual Color MapColor => new(135, 117, 101);
    protected virtual string MapName(string text, int i, int j) => text;

    public override bool HasSmartInteract(int i, int j, SmartInteractScanSettings settings) =>
        TileID.Sets.HasOutlines[Type];

    public override void MouseOver(int i, int j)
    {
        if (!TileID.Sets.HasOutlines[Type]) return;
        var p = Main.LocalPlayer;
        p.noThrow = 2;
        p.cursorItemIconEnabled = true;
        p.cursorItemIconID = Furniture.Type;
    }
}

public sealed class AshenWoodBathtubTile : AshFurnitureTile { protected override int Model => TileID.Bathtubs; }
public sealed class AshenWoodBookcaseTile : AshFurnitureTile { protected override int Model => TileID.Bookcases; }
public sealed class AshenWoodPianoTile : AshFurnitureTile { protected override int Model => TileID.Pianos; }
public sealed class AshenWoodTableTile : AshFurnitureTile { protected override int Model => TileID.Tables; }
public sealed class AshenWoodWorkBenchTile : AshFurnitureTile { protected override int Model => TileID.WorkBenches; }

public sealed class AshenWoodSinkTile : AshFurnitureTile
{
    protected override int Model => TileID.Sinks;
    protected override void Configure() => TileID.Sets.CountsAsWaterSource[Type] = true;
}

public sealed class AshenWoodPlatformTile : AshFurnitureTile
{
    protected override int Model => TileID.Platforms;
    protected override void Configure()
    {
        TileID.Sets.Platforms[Type] = true;
        Main.tileLighted[Type] = true;
    }
    public override bool Slope(int i, int j) => true;
}

// Terraria сама открывает и закрывает двери, включая действия NPC и сетевую синхронизацию.
public sealed class AshenWoodDoorTile : AshFurnitureTile
{
    protected override int Model => TileID.ClosedDoor;
    protected override void Configure()
    {
        TileID.Sets.OpenDoorID[Type] = ModContent.TileType<AshenWoodDoorOpenTile>();
        TileID.Sets.NotReallySolid[Type] = true;
        TileID.Sets.DrawsWalls[Type] = true;
    }
}

public sealed class AshenWoodDoorOpenTile : AshFurnitureTile
{
    protected override int Model => TileID.OpenDoor;
    protected override string ItemName => nameof(AshenWoodDoor);
    protected override void Configure()
    {
        TileID.Sets.CloseDoorID[Type] = ModContent.TileType<AshenWoodDoorTile>();
        TileID.Sets.HousingWalls[Type] = true;
    }
}
