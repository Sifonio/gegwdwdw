using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;

namespace gegwdwdw.Common.Systems
{
    public partial class AshenBiomePass
    {
        // Один непрерывный просвет на столбец. Свод и дно сужаются перед
        // препятствием, поэтому внутри зала не висят обрезанные жилы и водоёмы.
        private static void CarveGrottos(int left, int right, int[] edge, int seed,
            ushort soil, ushort stone, ushort soilWall, ushort stoneWall)
        {
            int width = right - left + 1;
            int top = (int)Main.worldSurface + 38;
            int bottom = Math.Min((int)Main.rockLayer + 85, Main.maxTilesY - 206);
            if (width < 92 || bottom - top < 58)
                return;

            // Запас в два блока вокруг чужих материалов, построек, проводки и жидкости.
            bool[,] blocked = new bool[width, bottom - top + 1];
            for (int x = left; x <= right; x++)
            for (int y = top; y <= bottom; y++)
            {
                Tile tile = Main.tile[x, y];
                if (y < edge[x - left] - 14 && tile.LiquidAmount == 0 &&
                    !tile.RedWire && !tile.BlueWire && !tile.GreenWire && !tile.YellowWire &&
                    !tile.HasActuator && !tile.IsActuated &&
                    (!tile.HasTile || tile.TileType == soil || tile.TileType == stone) &&
                    (tile.WallType == 0 || tile.WallType == soilWall || tile.WallType == stoneWall))
                    continue;

                for (int dx = Math.Max(left, x - 2); dx <= Math.Min(right, x + 2); dx++)
                for (int dy = Math.Max(top, y - 2); dy <= Math.Min(bottom, y + 2); dy++)
                    blocked[dx - left, dy - top] = true;
            }

            var rooms = new List<Rectangle>();
            int[] roof = new int[81], floor = new int[81];
            int[] bestRoof = new int[81], bestFloor = new int[81];
            int count = Math.Max(1, width / 100);
            for (int n = 0; n < count; n++)
            {
                int best = 0;
                Rectangle chosen = default;
                for (int attempt = 0; attempt < 320; attempt++)
                {
                    int id = n * 320 + attempt;
                    int radius = 26 + (int)(15 * Corner(id, 1, seed));
                    int cx = left + 44 + (int)((width - 88) * Corner(id, 2, seed));
                    int cy = top + 26 + (int)((bottom - top - 52) * Corner(id, 3, seed));
                    if (Main.tile[cx, cy].HasTile || blocked[cx - left, cy - top])
                        continue;

                    var area = new Rectangle(cx - radius, cy - 25, radius * 2 + 1, 50);
                    if (rooms.Exists(room => room.Intersects(area)))
                        continue;

                    // Две асимметричные дуги с карнизами и переменной высотой.
                    int height = 13 + (int)(6 * Corner(id, 4, seed));
                    for (int k = 0; k < area.Width; k++)
                    {
                        int x = area.X + k;
                        double u = (double)(k - radius) / radius;
                        double arch = Math.Sqrt(Math.Max(0, 1 - u * u));
                        int mid = cy + (int)(3 * Math.Sin(x * .13 + n));
                        int up = (int)(arch * (height + 8 * PatchNoise(x, cy, 9, 6, seed) - 5));
                        int down = (int)(arch * (8 + 8 * PatchNoise(x, cy, 13, 8, seed + 3)));
                        int a = mid, b = mid;
                        while (a > mid - up && !blocked[x - left, a - 1 - top]) a--;
                        while (b < mid + down && !blocked[x - left, b - top]) b++;
                        roof[k] = a;
                        floor[k] = b;
                    }

                    // Смягчаем перепады в обе стороны, только уменьшая выемку.
                    for (int k = 1; k < area.Width; k++) Narrow(k, k - 1);
                    for (int k = area.Width - 2; k >= 0; k--) Narrow(k, k + 1);
                    int air = 0, rock = 0, broad = 0;
                    for (int k = 0; k < area.Width; k++)
                    {
                        if (floor[k] - roof[k] >= 16) broad++;
                        for (int y = roof[k]; y < floor[k]; y++)
                            if (Main.tile[area.X + k, y].HasTile) rock++;
                            else air++;
                    }
                    int score = Math.Min(air * 3, rock + air) + broad * 18 + Math.Min(rock, 450);
                    if (broad < 18 || air < 90 || rock < 130 || score <= best)
                        continue;

                    best = score;
                    chosen = area;
                    Array.Copy(roof, bestRoof, area.Width);
                    Array.Copy(floor, bestFloor, area.Width);
                }

                if (best == 0)
                    continue;

                rooms.Add(chosen);
                for (int k = 0; k < chosen.Width; k++)
                {
                    int x = chosen.X + k;
                    int rim = 1 + (int)(4 * PatchNoise(x, chosen.Y, 6, 5, seed + 7));
                    for (int y = bestRoof[k]; y < bestFloor[k]; y++)
                    {
                        Tile tile = Main.tile[x, y];
                        if (tile.HasTile)
                            tile.ClearTile();
                        // По краям оставляем тёмный ободок стен перед панорамой.
                        if (y >= bestRoof[k] + rim && y < bestFloor[k] - rim &&
                            (tile.WallType == soilWall || tile.WallType == stoneWall))
                            tile.WallType = 0;
                    }
                }
            }

            void Narrow(int k, int neighbor)
            {
                roof[k] = Math.Max(roof[k], roof[neighbor] - 2);
                floor[k] = Math.Min(floor[k], floor[neighbor] + 2);
            }
        }
    }
}
