using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace gegwdwdw.MarshSpirits;

// Первые два врага. Здесь меняются их движение, фазы атаки и анимация.
// Их урон при касании задаёт пятый аргумент Stats. Спавн смотри в MarshWorld.cs.

// МОХОВИК. Бежит издалека, вблизи приседает, прыгает и на время застревает.
public sealed class Mossling : SpiritMob
{
    // 0,7 с на подготовку, 32 тика в воздухе, затем 0,9 с уязвимости.
    internal const int Crouch = 42, Flight = 32, Buried = 54;
    // Кадры 0–7 для ходьбы, 8–11 для приседания, 12–19 для вращения, 20–23 для посадки.
    protected override int Frames => 24;
    protected override int Pose => State switch
    {
        Wind => 8 + Math.Min(3, Age * 4 / Crouch),
        Strike or Special => 12 + Age / 3 % 8,
        Rest => 20 + Age / 5 % 4,
        _ => Age / 6 % 8
    };
    // Файлы лежат в MarshSpirits/Sounds. В пути для tModLoader расширение .wav не пишем.
    private const string SoundRoot = "gegwdwdw/MarshSpirits/Sounds/Mossling";

    // При попадании игра выбирает один из трёх хрустов мха (Hit1, Hit2 или Hit3).
    // Небольшой разброс высоты тона делает серию ударов менее однообразной.
    private static readonly SoundStyle MossHit = new(SoundRoot + "Hit", 3)
    {
        Volume = .42f,
        PitchVariance = .09f,
        // Общий предел для всех вариантов, чтобы при частых ударах звук не накапливался.
        MaxInstances = 3,
        SoundLimitBehavior = SoundLimitBehavior.IgnoreNew
    };

    // При гибели слышно, как рвутся корни и лопаются пузырьки в трясине.
    private static readonly SoundStyle MossDeath = new(SoundRoot + "Death")
    {
        Volume = .50f,
        PitchVariance = .05f,
        MaxInstances = 2,
        SoundLimitBehavior = SoundLimitBehavior.IgnoreNew
    };

    public override void SetDefaults()
    {
        Stats(24, 26, 76, 3, 18, .65f, false);
        // Stats сначала задаёт общие звуки болотных духов. Меняем их только у Моховика.
        // Игра воспроизводит оба звука сама, повторять их в HitEffect не нужно.
        NPC.HitSound = MossHit;
        NPC.DeathSound = MossDeath;
    }

    // Сохраняем нижнюю точку у земли при смене формы и при сетевой коррекции.
    private void FitBody()
    {
        int wanted = State == Rest ? 22 : State == Wind && Age >= 24 ? 24 : State == Seek ? 32 : 26;
        if (NPC.height == wanted)
            return;
        Vector2 foot = NPC.Bottom;
        if (wanted > NPC.height && !Shore.Free(foot - Vector2.UnitY * (wanted / 2), NPC.width, wanted))
            return;
        NPC.height = wanted;
        NPC.Bottom = foot;
    }
    public override void SendExtraAI(System.IO.BinaryWriter w) => w.Write((byte)NPC.height);
    public override void ReceiveExtraAI(System.IO.BinaryReader r) => NPC.height = r.ReadByte();
    // Пока Моховик застрял в земле, игрок наносит ему на 35% больше урона.
    public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
    {
        if (State == Rest)
            modifiers.FinalDamage *= 1.35f;
    }

    protected override void Think(Player p)
    {
        FitBody();
        if (State == Wind || State == Strike || State == Special)
            Face(A * 80);
        float dx = p.Center.X - NPC.Center.X;
        bool ground = Ground;
        NPC.knockBackResist = State == Seek ? .65f : 0;
        switch (State)
        {
            case Seek:
                Face(dx);
                if (Host && ground && Age > 14 && Math.Abs(dx) < 122 && Math.Abs(p.Bottom.Y - NPC.Bottom.Y) < 64 && Sight(p))
                {
                    NPC.velocity = Vector2.Zero;
                    // Фиксируем направление до прыжка. Если игрок пробежит мимо, мох не развернётся.
                    Change(Wind, Side, NPC.Bottom.Y);
                    return;
                }
                if (Host && ground && Age > 48 && Math.Abs(dx) > 175 && Math.Abs(dx) < 410 && Sight(p))
                {
                    // На расстоянии от 175 до 410 пикселей включаем быстрый перекат.
                    Change(Special, Side);
                    return;
                }
                NPC.velocity.X = MathHelper.Lerp(NPC.velocity.X, Side * 1.35f, .13f);
                if (ground && NPC.collideX)
                    NPC.velocity.Y = -5.4f;
                Gravity();
                break;
            case Special: // Короткий разбег без разворота в спину.
                NPC.velocity.X = MathHelper.Lerp(NPC.velocity.X, A * 3.35f, .14f);
                Gravity();
                if (Host && (Age >= 44 || NPC.collideX || Math.Abs(dx) < 118 ||
                    !Shore.Floor(NPC.Center.X + Side * 20, NPC.Bottom.Y, 1, 2, out _)))
                    Change(Seek);
                break;
            case Wind:
                NPC.velocity = Vector2.Zero;
                if (Age >= Crouch)
                {
                    Change(Strike, A, B);
                    Cue(SoundID.Item1);
                    // 80 пикселей = 5 тайлов. Такое же смещение стоит у метки посадки в Cues.
                    NPC.velocity = new Vector2(A * 80f / Flight, -.21f * (Flight - 1));
                }
                break;
            case Strike:
                // 32 шага по 2,5 пикселя. Симметричная дуга возвращает на высоту старта.
                if (Age > 2 && ground)
                {
                    NPC.velocity = Vector2.Zero;
                    Change(Rest);
                    DustBurst(NPC.Bottom, 7, Color.YellowGreen);
                }
                else
                {
                    if (Age >= Flight || NPC.collideX)
                        NPC.velocity.X = 0;
                    Gravity(.42f);
                }
                break;
            case Rest:
                NPC.velocity.X = 0;
                Gravity();
                if (Age >= Buried)
                    Change(Seek);
                break;
        }
    }
    protected override void Cues(SpriteBatch b, Vector2 screen)
    {
        if (State == Rest && Age < 12)
            Signals.Ring(b, NPC.Bottom - screen - Vector2.UnitY, 8 + Age, 3, Color.YellowGreen * (.68f - Age * .055f));
        if (State != Wind)
            return;
        Vector2 end = NPC.Bottom - screen + new Vector2(A * 80, -2);
        Signals.Ring(b, end, 12, 3, Color.YellowGreen * (.4f + .5f * Age / Crouch));
    }
}

