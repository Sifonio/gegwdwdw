using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using gegwdwdw.Content.Biomes;
using gegwdwdw.Content.Tiles;

namespace gegwdwdw.MarshSpirits;

// Состояние мира, маршрут светляка и появление духов.
// Внизу файла класс Shore ищет землю, воду и свободное место.
// Чтобы настроить естественное появление, открой Shore.Spawn.

// Все координаты маршрута в тайлах. Фон AshenSky движется с параллаксом,
// поэтому его арка сама по себе не даёт неподвижной точки в мире.
public sealed class MarshWorld : ModSystem
{
    public static bool ChoirDown
    {
        get; private set;
    }
    public static Point Arch
    {
        get; private set;
    }
    public static Point Descent
    {
        get; private set;
    }
    internal static bool Host => Main.netMode != NetmodeID.MultiplayerClient;
    private int guideCooldown;
    // Убираем NPC без смерти и добычи. В сетевой игре сообщаем клиентам номер его слота.
    internal static void Vanish(NPC n)
    {
        n.active = false;
        if (Main.netMode == NetmodeID.Server)
            NetMessage.SendData(MessageID.SyncNPC, -1, -1, null, n.whoAmI);
    }

    // Сбрасываем флаги между мирами, чтобы победа над Хором не переносилась в другой мир.
    public override void ClearWorld()
    {
        ChoirDown = false;
        Arch = Descent = Point.Zero;
        guideCooldown = 0;
    }

    // Вызвать после завершения всего боя с Хором, если босс состоит из нескольких NPC.
    public static void MarkChoirDefeated()
    {
        if (!Host || ChoirDown)
            return;
        ChoirDown = true;
        Sync();
    }

    // Начало и конец записаны в тайлах. Point.Zero очищает соответствующую метку.
    public static void SetRoute(Point arch, Point descent)
    {
        if (!Host)
            return;
        Arch = arch;
        Descent = descent;
        Sync();
    }

    private static void Sync()
    {
        if (Main.netMode == NetmodeID.Server)
            NetMessage.SendData(MessageID.WorldData);
    }

    // Ключи choir, arch, descent используются и при чтении старых миров.
    public override void SaveWorldData(TagCompound tag)
    {
        tag["choir"] = ChoirDown;
        tag["arch"] = Arch;
        tag["descent"] = Descent;
    }

    public override void LoadWorldData(TagCompound tag)
    {
        ChoirDown = tag.GetBool("choir");
        Arch = tag.Get<Point>("arch");
        Descent = tag.Get<Point>("descent");
    }

    // Порядок записи и чтения должен совпадать. Сначала флаг босса, затем две пары X и Y.
    public override void NetSend(BinaryWriter w)
    {
        w.Write(ChoirDown);
        w.Write(Arch.X);
        w.Write(Arch.Y);
        w.Write(Descent.X);
        w.Write(Descent.Y);
    }

    public override void NetReceive(BinaryReader r)
    {
        ChoirDown = r.ReadBoolean();
        Arch = new Point(r.ReadInt32(), r.ReadInt32());
        Descent = new Point(r.ReadInt32(), r.ReadInt32());
    }

    // Проверяем маршрут каждые 90 тиков. guideCooldown считает именно такие проверки,
    // поэтому значение 15 означает интервал примерно в 22,5 секунды.
    public override void PostUpdateWorld()
    {
        if (!Host || Main.gameMenu || Main.GameUpdateCount % 90 != 0)
            return;
        if (guideCooldown > 0)
        {
            guideCooldown--;
            return;
        }
        if (NPC.AnyNPCs(ModContent.NPCType<MarshGuide>()))
            return;
        foreach (var p in Main.ActivePlayers)
        {
            if (p.dead || !p.InModBiome<AshenBiome>() || p.position.Y > (Main.worldSurface + 32) * 16)
                continue;
            Point a = Arch, b = Descent;
            if (a == Point.Zero || b == Point.Zero)
            {
                if (!Shore.Trail(p, out a, out b))
                    continue;
            }
            if (Vector2.DistanceSquared(p.Center, a.ToWorldCoordinates()) > 520 * 520 || a == b)
                continue;
            NPC.NewNPC(new Terraria.DataStructures.EntitySource_Misc("MarshTrail"),
                a.X * 16 + 8, a.Y * 16 - 14, ModContent.NPCType<MarshGuide>(), 0, a.X, a.Y, b.X, b.Y);
            guideCooldown = 15;
            break;
        }
    }

