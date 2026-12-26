using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;
using gegwdwdw.Animation;

namespace gegwdwdw.Common;

// Вписываемся в текущий SpriteBatch игры. Нет переключений BlendState или RenderTarget.
internal sealed class GameCanvas : Canvas
{
    private WeaponKind kind;
    private Vector2 origin, axis, normal;
    private int side;
    private float rotation;
    private Color light;
    private Texture2D texture, mask;

    internal void Begin(WeaponKind kind, Vector2 origin, Vector2 axis, int side, Color light)
    {
        this.kind = kind;
        this.origin = origin;
        this.axis = axis;
        this.side = side;
        rotation = axis.ToRotation();
        normal = new Vector2(-axis.Y, axis.X) * side;
        this.light = Color.Lerp(light, Color.White, .27f);
        var assets = ModContent.GetInstance<WeaponSystem>();
        texture = assets.Sprite(kind);
        mask = assets.Glow(kind);
    }

    private Vector2 Point(Vector2 v) => origin + axis * v.X + normal * v.Y;

    internal override void Stroke(Vector2 a, Vector2 b, float width, Color color)
    {
        Vector2 start = Point(a);
        Vector2 delta = Point(b) - start;
        if (width <= .05f || delta.LengthSquared() < .001f) return;
        Main.EntitySpriteDraw(TextureAssets.MagicPixel.Value, start, new Rectangle(0, 0, 1, 1),
            color, delta.ToRotation(), new Vector2(0f, .5f), new Vector2(delta.Length() + .55f, width),
            SpriteEffects.None, 0f);
    }

    internal override void Blade(Vector2 pos, float angle, float scale, Color tint, bool ghost)
    {
        // Уменьшаем спрайт, свечение и шлейф только для когтей (0.75f = 75% от исходного размера)
        if (kind == WeaponKind.Claws)
            scale *= 0.75f;

        Vector2 pivot = Motion.Pivot(kind);
        bool flipV = side < 0;

        // Зеркалим только когти, меч и кинжал остаются как были
        if (kind == WeaponKind.Claws)
            flipV = !flipV;

        if (flipV) pivot.Y = texture.Height - pivot.Y;
        var flip = flipV ? SpriteEffects.FlipVertically : SpriteEffects.None;

        // Знак Offset зависит от flipV, чтобы лезвия оставались направлены по дуге взмаха
        float offsetSign = flipV ? -1f : 1f;
        float rot = rotation + side * angle + offsetSign * Motion.Offset(kind);

        Main.EntitySpriteDraw(texture, Point(pos), null, ghost ? tint : light, rot, pivot, scale, flip, 0f);
        if (!ghost)
            Main.EntitySpriteDraw(mask, Point(pos), null, Color.White, rot, pivot, scale, flip, 0f);
    }
}