// ОМУТНИЦА. Пока она ищет позицию, A и B содержат точку поверхности воды.
// С начала замаха эта точка закреплена до завершения прыжка.
public sealed class Undertow : SpiritMob
{
    // Warning — длительность предупреждения, Rise — время подъёма. Rim задан в пикселях.
    internal const int Warning = 48, Rise = 24, Rim = 39;
    protected override int Frames => 24;
    protected override int Pose => State switch { Strike => 8 + Age / 3 % 8, Rest => 16 + Age / 4 % 8, _ => Age / 7 % 8 };
    public override void SetDefaults()
    {
        Stats(28, 44, 118, 5, 26, 0, true);
        NPC.noGravity = true;
    }

    protected override void Think(Player p)
    {
        // Уровень поверхности проходит под ободком чашки. Под водой остаются волосы.
        if (State == Seek)
        {
            if (Host && (Age % 10 == 1 || B == 0))
            {
                // При появлении ищем воду под собой. Дальше смещаем точку вдоль отмели к игроку.
                bool first = B == 0;
                float aim = first ? NPC.Center.X : NPC.Center.X + Math.Clamp(p.Center.X - NPC.Center.X, -112, 112);
                if (Shore.Water(aim, NPC.Bottom.Y - Rim, 8, out Vector2 q) ||
                    Shore.Water(NPC.Center.X, NPC.Bottom.Y - Rim, 9, out q))
                {
                    A = q.X;
                    B = q.Y;
                    if (first)
                        NPC.Bottom = q + new Vector2(0, Rim);
                    NPC.netUpdate = true;
                }
                else
                {
                    NPC.velocity = Vector2.Zero;
                    NPC.EncourageDespawn(20);
                    return;
                }
            }
            if (B == 0)
                return;
            var at = new Vector2(A, B);
            var delta = at + new Vector2(0, Rim) - NPC.Bottom;
            NPC.velocity = delta.SafeNormalize(Vector2.Zero) * Math.Min(delta.Length(), 3.4f);
            // Требуем близость к цели и к воде, а также свободный путь от чашки до персонажа.
            if (Host && Age >= 36 && Math.Abs(p.Center.X - A) < 22 && Math.Abs(p.Bottom.Y - B) < 104
                && delta.Length() < 5 && Shore.Clear(at - new Vector2(0, 4), p.Center))
            {
                NPC.Bottom = at + new Vector2(0, Rim);
                NPC.velocity = Vector2.Zero;
                Change(Wind, A, B);
            }
            return;
        }
        NPC.velocity = Vector2.Zero;
        if (State == Wind && Age >= Warning)
        {
            Change(Strike, A, B);
            Cue(SoundID.Splash);
        }
        if (State == Strike)
        {
            // Точная парабола, цель и горизонтальная координата заморожены.
            // t = 0 в воде, t = 1 на высоте 96 пикселей, t = 2 после возвращения.
            float t = Math.Min(2, Age / (float)Rise);
            NPC.Bottom = new Vector2(A, B + Rim - 96 * t * (2 - t));
            if (Age >= 2 * Rise)
            {
                DustBurst(new Vector2(A, B), 12, Color.Turquoise);
                Change(Rest, A, B);
            }
        }
        else if (State == Rest && Age >= 64)
            Change(Seek, A, B);
    }
    protected override void Cues(SpriteBatch b, Vector2 screen)
    {
        if ((State == Rest && Age < 22) || (State == Strike && Age < 12))
            Signals.Ring(b, new Vector2(A, B) - screen, 12 + Age * 1.3f, 4, Signals.Mint * (.8f - Age * .035f));
        if (State != Wind)
            return;
        float t = MathHelper.Clamp(Age / (float)Warning, 0, 1);
        Vector2 at = new Vector2(A, B) - screen;
        // За время Warning обе окружности сходятся к одной и той же координате X.
        for (int sign = -1; sign <= 1; sign += 2)
            Signals.Ring(b, at + new Vector2(sign * (1 - t) * 42, 0), 18 - t * 4, 5, Signals.Mint * (.6f + t * .4f));
        Signals.Line(b, at, at - new Vector2(0, 96 * t), Signals.Mint * .44f);
    }
}
