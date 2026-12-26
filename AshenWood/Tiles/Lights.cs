using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ObjectData;

namespace gegwdwdw;

// Левая половина PNG горит, правая погашена. Свет и провода используют тот же кадр.
public abstract class AshLight : AshFurnitureTile
{
    private int width, height;
    protected override Color MapColor => new(107, 218, 210);

    protected override void Configure()
    {
        Main.tileLighted[Type] = true;
        TileID.Sets.IsAMechanism[Type] = true;
        TileObjectData data = TileObjectData.newTile;
        width = data.Width;
        height = data.Height;
        data.StyleHorizontal = true;
        data.StyleMultiplier = data.StyleWrapLimit = 2;
    }

    public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
    {
        Tile t = Main.tile[i,j];
        if (t.TileFrameX >= width * 18) return;
        int row = Model is TileID.Chandeliers or TileID.HangingLanterns ? 1 : 0;
        if (t.TileFrameY / 18 != row) return;
        float f = Model == TileID.Candles ? .75f : 1f;
        r = .36f*f;
        g = .93f*f;
        b = .88f*f;
    }

    public override void HitWire(int i, int j)
    {
        Tile t = Main.tile[i, j];
        int span = width * 18;
        int x = i - t.TileFrameX % span / 18, y = j - t.TileFrameY / 18;
        short delta = (short)(t.TileFrameX >= span ? -span : span);
        for (int u = x; u < x + width; u++)
        for (int v = y; v < y + height; v++)
        {
            Tile part = Main.tile[u, v];
            if (!part.HasTile || part.TileType != Type) continue;
            part.TileFrameX += delta;
            if (Wiring.running) Wiring.SkipWire(u, v);
        }
        if (Main.netMode != NetmodeID.SinglePlayer)
            NetMessage.SendTileSquare(-1, x, y, width, height);
    }
}

public sealed class AshenWoodCandleTile : AshLight { protected override int Model => TileID.Candles; }
public sealed class AshenWoodCandelabraTile : AshLight { protected override int Model => TileID.Candelabras; }
public sealed class AshenWoodLampTile : AshLight { protected override int Model => TileID.Lamps; }
public sealed class AshenWoodLanternTile : AshLight { protected override int Model => TileID.HangingLanterns; }
public sealed class AshenWoodChandelierTile : AshLight { protected override int Model => TileID.Chandeliers; }