    // Выстрел после обновления всех NPC. Даже если моль обновилась раньше
    // Собирателя в тот же тик, создание тени успеет отложить её атаку.
    public override void PostUpdateNPCs()
    {
        if (!Host)
            return;
        foreach (var n in Main.ActiveNPCs)
            if (n.ModNPC is Glasswing moth)
                moth.ReleaseIfReady();
    }
}

// Если внутреннее имя босса другое, укажи его здесь или вызови MarkChoirDefeated из его кода.
public sealed class ChoirEvent : GlobalNPC
{
    public override void OnKill(NPC npc)
    {
        if (npc.boss && npc.ModNPC?.Mod == Mod && npc.ModNPC.Name is "Choir" or "TheChoir" or "MarshChoir")
            MarshWorld.MarkChoirDefeated();
    }
}

// Разметить можно в одиночной игре, до переноса мира на сервер.
// В одиночной игре поставь героя в точку маршрута и введи команду. Координаты берём у ног.
public sealed class MarshRouteCommand : ModCommand
{
    public override string Command => "marshroute";
    public override string Usage => "/marshroute arch | descent | reset";
    public override string Description => "Маршрут светляка от арки до спуска";
    public override CommandType Type => CommandType.Chat;
    public override void Action(CommandCaller caller, string input, string[] args)
    {
        if (Main.netMode != NetmodeID.SinglePlayer)
        {
            caller.Reply("Разметь маршрут в одиночной игре.");
            return;
        }
        Point pos = caller.Player.Bottom.ToTileCoordinates();
        switch (args.Length == 1 ? args[0] : "")
        {
            case "arch":
                MarshWorld.SetRoute(pos, MarshWorld.Descent);
                break;
            case "descent":
                MarshWorld.SetRoute(MarshWorld.Arch, pos);
                break;
            case "reset":
                MarshWorld.SetRoute(Point.Zero, Point.Zero);
                break;
            default:
                caller.Reply(Usage);
                return;
        }
        caller.Reply($"Арка {MarshWorld.Arch}  →  Спуск {MarshWorld.Descent}", Color.Aquamarine);
    }
}

// Общие проверки для AI и спавна. Радиус сектора задан в пикселях.
internal static class Shore
{
    internal const int Radius = 35 * 16;
    internal static bool Clear(Vector2 a, Vector2 b) => Collision.CanHitLine(a, 1, 1, b, 1, 1);
    internal static bool Free(Vector2 center, int w, int h) =>
        !Collision.SolidCollision(center - new Vector2(w / 2, h / 2), w, h);
    // x и y в пикселях. above и below задают количество тайлов для поиска, top возвращает высоту пола.
    internal static bool Floor(float x, float y, int above, int below, out float top)
    {
        top = 0;
        int tx = (int)(x / 16), ty = (int)(y / 16);
        if (!WorldGen.InWorld(tx, ty, 15))
            return false;
        for (int j = ty - above; j <= ty + below; j++)
        {
            if (!WorldGen.SolidTile(tx, j) || WorldGen.SolidTile(tx, j - 1))
                continue;
            top = j * 16;
            return true;
        }
        return false;
    }

    // Низкая волна идёт по верхней кромке грунта. У каждого шага есть
    // предел высоты в один блок. На отвесе или у разрыва волна гаснет.
    internal static bool RippleFloor(float x, float previous, out float top)
    {
        top = 0;
        int tx = (int)(x / 16), row = (int)(previous / 16);
        if (!WorldGen.InWorld(tx, row, 15))
            return false;
        static bool GroundTile(Tile t) => t.HasUnactuatedTile && Main.tileSolid[t.TileType]
            && !Main.tileSolidTop[t.TileType];
        for (int j = row - 1; j <= row + 1; j++)
        {
            Tile tile = Main.tile[tx, j];
            if (!GroundTile(tile))
                continue;
            if (GroundTile(Main.tile[tx, j - 1]))
                return false;
            float u = x - tx * 16;
            float offset = tile.IsHalfBlock ? 8f : tile.Slope switch
            {
                SlopeType.SlopeDownLeft => u,
                SlopeType.SlopeDownRight => 16f - u,
                _ => 0f
            };
            top = j * 16 + offset;
            return Math.Abs(top - previous) <= 16.01f;
        }
        return false;
    }

