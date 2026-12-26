using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using gegwdwdw.Animation;
using gegwdwdw.Content.Projectiles;

namespace gegwdwdw.Common;

public abstract class EchoWeapon : ModItem
{
    public abstract WeaponKind Kind { get; }

    protected void Configure(int width, int height, int damage, int ticks, float knockback, int copper, float scale = 1f)
    {
        Item.width = width;
        Item.height = height;
        Item.damage = damage;
        Item.DamageType = DamageClass.Melee;
        Item.knockBack = knockback;
        Item.rare = ItemRarityID.White;
        Item.value = Item.sellPrice(copper: copper);
        Item.useStyle = ItemUseStyleID.Shoot;
        Item.useTime = Item.useAnimation = ticks;
        Item.autoReuse = true;
        Item.noMelee = true;       // Урон проходит только через EchoStrike.
        Item.noUseGraphic = true;
        Item.shoot = ModContent.ProjectileType<EchoStrike>();
        Item.shootSpeed = 1f;
        Item.scale = scale;
    }

    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position,
        Vector2 velocity, int type, int damage, float knockback)
    {
        if (player.whoAmI != Main.myPlayer)
            return false;

        int ticks = Math.Clamp(player.itemAnimationMax > 0 ? player.itemAnimationMax : Item.useAnimation, 6, 180);
        int step = player.GetModPlayer<ComboPlayer>().Begin(Type, ticks);
        Vector2 aim = velocity.SafeNormalize(Vector2.UnitX * player.direction);
        int side = MathF.Abs(aim.X) < 0.001f ? player.direction : Math.Sign(aim.X);
        int strength = Math.Max(1, (int)MathF.Round(damage * Motion.Power(Kind, step)));
        Projectile.NewProjectile(source, player.MountedCenter, aim, type, strength, knockback,
            player.whoAmI, (int)Kind * 3 + step, ticks, side);
        return false;
    }

    private Texture2D Mask => ModContent.GetInstance<WeaponSystem>().Glow(Kind);

    public override void PostDrawInInventory(SpriteBatch batch, Vector2 position, Rectangle frame,
        Color drawColor, Color itemColor, Vector2 origin, float scale)
    {
        batch.Draw(Mask, position, frame, Color.White * (drawColor.A / 255f),
            0f, origin, scale, SpriteEffects.None, 0f);
    }

    public override void PostDrawInWorld(SpriteBatch batch, Color lightColor, Color alphaColor,
        float rotation, float scale, int whoAmI)
    {
        Main.GetItemDrawFrame(Item.type, out _, out Rectangle frame);
        Vector2 origin = new Vector2(frame.Width, frame.Height) * 0.5f;
        Vector2 position = Item.Bottom - Main.screenPosition - Vector2.UnitY * origin.Y;
        batch.Draw(Mask, position, frame, Item.GetAlpha(Color.White), rotation,
            origin, scale, SpriteEffects.None, 0f);
    }
}
