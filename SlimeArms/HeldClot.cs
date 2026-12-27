using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using static gegwdwdw.SlimeArms.SlimeMotion;
using static gegwdwdw.SlimeArms.SlimeTuning;

namespace gegwdwdw.SlimeArms;

// Один сгусток на всё удержание. ai[0] — возраст, ai[1] — пауза попаданий,
// ai[2] — сторона взгляда. В velocity хранится направление прицела без покачивания.
public sealed class HeldClot : ModProjectile
{
    public override string Texture => $"{Mod.Name}/SlimeArms/ClotWisp";
    private Vector2 dir, tip, hand, lastSent;
    private float scale, growth, reach;
    private bool touching;
    private int flashLeft; // Вспышка остаётся визуальной и не меняет частоту попаданий.
    private int sinceSync;
    private int Side => Projectile.ai[2] < 0f ? -1 : 1;

    // Вся анимация хранится в одной текстуре. Отдельных снарядов у душ нет.
    public override void SetStaticDefaults() => Main.projFrames[Type] = HeadFrames;

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 16;
        Projectile.aiStyle = -1;
        Projectile.friendly = true;
        Projectile.DamageType = Spirit.Instance;
        Projectile.hide = true;
        Projectile.ignoreWater = true;
        Projectile.tileCollide = false;
        Projectile.penetrate = -1;
        Projectile.ownerHitCheck = true;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = Clot.Ticks;
        Projectile.timeLeft = 120; // Запас для сетевого обновления.
        Projectile.netImportant = true;
    }

    public override bool ShouldUpdatePosition() => false;

    // В сетевом режиме каждый пакет удержания продлевает жизнь удалённой копии.
    // Если игрок отключился и пакеты пропали, через 120 тиков дух исчезнет.
    public override void SendExtraAI(BinaryWriter writer)
        => writer.Write((byte)Math.Clamp((int)Projectile.ai[1], 6, 180));

    public override void ReceiveExtraAI(BinaryReader reader)
    {
        Projectile.ai[1] = Math.Clamp((int)reader.ReadByte(), 6, 180);
        Projectile.timeLeft = 120;
    }

    public override void AI()
    {
        if ((uint)Projectile.owner >= Main.maxPlayers)
        {
            Projectile.Kill();
            return;
        }

        Player p = Main.player[Projectile.owner];
        bool owner = p.whoAmI == Main.myPlayer;
        if (!p.active || p.dead || p.ghost || p.noItems || p.CCed ||
            (owner && (!p.channel || p.HeldItem.type != ModContent.ItemType<DevouringClot>())))
        {
            Projectile.Kill();
            return;
        }

        // Мышь читаем только у владельца. Остальным отправляем направление
        // при повороте и раз в полсекунды, даже если курсор неподвижен.
        if (owner)
        {
            Vector2 aim = (Main.MouseWorld - p.MountedCenter).SafeNormalize(Vector2.UnitX * Side);
            int facing = MathF.Abs(aim.X) < .02f ? Side : Math.Sign(aim.X);
            Projectile.velocity = aim;
            if (++sinceSync >= 30 || (sinceSync >= 3 && Vector2.DistanceSquared(aim, lastSent) > .0004f)
                || facing != Side)
            {
                lastSent = aim;
                sinceSync = 0;
                Projectile.netUpdate = true;
            }
            Projectile.ai[2] = facing;
            Projectile.timeLeft = 120;
        }

        // Не сбрасываем размер при каждом периоде. Счётчик оборачивается уже
        // после надувания, с сохранением фазы синусоиды даже при долгом зажатии.
        float age = ++Projectile.ai[0];
        if (age >= InflateTicks + BobTicks * 100)
            age = Projectile.ai[0] = age - BobTicks * 100;
        growth = Inflation(age);
        // Берём кадр из возраста атаки. Смена направления и касание стены
        // не перезапускают движение душ. Счётчик возраста кратен периоду ленты.
        Projectile.frame = ((int)age - 1) % HeadFrames;
        if (flashLeft > 0) flashLeft--;
        Projectile.localNPCHitCooldown = Math.Clamp((int)Projectile.ai[1], 6, 180);
        Projectile.Center = p.MountedCenter;
        Projectile.direction = Projectile.spriteDirection = Side;

        // Сразу отступаем от препятствия. При освобождении прохода возвращаем
        // длину и размер плавно. Начальное надувание по-прежнему длится 12 тиков.
        Vector2 axis = Projectile.velocity.SafeNormalize(Vector2.UnitX * Side);
        float wanted = 18f + (ClotReach - 18f) * growth;
        float maxSize = HeadScale * growth;
        ClotShape.Solve(Projectile.Center, axis, wanted, maxSize, Bob(age, Side),
            ref reach, ref scale, out float swing);
        touching = reach < wanted - .5f || scale < maxSize - .04f;
        dir = axis.RotatedBy(swing);
        tip = Projectile.Center + dir * reach;
        Projectile.rotation = dir.ToRotation();

        // Пока предмет зажат, поддерживаем позу и не даём начать новую атаку.
        p.ChangeDir(Side);
        p.heldProj = Projectile.whoAmI;
        p.itemTime = p.itemAnimation = 2;
        float arm = Projectile.rotation - MathHelper.PiOver2;
        p.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, arm);
        hand = p.GetFrontHandPosition(Player.CompositeArmStretchAmount.Full, arm);

        // Вплотную к стене даже ладонь может быть дальше точки контакта.
        // Подтягиваем талисман к игроку, чтобы шлейф не выворачивался назад.
        if (reach < 42f)
            hand = Vector2.Lerp(Projectile.Center + dir * (reach * .28f), hand, Ease(22f, 42f, reach));
        if (!Main.dedServ)
        {
            if (age == 1f) SoundEngine.PlaySound(SoundID.Item20 with { Volume = .54f }, hand);
            // Максимум свечения совпадает с импульсом ядра на 23-м кадре.
            float pulse = .5f + .5f * MathF.Cos(MathHelper.TwoPi * Projectile.frame / HeadFrames - 1.6f);
            float brightness = (.72f + .52f * pulse * pulse + .45f * Flash) * scale / HeadScale;
            Lighting.AddLight(tip - dir * (20.5f * scale), new Vector3(.08f, .62f, .49f) * brightness);
        }
    }

    // Тело покрываем тремя перекрывающимися кругами. У хвоста область попадания
    // уже, у головы доходит до переднего края. Сквозь стены урон не проходит.
    public override bool? CanDamage() => growth > .16f && scale > .08f ? null : false;

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (scale <= .08f) return false;
        // Отсекаем прямоугольник цели, если он целиком дальше плоскости преграды.
        float half = (MathF.Abs(dir.X) * targetHitbox.Width + MathF.Abs(dir.Y) * targetHitbox.Height) * .5f;
        if (Vector2.Dot(targetHitbox.Center.ToVector2() - tip, dir) > half) return false;
        for (int i = 0; i < 3; i++)
        {
            float radius = (i == 0 ? 11f : i == 1 ? 12f : 8f) * scale;
            Vector2 c = tip - dir * ((11f + i * 8f) * scale);
            if (Vector2.DistanceSquared(c, targetHitbox.ClosestPointInRect(c)) <= radius * radius)
                return true;
        }

        float hit = 0f;
        return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(),
            Projectile.Center, tip - dir * (26f * scale), NeckWidth * scale / HeadScale, ref hit);
    }

    // Яркость быстро убывает после контакта с противником.
    private float Flash => flashLeft / (float)Math.Max(1, HeadFlashTicks);

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (damageDone > 0) flashLeft = HeadFlashTicks;
        if (!Main.dedServ) SlimeArt.Sparks(target.Hitbox.ClosestPointInRect(tip), dir, 4);
    }

    public override void OnKill(int timeLeft)
    {
        // При отпускании сгусток распадается на искры, не выпуская новый снаряд.
        if (!Main.dedServ && scale > .08f) SlimeArt.Sparks(tip - dir * (18f * scale), dir, 11);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (!Main.dedServ && growth > 0f)
            SlimeArt.Balloon(hand, tip, dir, Side, scale, growth, Projectile.ai[0],
                Projectile.frame, Flash, touching, lightColor);
        return false;
    }
}