    // Ищем рядом открытую поверхность воды. Зазор сверху нужен Омутнице для вертикального прыжка.
    internal static bool Water(float x, float y, int range, out Vector2 surface)
    {
        int cx = (int)(x / 16), cy = (int)(y / 16);
        surface = default;
        if (!WorldGen.InWorld(cx, cy, 24))
            return false;
        for (int d = 0; d <= range; d++)
            for (int side = -1; side <= 1; side += 2)
            {
                if (d == 0 && side == 1)
                    continue;
                int i = cx + d * side;
                for (int j = cy - 10; j <= cy + 10; j++)
                {
                    Tile a = Main.tile[i, j];
                    if (a.LiquidAmount < 40 || a.LiquidType != LiquidID.Water ||
                        Main.tile[i, j - 1].LiquidAmount >= 40 || WorldGen.SolidTile(i, j))
                        continue;
                    float px = d == 0 ? x : i * 16 + 8;
                    var q = new Vector2(px, j * 16 + 16 - a.LiquidAmount * 16f / 255);
                    if (!Free(q - new Vector2(0, 49), 26, 116))
                        continue;
                    surface = q;
                    return true;
                }
            }
        return false;
    }

    // Когда меток нет, ищем реальный перепад грунта рядом с игроком.
    internal static bool Trail(Player p, out Point from, out Point to)
    {
        from = to = default;
        int dir = p.direction < 0 ? -1 : 1;
        for (int sign = 1; sign >= -1; sign -= 2)
        {
            int dx = dir * sign, x = (int)(p.Center.X / 16) + dx * 3;
            if (!Floor(x * 16 + 8, p.Bottom.Y, 3, 6, out float start))
                continue;
            for (int d = 7; d <= 38; d++)
            {
                int xx = x + d * dx;
                if (!Floor(xx * 16 + 8, start, 1, 13, out float end) || end < start + 48)
                    continue;
                from = new Point(x, (int)start / 16);
                to = new Point(xx, (int)end / 16);
                return true;
            }
        }
        return false;
    }

    // Для спавна считаем всех NPC того же вида в секторе. При сближении уже живых
    // врагов before оставляет приоритет за меньшими номерами слотов.
    internal static bool Space(int type, Vector2 center, int limit, int before = int.MaxValue)
    {
        foreach (NPC n in Main.ActiveNPCs)
            if (n.whoAmI < before && n.type == type && n.DistanceSQ(center) <= Radius * Radius && --limit == 0)
                return false;
        return true;
    }

    // Числа ниже задают относительный вес в общем списке появления NPC биома.
    internal static float Spawn(SpiritMob mob, NPCSpawnInfo info)
    {
        if (info.PlayerSafe || info.PlayerInTown || info.Invasion || info.Sky ||
            !info.Player.InModBiome<AshenBiome>() || info.SpawnTileY > Main.worldSurface + 32)
            return 0;
        int x = info.SpawnTileX, y = info.SpawnTileY;
        if (!WorldGen.InWorld(x, y, 30))
            return 0;
        int tile = Main.tile[x, y].TileType;
        // Список блоков поверхности для наземных духов. Водная Омутница проверяется отдельно.
        bool ash = tile == ModContent.TileType<AshenGrassTile>() || tile == ModContent.TileType<AshenSoilTile>()
            || tile == ModContent.TileType<AshenStoneTile>();
        var at = new Vector2(x * 16 + 8, y * 16);
        bool wet = info.Water || Main.tile[x, y - 1].LiquidAmount > 64;
        bool night = !Main.dayTime;
        if (!ash && !wet)
            return 0;
        int cap = mob is Glasswing or Mossling ? 2 : 1;
        if (!Space(mob.Type, at, cap) || !Space(mob.Type, info.Player.Center, cap))
            return 0;

        if (mob is Undertow)
            return (night || Main.time >= 50400) && Water(at.X, at.Y, 5, out _) ? .46f : 0;
        if (wet)
            return 0;
        bool open = Free(at - new Vector2(0, 64), 50, 124);
        // Чем выше число, тем чаще игра выбирает этот вид среди подходящих кандидатов.
        return mob switch
        {
            Mossling when !night => Main.hardMode ? .14f : .45f,
            Ringer when night && ((MarshWorld.Arch != Point.Zero && Vector2.Distance(at, MarshWorld.Arch.ToWorldCoordinates()) < 320)
              || (open && Water(at.X, at.Y, 15, out _))) => .31f,
            Mourner when night && open && MarshWorld.ChoirDown => .20f,
            Glasswing when Main.hardMode && open && Free(at - new Vector2(0, 132), 128, 120) => .32f,
            NameStealer when night && NPC.downedMechBossAny && open => .19f,
            _ => 0
        };
    }
}
