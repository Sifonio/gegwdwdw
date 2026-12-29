using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace gegwdwdw.Content.Items.Weapons;

// Общие рисунки и свет. Координаты в мире, спрайты разворачиваются относительно точки хвата.
// Текстуры в SpiritEffects принадлежат загрузчику мода. На выделенном сервере они не запрашиваются.
public sealed class WraithArt : ModSystem
{
    // Пути внутри мода указываются без расширения .png.
    internal const string Root = "gegwdwdw/Content/Items/Weapons/SpiritEffects/";
    private static Asset<Texture2D> blade, lantern, link, sleeve, wisp;
    internal static Texture2D Blade => blade.Value;
    internal static Texture2D Lantern => lantern.Value;
    internal static Texture2D Link => link.Value;
    internal static Texture2D Sleeve => sleeve.Value;

    // Запрашиваем изображения один раз при загрузке мода. В бою берём готовые ссылки.
    public override void Load()
    {
        if (Main.dedServ) return;
        wisp = ModContent.Request<Texture2D>(Root + "Wisp");
        blade = ModContent.Request<Texture2D>(Root + "Dagger");
        lantern = ModContent.Request<Texture2D>(Root + "Lantern");
        link = ModContent.Request<Texture2D>(Root + "Link");
        sleeve = ModContent.Request<Texture2D>(Root + "Sleeve");
    }

    // При перезагрузке освобождаем ссылки на текстуры предыдущего запуска.
    public override void Unload() => blade = lantern = link = sleeve = wisp = null;

    // В Sleeve.png шесть кадров 14×10 друг под другом. Wrist — точка крепления к запястью.
    internal const int SleeveFrames = 6, SleeveWidth = 14, SleeveHeight = 10;
    internal const float SleeveScale = 2f; // Рукав на персонаже, один пиксель рисунка занимает 2×2.
    // ЛКМ Призрачной Раны. Меняйте только это число для изменения размера хватки.
    // WraithRake.cs по нему вычисляет размер спрайтов, расстояние между ладонями и зону удара.
    internal const float GraspScale = 4f;
    internal static readonly Vector2 Wrist = new(5f, SleeveHeight / 2f);

    // Цвета цепи и струй дыма. Свет на окружение даёт Lighting.AddLight в коде атак.
    internal static readonly Color Malachite = new(97, 185, 133, 225);
    internal static readonly Color Pearl = new(186, 233, 203, 245);
    internal static readonly Color Mist = new(42, 114, 88, 192);
    internal static readonly Color Deep = new(28, 29, 57, 224);
    // Поворот на 90° даёт направление поперёк луча для расчёта его краёв и струй дыма.
    internal static Vector2 Normal(Vector2 v) => new(-v.Y, v.X);

    // center — точка в мире, pivot — соответствующая ей точка внутри кадра в пикселях.
    // При отражении кадра разворачиваем и pivot, чтобы предмет не смещался в руке.
    internal static void Sprite(Texture2D tex, int rows, int frame, Vector2 center,
        Vector2 pivot, float angle, float scale, Color color, bool mirror = false)
    {
        int h = tex.Height / rows;
        if (mirror) pivot.Y = h - pivot.Y;
        Main.EntitySpriteDraw(tex, center - Main.screenPosition, new Rectangle(0, h * frame, tex.Width, h),
            color, angle, pivot, scale, mirror ? SpriteEffects.FlipVertically : SpriteEffects.None, 0f);
    }

    // Растягиваем один пиксель вдоль отрезка. Небольшой нахлёст закрывает щели
    // на стыках звеньев, изогнутых следов оружия и отдельных участков луча.
    internal static void Line(Vector2 start, Vector2 end, float width, Color color)
    {
        Vector2 delta = end - start;
        if (width < .1f || delta.LengthSquared() < .001f) return;
        Main.EntitySpriteDraw(TextureAssets.MagicPixel.Value, start - Main.screenPosition,
            new Rectangle(0, 0, 1, 1), color, delta.ToRotation(), new Vector2(0f, .5f),
            new Vector2(delta.Length() + .6f, width), SpriteEffects.None, 0f);
    }

    // Wisp.png содержит четыре кадра 40×26. Кадр меняется раз в три тика.
    // Точка вращения у глаз удерживает лицо духа на траектории, пока хвост движется.
    internal static void Soul(Vector2 face, float angle, float size, int tick, float opacity)
    {
        if (opacity <= 0f || size <= 0f) return;
        Sprite(wisp.Value, 4, tick / 3 % 4, face, new Vector2(32f, 13f), angle, size * 1.34f,
            Color.White * opacity, MathF.Cos(angle) < 0f);
    }

    // При попадании цепи ice даёт голубые искры. У рукава искры зелёные и белые.
    internal static void Sparks(Vector2 point, int count, float speed, bool ice = false)
    {
        if (Main.dedServ) return;
        for (int i = 0; i < count; ++i)
        {
            Vector2 v = Main.rand.NextFloat(MathHelper.TwoPi).ToRotationVector2() * Main.rand.NextFloat(.3f, 1f);
            Dust.NewDustPerfect(point, DustID.TintableDustLighted, v * speed, 45,
                ice ? new Color(125, 165, 203) : i % 4 == 0 ? Pearl : Malachite, .86f).noGravity = true;
        }
    }
}
