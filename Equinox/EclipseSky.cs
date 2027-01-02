using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;
using static System.MathF;
using static gegwdwdw.Equinox.Pattern;

namespace gegwdwdw.Equinox;

// Отдельный слой за бойцами и снарядами. Никаких изменений времени суток,
// освещения мира, погоды или интерфейса других игроков.
public sealed class EclipseSky : ModSystem
{
    public override void PostDrawTiles()
    {
        if (Main.dedServ || Main.gameMenu || Main.LocalPlayer.dead || Main.LocalPlayer.ghost) return;
        int slot = NPC.FindFirstNPC(ModContent.NPCType<Aster>());
        Aster boss = Aster.Find(slot);
        if (boss == null || boss.Act == Move.Exit || boss.Phase == 0) return;
        float range = Main.LocalPlayer.Distance(boss.NPC.Center);
        if (range >= Reach) return;
        var b = Main.spriteBatch;
        b.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp,
            DepthStencilState.None, RasterizerState.CullNone);
        try { SkyArt.Backdrop(b, boss, 1 - Ease(Reach * .7f, Reach, range)); }
        finally { b.End(); }
        if (!boss.ArenaActive) return;
        // Применяем ту же матрицу камеры, что и при отрисовке NPC, включая зум.
        b.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp,
            DepthStencilState.None, RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
        try { SkyArt.DrawArena(b, boss, Main.screenPosition); }
        finally { b.End(); }
    }
}

internal static partial class SkyArt
{
    internal static void Backdrop(SpriteBatch b, Aster boss, float vicinity)
    {
        int t = boss.Tick;
        float moon = boss.Act == Move.Ascend ? Ease(32, 155, t) : boss.Phase == 4 ? 1 : 0;
        float night = boss.Act == Move.Requiem ? Ease(0, 173, t) : 0;
        float alpha = vicinity * (boss.Act == Move.Enter ? Ease(0, 60, t) : 1);
        if (boss.Act == Move.Requiem) alpha *= 1 - Ease(Shatter, RequiemTicks, t);
        float w = Main.screenWidth, h = Main.screenHeight;
        float shade = .11f + .11f * moon + .33f * night;
        Line(b, new Vector2(0, h * .5f), new Vector2(w, h * .5f), h + 2,
            new Color(17, 15, 54) * (shade * alpha));
        float time = Main.GlobalTimeWrappedHourly;
        for (int j = 0; j < 66; j++)
        {
            float u = (j * .618034f - Main.screenPosition.X * .00007f + time * .004f);
            float v = (j * .38197f + Sin(j * 9.71f) * .31f - Main.screenPosition.Y * .00008f - time * .013f);
            Vector2 pos = new((u - System.MathF.Floor(u)) * w, (v - System.MathF.Floor(v)) * h);
            float strength = alpha * (.22f + .18f * Sin(time * 2.4f + j * 7.3f)) * (.55f + moon);
            Color tone = j % 4 == 0 ? Gold : Pearl;
            Line(b, pos, pos + new Vector2(0, j % 5 == 0 ? 6 : 2), 2f, tone * strength);
            if (j % 5 == 0) Line(b, pos + new Vector2(-2, 3), pos + new Vector2(3, 3), 1.6f, tone * strength);
        }
        if (moon <= 0) return;
        for (int j = 0; j < 4; j++)
        {
            float u = (time * .38f + j * .25f) % 1;
            float k = alpha * moon * Sin(u * PI);
            Vector2 tip = new((j * .28f + .37f - u * .58f) * w, u * h * .74f);
            Vector2 axis = new(-.81f, .59f);
            for (int i = 0; i < 7; i++)
            {
                Vector2 at = tip - axis * (i * 13);
                Line(b, at, at - axis * 13, 1.8f, Ice * (k * (.34f - .046f * i)));
            }
            Line(b, tip, tip + axis * 4f, 2f, Pearl * k);
        }
    }
}
