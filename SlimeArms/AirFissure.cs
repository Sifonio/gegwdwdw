using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;
using static gegwdwdw.SlimeArms.SlimeTuning;

namespace gegwdwdw.SlimeArms;

// Вертикальная лента из 40 отдельных кадров. У каждого разлома свой отсчёт.
public sealed class AirFissure : ModProjectile
{
    public override void SetStaticDefaults() => Main.projFrames[Type] = RiftFrames;

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = RiftSize;
        Projectile.aiStyle = -1;
        Projectile.DamageType = Spirit.Instance;
        Projectile.friendly = true;
        Projectile.ignoreWater = true;
        Projectile.tileCollide = true;
        Projectile.timeLeft = RiftLife;
        Projectile.penetrate = 1; // Каждая волна заканчивается на первом враге.
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
    }

    public override void AI()
    {
        // Привязка рисунка к возрасту сохраняет весь цикл при смене RiftLife.
        int age = Math.Clamp(RiftLife - Projectile.timeLeft, 0, RiftLife - 1);
        Projectile.frame = age * RiftFrames / RiftLife;
        Projectile.rotation = Projectile.velocity.ToRotation();
        if (!Main.dedServ)
            Lighting.AddLight(Projectile.Center, new Vector3(.03f, .36f, .27f));
    }

    public override bool PreDraw(ref Color lightColor)
    {
        // Отражение меняет завиток, но хвост всегда вытянут против полёта.
        Texture2D texture = TextureAssets.Projectile[Type].Value;
        int height = texture.Height / RiftFrames;
        Rectangle source = new Rectangle(0, Projectile.frame * height, texture.Width, height);
        SpriteEffects flip = Projectile.ai[0] < 0f ? SpriteEffects.FlipVertically : SpriteEffects.None;
        Main.EntitySpriteDraw(texture, Projectile.Center - Main.screenPosition, source,
            Color.White, Projectile.rotation, new Vector2(texture.Width, height) * .5f,
            .9f, flip, 0f);
        return false;
    }

    public override void OnKill(int timeLeft)
    {
        if (!Main.dedServ)
            SlimeArt.Sparks(Projectile.Center, Projectile.velocity.SafeNormalize(Vector2.UnitX), 4);
    }
}
