using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.GameContent.Bestiary;
using Terraria.ID;
using Terraria.ModLoader;

namespace gegwdwdw.MarshSpirits;

// Болотный светляк. Мирный проводник создаётся в MarshWorld.PostUpdateWorld.
// Маршрут задают команды /marshroute arch и /marshroute descent в одиночной игре.

public sealed class MarshGuide : ModNPC
{
    public override string Texture => $"{Mod.Name}/MarshSpirits/Art/{Name}";
    public override void SetStaticDefaults()
    {
        Main.npcFrameCount[Type] = 8;
        NPCID.Sets.ImmuneToAllBuffs[Type] = true;
    }
    // У каждого экземпляра своя история. Скачок координат обрывает старый след.
    private readonly Vector2[] trail = new Vector2[25];
    private int used;
    private void RecordPosition(Vector2 point)
    {
        if (used != 0 && Vector2.DistanceSquared(trail[0], point) > 12 * 12)
            used = 0;
        used = System.Math.Min(trail.Length, used + 1);
        for (int i = used - 1; i > 0; i--)
            trail[i] = trail[i - 1];
        trail[0] = point;
    }
    // Светляк не получает урон и не занимает место в лимите враждебных NPC.
    public override void SetDefaults()
    {
        NPC.width = 14;
        NPC.height = 12;
        NPC.aiStyle = -1;
        NPC.lifeMax = 10;
        NPC.friendly = NPC.dontTakeDamage = NPC.lavaImmune = true;
        NPC.damage = 0;
        NPC.npcSlots = 0;
        NPC.dontCountMe = true;
        NPC.noGravity = NPC.noTileCollide = true;
        NPC.chaseable = false;
    }
    public override void SetBestiary(BestiaryDatabase db, BestiaryEntry e) =>
        e.Info.Add(new FlavorTextBestiaryInfoElement($"Mods.{Mod.Name}.MarshLore.{Name}"));
    public override bool PreKill() => false;
    public override bool CanHitNPC(NPC n) => false;
    public override bool CanHitPlayer(Player target, ref int cooldownSlot) => false;
    public override void AI()
    {
        // localAI[1] считает время жизни, localAI[2] — тики у финиша.
        NPC.localAI[1]++;
        NPC.TargetClosest(false);
        if (!NPC.HasValidTarget)
        {
            NPC.EncourageDespawn(30);
            return;
        }
        var p = Main.player[NPC.target];
        float t = NPC.localAI[1];
        // Первые два ai задают координаты арки, последние два — спуска. Переводим тайлы в пиксели.
        Vector2 a = new Vector2(NPC.ai[0], NPC.ai[1]) * 16 + new Vector2(8, -38);
        Vector2 b = new Vector2(NPC.ai[2], NPC.ai[3]) * 16 + new Vector2(8, -38);
        Vector2 goal = b;
        // Не уходит за экран от отстающего игрока и ждёт у спуска.
        if (NPC.Distance(p.Center) > 215)
            goal = NPC.Center;
        else if (System.Math.Abs(NPC.Center.X - b.X) > 35 && Shore.Floor(NPC.Center.X, NPC.Center.Y, 2, 10, out float ground))
            goal.Y = ground - 52;
        if (NPC.Distance(b) < 40 || Vector2.DistanceSquared(a, b) < 4)
            NPC.localAI[2]++;
        // Светляк уходит через 6 секунд у спуска, через минуту жизни или при большой дистанции.
        if (MarshWorld.Host && (NPC.localAI[2] > 360 || t > 3600 || NPC.Distance(p.Center) > 980))
        {
            MarshWorld.Vanish(NPC);
            return;
        }
        var delta = goal - NPC.Center;
        // У цели плавно замедляем полёт. Нулевая длина вектора даёт нулевую скорость.
        var v = delta.SafeNormalize(Vector2.Zero) * System.Math.Min(2.15f, delta.Length() * .06f);
        NPC.velocity = Vector2.Lerp(NPC.velocity, v, .13f);
        if (!Main.dedServ)
        {
            Lighting.AddLight(NPC.Center, .29f, .83f, .22f);
            RecordPosition(NPC.Center + Vector2.UnitY * 4 * System.MathF.Sin(t * .1f));
        }
    }
    public override bool PreDraw(SpriteBatch b, Vector2 screenPos, Color light)
    {
        // Последние точки рисуем слабее, чтобы зелёный след постепенно исчезал.
        for (int i = 1; i < used; i++)
        {
            Signals.Line(b, trail[i - 1] - screenPos, trail[i] - screenPos, Color.GreenYellow * (.75f - i * .03f), 1);
        }
        var tex = TextureAssets.Npc[Type].Value;
        var fh = tex.Height / 8;
        b.Draw(tex, (used == 0 ? NPC.Center : trail[0]) - screenPos,
            new Rectangle(0, (int)NPC.localAI[1] / 3 % 8 * fh, tex.Width, fh), Color.White, 0, new Vector2(tex.Width / 2, fh / 2), 1, 0, 0);
        return false;
    }
}
