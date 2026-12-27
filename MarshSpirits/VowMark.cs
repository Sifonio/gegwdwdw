using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace gegwdwdw.MarshSpirits;

// Слабые места трёх духов. Kind = 0 для языка, 1 для колена, 2 для тени.
// В других классах ищи вызов Attach, если нужно изменить место появления метки.

// Маленькие NPC с отдельными хитбоксами позволяют попадать обычным оружием,
// включая EchoStrike с нестандартной проверкой пересечения. Решение принимает сервер.
// ai[0] = язык / опора / тень, ai[1] = хозяин, ai[2] = игрок, ai[3] = число попаданий.
public sealed class VowMark : ModNPC
{
    internal int Kind => (int)NPC.ai[0];
    internal int Owner => (int)NPC.ai[1];
    private bool Host => MarshWorld.Host;
    public override string Texture => $"{Mod.Name}/MarshSpirits/Art/{Name}";
    // Служебную метку скрываем в бестиарии и защищаем от эффектов горения и яда.
    public override void SetStaticDefaults()
    {
        Main.npcFrameCount[Type] = 8;
        NPCID.Sets.NPCBestiaryDrawModifiers hide = new()
        {
            Hide = true
        };
        NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, hide);
        NPCID.Sets.ImmuneToAllBuffs[Type] = true;
    }
    public override void SetDefaults()
    {
        NPC.width = NPC.height = 20;
        NPC.lifeMax = 100;
        NPC.damage = 0;
        NPC.aiStyle = -1;
        NPC.noGravity = NPC.noTileCollide = NPC.dontCountMe = true;
        NPC.knockBackResist = NPC.npcSlots = 0;
        NPC.chaseable = false;
        NPC.lavaImmune = true;
        NPC.value = 0;
        NPC.netAlways = true;
    }
    // Ширина и высота зон попадания задаются в пикселях. Меняем размер вокруг их центра.
    private void Size(Vector2 center)
    {
        NPC.width = Kind == 2 ? 26 : Kind == 1 ? 18 : 20;
        NPC.height = Kind == 2 ? 42 : Kind == 1 ? 52 : 18;
        NPC.Center = center;
    }
    public override void OnSpawn(Terraria.DataStructures.IEntitySource source) => Size(NPC.Center);
    // На одном игроке может быть только одна тень, даже если его атакуют два Собирателя.
    internal static bool Marked(int who)
    {
        foreach (var n in Main.ActiveNPCs)
            if (n.ModNPC is VowMark v && v.Kind == 2 && (int)n.ai[2] == who)
                return true;
        return false;
    }
    // Создаём отдельную цель для оружия игрока. При неудаче хозяин должен отменить атаку.
    internal static bool Attach(SpiritMob mob, Vector2 point, int kind)
    {
        if (!MarshWorld.Host || (kind == 2 && Marked(mob.NPC.target)))
            return false;
        int idx = NPC.NewNPC(mob.NPC.GetSource_FromAI(), (int)point.X, (int)point.Y,
            ModContent.NPCType<VowMark>(), 0, kind, mob.NPC.whoAmI, mob.NPC.target);
        if (idx >= Main.maxNPCs)
            return false;
        var npc = Main.npc[idx];
        ((VowMark)npc.ModNPC).Size(point);
        npc.netUpdate = true;
        return true;
    }
    // Вызывается из SpiritMob. Если снаряд задевает и тело, и метку, попадание забирает метка.
    internal static bool Covers(NPC body, Projectile shot)
    {
        foreach (var n in Main.ActiveNPCs)
            if (n.ModNPC is VowMark v && v.Owner == body.whoAmI && v.Kind != 2)
                return shot.Colliding(shot.Hitbox, n.Hitbox);
        return false;
    }
    // После смерти хозяина или завершения замаха слабое место удаляется.
    private SpiritMob Parent()
    {
        if ((uint)Owner >= Main.maxNPCs)
            return null;
        NPC n = Main.npc[Owner];
        if (!n.active || n.ModNPC is not SpiritMob m || m.State != SpiritMob.Wind)
            return null;
        return (Kind == 0 && m is Ringer || Kind == 1 && m is Mourner || Kind == 2 && m is NameStealer) ? m : null;
    }
    private void Remove()
    {
        NPC.active = false;
        if (Main.netMode == NetmodeID.Server)
            NetMessage.SendData(MessageID.SyncNPC, -1, -1, null, NPC.whoAmI);
    }
    public override void AI()
    {
        NPC.velocity = Vector2.Zero;
        var p = Parent();
        if (p == null)
        {
            if (Host)
                Remove();
            return;
        }
        // Язык и колено перемещаются вслед за владельцем. Тень остаётся в точке её создания.
        Vector2 center = p switch
        {
            Ringer bell => bell.Tongue,
            Mourner w => w.Knee,
            _ => new Vector2(p.NPC.ai[2], p.NPC.ai[3])
        };
        Size(center);
    }

    public override bool? CanBeHitByProjectile(Projectile p) => p.friendly && !p.hostile && !p.npcProj ? null : false;
    public override bool CanBeHitByNPC(NPC n) => false;
    public override bool CanHitPlayer(Player target, ref int cooldownSlot) => false;
    public override bool CanHitNPC(NPC n) => false;
    public override bool PreKill() => false;
    public override bool? DrawHealthBar(byte pos, ref float scale, ref Vector2 location) => false;
    // Здесь важно число попаданий. Сильный удар по колену всё равно засчитывается один раз.
    public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
    {
        modifiers.SetMaxDamage(1);
        modifiers.HideCombatText();
    }
    public override void HitEffect(NPC.HitInfo hit)
    {
        if (!NPC.active || hit.Damage <= 0)
            return;
        var mob = Parent();
        if (mob == null)
            return;
        if (!Main.dedServ)
            for (int i = 0; i < 8; i++)
                Dust.NewDustPerfect(NPC.Center, DustID.TintableDustLighted,
                (i * .785398f).ToRotationVector2() * 2f, 60, Kind == 2 ? Signals.Red : Signals.Gold, 1.3f).noGravity = true;
        if (!Host)
            return;
        // На сервере увеличиваем счётчик. Для колена нужны два удара, для языка и тени один.
        NPC.ai[3]++;
        if (mob is Mourner w)
        {
            w.NailHits = (int)NPC.ai[3];
            w.NPC.netUpdate = true;
            if (w.NailHits < 2)
            {
                NPC.netUpdate = true;
                return;
            }
            w.Buckle();
        }
        else if (mob is Ringer bell)
            bell.Silence();
        else if (mob is NameStealer coat)
            coat.Torn();
        Remove();
    }

    // Свои кадры есть только у тени. Подсветка языка и колена рисуется в Hunters.cs.
    public override bool PreDraw(SpriteBatch b, Vector2 screenPos, Color drawColor)
    {
        var p = Parent();
        if (Kind != 2 || p == null)
            return false;
        Vector2 center = NPC.Center - screenPos;
        var tex = TextureAssets.Npc[Type].Value;
        int fh = tex.Height / 8;
        float t = Math.Clamp(p.Age / (float)NameStealer.Countdown, 0f, 1f);
        Signals.Ring(b, center, 48, 48, Signals.Red * (.48f + .32f * t));
        Signals.Ring(b, center, 48 * (1 - t), 48 * (1 - t), Signals.Red * .66f);
        b.Draw(tex, center.Floor(), new Rectangle(0, p.Age / 6 % 8 * fh, tex.Width, fh), Color.White, 0,
            new Vector2(tex.Width / 2, fh / 2), 1, SpriteEffects.None, 0);
        for (int i = 0; i < 6; i++)
        {
            Vector2 a = center + (i * MathHelper.TwoPi / 6 - MathHelper.PiOver2).ToRotationVector2() * 48;
            Signals.Line(b, a - new Vector2(0, 4), a + new Vector2(0, 4), i < p.Age / 14 ? Color.DarkSlateGray : Color.Wheat, 5);
        }
        return false;
    }
}
