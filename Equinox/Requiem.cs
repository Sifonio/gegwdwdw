using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using static gegwdwdw.Equinox.Pattern;

namespace gegwdwdw.Equinox;

public sealed partial class Aster
{
    private void StartRequiem()
    {
        Clean(true);
        companion = -1;
        if (!Valid(NPC.target)) Pick(false);
        if (!Valid(NPC.target)) { Begin(Move.Exit); return; }
        Arena = new EclipseArena(Main.player[NPC.target].Center - Vector2.UnitY * 88f);
        Arena.Update(true);
        Begin(Move.Requiem);
        NPC.life = 1;
        NPC.chaseable = false;
        NPC.velocity *= .38f;
        EquinoxWorld.Tell("Requiem");
    }

    private void FinishRequiem()
    {
        if (!Host || completing) return;
        completing = true;
        Clean(true);
        if (Practice)
        {
            NPC.active = false;
            EquinoxWorld.Tell("TrialEnd");
            return;
        }

        // Единственное штатное завершение. PreKill передаёт победу миру один раз.
        NPC.dontTakeDamage = false;
        NPC.life = 0;
        NPC.checkDead();
        if (Main.netMode == NetmodeID.Server)
            NetMessage.SendData(MessageID.SyncNPC, number: NPC.whoAmI);
    }

    private void Requiem(Player target)
    {
        NPC.life = 1;
        NPC.dontTakeDamage = true;
        NPC.chaseable = false;
        NPC.ai[2] = Math.Min(Tick + 1, RequiemTicks);
        int t = Tick;
        if (t >= RequiemTicks)
        {
            NPC.velocity = Vector2.Zero;
            FinishRequiem();
            return;
        }

        // Печать неподвижна. Статуя смещается внутри неё, оставляя проход у края.
        Vector2 focus = target.Center - Vector2.UnitY * 205;
        if (Arena != null)
            focus = Arena.Center + Clamp(focus - Arena.Center, 215f);
        float speed = NPC.Distance(focus) > 510 ? 19 : 8;
        NPC.velocity = t >= Shatter ? NPC.velocity * .84f : Steer(focus - NPC.Center, NPC.velocity, speed);
        if (Host)
        {
            if (t % 120 == 0) NPC.netUpdate = true;
            if (t == FallStart || t == EclipseStart) Pick(true);
            LastPatterns(Main.player[NPC.target], t);
        }
        if (Main.dedServ) return;
        float light = 1 - Ease(Shatter, RequiemTicks, t);
        Lighting.AddLight(NPC.Center, light * .38f, light * .53f, light * .76f);
        if (t == 1 || t == FallStart || t == EclipseStart || t == Shatter)
            SoundEngine.PlaySound(SoundID.Item14 with { Volume = .50f, Pitch = t == Shatter ? -.68f : -.31f }, NPC.Center);
        if (t == 145 || t == 405 || t == 686 || t == 795)
            SoundEngine.PlaySound(SoundID.NPCHit4 with { Volume = .49f, Pitch = -.51f }, NPC.Center);
        if (t == 868)
            SoundEngine.PlaySound(SoundID.Item4 with { Volume = .46f, Pitch = .28f }, NPC.Center);
    }

    private void Crystal(Form form, Vector2 at, Vector2 axis, int sign)
    {
        // Вплотную к статуе спираль разворачивается от внешней кромки.
        // Так полёт прямо внутри босса не отключает сразу все семь лучей.
        Player target = Main.player[NPC.target];
        if (form == Form.Petal && target.Distance(NPC.Center) < 140 && target.Distance(at) < 112)
        {
            at = NPC.Center + axis * 328;
            axis = -axis;
        }
        // Пропускаем точку, если на ней стоит другой участник.
        for (int i = 0; i < Main.maxPlayers; i++)
        {
            Player p = Main.player[i];
            if (p.active && !p.dead && !p.ghost && Vector2.DistanceSquared(at, p.Center) < 112 * 112) return;
        }
        Fire(form, at, axis, 52, sign);
    }

    private void LastPatterns(Player p, int t)
    {
        // I. Встречные спирали. Две половины печати вращаются в разные стороны.
        if (t >= 18 && t < FallStart && (t - 18) % SpiralInterval == 0)
        {
            int index = (t - 18) / SpiralInterval;
            int sign = (index & 1) == 0 ? 1 : -1;
            float offset = sign * (.109f * index + .11f) + (sign < 0 ? .63f : 0);
            for (int i = 0; i < 7; i++)
            {
                Vector2 v = Vector2.UnitY.RotatedBy(offset + i * MathHelper.TwoPi / 7);
                Crystal(Form.Petal, NPC.Center + v * 66, v, sign);
            }
        }

        // II. Челноки из кристаллов проходят с двух сторон. Просвет смещается
        // на каждой волне, между ними из расколов статуи вылетают пять осколков.
        if (t >= FallStart && t < EclipseStart && (t - FallStart) % LoomInterval == 0)
        {
            int wave = (t - FallStart) / LoomInterval;
            int sign = (wave & 1) == 0 ? 1 : -1;
            int gap = (wave % 4) - 2;
            Vector2 focus = p.Center + Clamp(p.velocity * 32, 312);
            for (int j = -6; j <= 6; j++)
            {
                if (j == gap) continue;
                float y = j * 84 + sign * 18;
                Vector2 start = focus + new Vector2(-sign * (548 + 11 * Math.Abs(j)), y);
                Crystal(Form.Loom, start, Vector2.UnitX * sign, sign);
            }
        }
        if (t >= FallStart + 18 && t < EclipseStart && (t - FallStart - 18) % (2 * LoomInterval) == 0)
        {
            Vector2 aim = (p.Center + Clamp(p.velocity * 26, 212) - NPC.Center).SafeNormalize(Vector2.UnitY);
            for (int j = -2; j <= 2; j++)
            {
                Vector2 v = aim.RotatedBy(j * .31f);
                Crystal(Form.Petal, NPC.Center + v * 65, v, (j & 1) == 0 ? -1 : 1);
            }
        }

        // III. Вращающиеся венцы смыкаются вокруг запомненной позиции.
        // В каждом венце два широких прохода. Центр всегда остаётся пустым.
        if (t >= EclipseStart && t <= EclipseStart + 3 * RingInterval && (t - EclipseStart) % RingInterval == 0)
        {
            int wave = (t - EclipseStart) / RingInterval;
            int sign = (wave & 1) == 0 ? 1 : -1;
            Vector2 hub = p.Center + Clamp(p.velocity * 21, 174);
            for (int j = 0; j < 26; j++)
            {
                if (j % 13 < 2) continue;
                Vector2 v = Vector2.UnitX.RotatedBy(wave * .78f + j * MathHelper.TwoPi / 26);
                Crystal(Form.Corona, hub + v * CrownRadius, v, sign);
            }
        }
        // Уйти от прицельного выброса можно через один из проходов.
        if (t >= EclipseStart + 15 && t <= 805 && (t - EclipseStart - 15) % 38 == 0)
        {
            Vector2 v = (p.Center + Clamp(p.velocity * 18, 188) - NPC.Center).SafeNormalize(Vector2.UnitY);
            for (int j = -2; j <= 2; j++)
            {
                Vector2 axis = v.RotatedBy(j * .38f);
                Crystal(Form.Petal, NPC.Center + axis * 48, axis, j < 0 ? 1 : -1);
            }
        }
    }
}
