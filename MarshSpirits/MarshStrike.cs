using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.GameContent;

namespace gegwdwdw.MarshSpirits;

// Все атаки используют один тип снаряда. Порядок важен для сетевой игры.
// Wave — волна Звонаря, Stamp — топот, Splinter — щепка Плакальщика,
// Glass — игла Стеклокрыла, Cut — разрез тени Собирателя.
internal enum Shot
{
    Wave, Stamp, Splinter, Glass, Cut,
    // Разные номера нужны для выбора направления дуги на всех клиентах.
    GlassLeft, GlassRight
}

public sealed class MarshStrike : ModProjectile
{
    public override string Texture => $"{Mod.Name}/MarshSpirits/Art/{Name}";
    // ai[0] хранит вид атаки, ai[1] — возраст снаряда в тиках.
    // ai[2] — горизонтальное расстояние от места выпуска иглы до её полосы падения.
    private Shot Variant => (Shot)(int)Projectile.ai[0];
    private int Side => Variant == Shot.GlassLeft ? -1 : Variant == Shot.GlassRight ? 1 : 0;
    private Shot Kind => Side == 0 ? Variant : Shot.Glass;
    private int Age => (int)Projectile.ai[1];
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 10;
        Projectile.hostile = true;
        Projectile.friendly = false;
        Projectile.penetrate = -1;
        Projectile.ignoreWater = true;
        Projectile.timeLeft = 150;
        Projectile.aiStyle = -1;
    }

    // Единственная точка создания вражеских снарядов. Клиент получает их
    // от сервера, иначе на каждого подключённого игрока возникла бы копия.
    // В Terraria урон снарядов противников дополнительно масштабирует сама игра.
    internal static void Emit(NPC owner, Shot kind, Vector2 pos, Vector2 velocity, int normal, int expert, float horizontalTravel = 0f)
    {
        if (!MarshWorld.Host)
            return;
        Projectile.NewProjectile(owner.GetSource_FromAI(), pos, velocity, ModContent.ProjectileType<MarshStrike>(),
            owner.GetAttackDamage_ForProjectiles(normal, expert), 1f, Main.myPlayer, (int)kind, 0, horizontalTravel);
    }

    // Последняя точка дуги находится точно над своей полосой падения.
    // u растёт до единицы, после чего X остаётся постоянным. Боковой изгиб
    // достигает максимума на трети пути и плавно исчезает к концу дуги.
    private static float HorizontalOffset(float travel, int side, int tick)
    {
        int duration = side == 0 ? GlasswingBalance.CenterTurnTicks : GlasswingBalance.SideTurnTicks;
        float u = Math.Clamp(tick / (float)Math.Max(1, duration), 0f, 1f);
        float bend = 6.75f * u * (1f - u) * (1f - u);
        return MathHelper.SmoothStep(0, travel, u) + side * GlasswingBalance.BendPixels * bend;
    }

    // Кадр 1 — первый шаг с момента выстрела. Снаряду известны только
    // его сторона, начальное смещение и возраст. Данные игрока не нужны.
    private static Vector2 NeedleStep(float travel, int side, int tick)
    {
        float vx = HorizontalOffset(travel, side, tick) - HorizontalOffset(travel, side, tick - 1);
        // Средняя игла сначала медленно опускается. Боковые чуть взлетают
        // у крыльев и сходятся выше головы, оставляя время на разгон с места.
        float vy = side == 0 ? .20f + .14f * Math.Max(0, tick - 21)
            : -.98f + .075f * tick;
        return new Vector2(vx, Math.Min(vy, GlasswingBalance.MaxFallSpeed));
    }

    private static float Travel(Vector2 start, float markX, int side) =>
        markX + side * GlasswingBalance.SideOffsetPixels - start.X;

    internal static Vector2 LaunchVelocity(Vector2 start, float markX, int side) =>
        NeedleStep(Travel(start, markX, side), side, 1);

    internal static void FireNeedle(NPC owner, Vector2 start, float markX, int side)
    {
        Shot variant = side < 0 ? Shot.GlassLeft : side > 0 ? Shot.GlassRight : Shot.Glass;
        float travel = Travel(start, markX, side);
        Emit(owner, variant, start, NeedleStep(travel, side, 1),
            GlasswingBalance.NeedleNormal, GlasswingBalance.NeedleExpert, travel);
    }

    // Волна вручную переходит к следующей точке на поверхности.
    // Стандартный шаг движка дал бы ей второе перемещение за тот же тик.
    public override bool ShouldUpdatePosition() => Kind != Shot.Wave;
    public override void AI()
    {
        Projectile.ai[1]++;
        var p = Projectile;
        switch (Kind)
        {
            case Shot.Wave:
                p.tileCollide = false;
                if (Age > 36)
                {
                    p.Kill();
                    return;
                }
                // 36 шагов по 4 пикселя. Не перескакивает через ямы и высокие стены.
                float x = p.Center.X + p.velocity.X;
                if (!Shore.RippleFloor(x, p.Center.Y + 7, out float y))
                {
                    p.Kill();
                    return;
                }
                p.Center = new Vector2(x, y - 7);
                break;
            case Shot.Stamp:
            case Shot.Cut:
                p.tileCollide = false;
                if (Age > 12)
                {
                    p.Kill();
                    return;
                }
                break;
            case Shot.Splinter:
                p.velocity.Y += .21f;
                p.rotation = p.velocity.ToRotation();
                if (Age > 52)
                    p.Kill();
                break;
            case Shot.Glass:
                // После изгиба игла летит строго вниз вплоть до столкновения.
                p.velocity = NeedleStep(p.ai[2], Side, Age);
                p.tileCollide = true;
                p.rotation = p.velocity.ToRotation() - MathHelper.PiOver2;
                if (Age == 1 && Side == 0 && !Main.dedServ)
                    Terraria.Audio.SoundEngine.PlaySound(SoundID.Item28, p.Center);
                if (Age > 95)
                    p.Kill();
                break;
        }
        if (!Main.dedServ)
            Lighting.AddLight(p.Center, Kind == Shot.Cut ? .56f : .23f, .25f, .31f);
    }

    public override void OnKill(int timeLeft)
    {
        if (Main.dedServ || Kind != Shot.Glass)
            return;
        // Осколки при ударе декоративные и второго урона не наносят.
        for (int i = 0; i < 6; i++)
        {
            Vector2 v = new Vector2((i - 2.5f) * .73f, -1.1f - (i % 3) * .42f);
            Dust.NewDustPerfect(Projectile.Center, DustID.TintableDustLighted, v, 80,
                i % 2 == 0 ? Signals.Mint : new Color(193, 159, 255), .91f).noGravity = true;
        }
    }

    // У разреза и топота урон действует первые пять тиков.
    // Остальные кадры показывают только затухание эффекта.
    public override bool? CanDamage() => (Kind == Shot.Cut || Kind == Shot.Stamp) && Age > 5 ? false : null;
    public override bool? Colliding(Rectangle proj, Rectangle target)
    {
        Vector2 p = Projectile.Center;
        if (Kind == Shot.Cut)
        {
            // Точная окружность радиуса 48, а не квадрат с опасными углами.
            Vector2 nearest = Vector2.Clamp(p, new Vector2(target.Left, target.Top), new Vector2(target.Right, target.Bottom));
            return Vector2.DistanceSquared(p, nearest) <= 48 * 48 && Shore.Clear(p, nearest);
        }
        if (Kind == Shot.Stamp)
            return new Rectangle((int)p.X - 10, (int)p.Y - 20, 20, 40).Intersects(target);
        return null;
    }
    internal static void DrawNeedle(SpriteBatch batch, Vector2 point, float rotation, Color tint, float scale)
    {
        // Только верхний левый кадр атласа содержит иглу.
        batch.Draw(Signals.Atlas, point.Floor(), new Rectangle(0, 0, 20, 28), tint,
            rotation, new Vector2(10, 14), .82f * MathHelper.Clamp(scale, 0f, 1f), SpriteEffects.None, 0);
    }

    // Рисование не наносит урон. Центр снаряда переводим из мировых
    // координат в экранные один раз и передаём его в Signals.cs.
    public override bool PreDraw(ref Color lightColor)
    {
        SpriteBatch b = Main.spriteBatch;
        Vector2 x = Projectile.Center - Main.screenPosition;
        Vector2 d = Projectile.velocity.SafeNormalize(Vector2.UnitX);
        float fade = Math.Clamp(1 - Age / 13f, 0, 1);
        switch (Kind)
        {
            case Shot.Wave:
                Signals.Ripple(b, x, Age, d.X < 0);
                break;
            case Shot.Splinter:
                Signals.Line(b, x - 7 * d, x + 6 * d, new Color(94, 49, 39), 5);
                Signals.Line(b, x - 6 * d, x + 5 * d, Color.SandyBrown);
                break;
            case Shot.Glass:
                // Восстанавливаем след вдоль реальной кривой. У нового снаряда
                // нет шлейфа вплоть до первого шага, в том числе у края мира.
                Vector2 previous = x;
                for (int j = 0; j < Math.Min(Age, 6); j++)
                {
                    Vector2 v = NeedleStep(Projectile.ai[2], Side, Age - j);
                    Vector2 next = previous - v;
                    float opacity = (6 - j) / 6f;
                    Signals.Frost(b, (previous + next) * .5f, v.ToRotation() - MathHelper.PiOver2, opacity, j);
                    previous = next;
                }
                DrawNeedle(b, x, Projectile.rotation, Color.White, 1f);
                break;
            case Shot.Stamp:
                Signals.Line(b, x - 22 * Vector2.UnitY, x + 20 * Vector2.UnitY, Signals.Violet * fade, 17);
                Signals.Ring(b, x + 18 * Vector2.UnitY, 14 + Age * 2, 4, Color.White * fade);
                break;
            case Shot.Cut:
                Signals.Ring(b, x, 48, 48, Signals.Red * fade);
                Signals.Cut(b, x, Age, Color.Lerp(Color.White, Signals.Red, .54f) * fade);
                break;
        }
        return false;
    }
}
