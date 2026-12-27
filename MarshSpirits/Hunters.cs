using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace gegwdwdw.MarshSpirits;

// Враги с отдельными слабыми местами. Таймеры и движения находятся здесь.
// VowMark.cs проверяет попадания по языку и колену. Урон волн и щепок считает MarshStrike.cs.

// ЗВОНАРЬ БЕЗ РУК. В Wind значение A — высота земли, B — начальный просвет до неё.
public sealed class Ringer : SpiritMob
{
    // Точка удара фиксируется при натяжении верёвки. Попадание по языку прерывает звон.
    internal const int Charge = 54, Fold = 72;
    // Кадры 0–7 для полёта, 8–19 для замаха, 20–23 для удара, 24–29 для оглушения, 30–37 для подъёма.
    protected override int Frames => 38;
    protected override int Pose => State switch
    {
        Wind when Age < 30 => 8 + Age / 5,
        Wind when Age < 46 => 14 + (Age - 30) / 4,
        Wind => 18 + Math.Min(1, (Age - 46) / 4),
        Strike => 20 + Math.Min(3, Age / 2),
        Stun => 24 + IdleTick / 5 % 6,
        Rest => Age < 24 ? 30 + Age / 3 : (Age - 24) / 6 % 8,
        _ => Age / 6 % 8
    };
    public override void SetDefaults() => Stats(32, 60, 158, 7, 24, .25f, true);
    // Высота меняется при прерывании. Синхронизируем и поздно вошедших игроков.
    public override void SendExtraAI(System.IO.BinaryWriter writer) => writer.Write(State == Stun);
    public override void ReceiveExtraAI(System.IO.BinaryReader reader) => NPC.height = reader.ReadBoolean() ? 32 : 60;
    // Одну и ту же точку используют свечение языка и хитбокс VowMark. Знак Side зеркалит её.
    internal Vector2 Tongue => NPC.Bottom + new Vector2(2 * Side, -48);

    protected override void Think(Player p)
    {
        NPC.knockBackResist = State == Seek ? .25f : 0;
        if (State == Seek)
        {
            // При подлёте заглядываем на 14 тиков вперёд и ограничиваем смещение 65 пикселями.
            float aim = p.Center.X + Math.Clamp(p.velocity.X * 14, -65, 65);
            float x = NPC.Center.X + Math.Clamp(aim - NPC.Center.X, -128, 128);
            float y = Shore.Floor(x, p.Bottom.Y, 3, 6, out float surface) ? surface : p.Bottom.Y;
            Face(aim - NPC.Center.X);
            Drift(new Vector2(x, y - 48 + 4 * MathF.Sin(Age * .085f)), 3.45f);
            if (Host && Age > 38 && Math.Abs(p.Center.X - NPC.Center.X) < 103 && Sight(p)
               && Shore.Floor(NPC.Center.X, NPC.Bottom.Y, 1, 3, out float floor)
               && Shore.Free(new Vector2(NPC.Center.X, floor - 42), 32, 80))
            {
                NPC.velocity = Vector2.Zero;
                // Сохраняем исходную высоту. На первом кадре нет рывка к земле.
                Change(Wind, floor, Math.Clamp(floor - NPC.Bottom.Y, 0, 48));
                // Если игра не смогла создать слабое место, пропускаем эту атаку.
                if (!VowMark.Attach(this, Tongue, 0))
                    Change(Rest, floor);
            }
            return;
        }
        NPC.velocity = Vector2.Zero;
        if (State == Wind)
        {
            if (Age == 1)
                Cue(SoundID.Item4);
            // Сначала дух всплывает, затем быстро опускается за восемь тиков.
            float rise = MathHelper.SmoothStep(B, 24f, Age / 38f);
            float drop = Math.Clamp((Age - 46f) / 8f, 0f, 1f);
            NPC.Bottom = new Vector2(NPC.Center.X, A - rise * (1f - drop * drop));
            if (Age < Charge)
                return;
            Cue(SoundID.Item35);
            // По одной волне в каждую сторону. 4 пикселя за тик × 36 тиков = 9 тайлов.
            for (int d = -1; d <= 1; d += 2)
                MarshStrike.Emit(NPC, Shot.Wave, NPC.Bottom - new Vector2(0, 7), new Vector2(4 * d, 0), 16, 14);
            Change(Strike, A);
        }
        else if (State == Strike && Age >= 9)
            Change(Rest, A);
        else if (State == Rest)
        {
            // Отдача заканчивается плавным возвращением на высоту полёта.
            NPC.Bottom = new Vector2(NPC.Center.X, A - MathHelper.SmoothStep(0, 17, Age / 25f));
            if (Age >= 44)
                Change(Seek);
        }
        else if (State == Stun && Age >= Fold)
        {
            Vector2 floor = NPC.Bottom;
            NPC.height = 60;
            NPC.Bottom = floor;
            Change(Seek);
        }
    }

    // Игрок ударил по языку. Сохраняем координаты искр и уменьшаем высоту лежащего врага.
    internal void Silence()
    {
        Vector2 hit = Tongue;
        NPC.height = 32;
        NPC.Bottom = new Vector2(NPC.Center.X, A);
        Change(Stun, hit.X, hit.Y);
    }
    protected override void Cues(SpriteBatch b, Vector2 screen)
    {
        // Язык светится в центре своего хитбокса, без прицела поверх персонажа.
        if (State == Stun && Age < 12)
            Signals.Shimmer(b, new Vector2(A, B) - screen, Age, true);
        if (State == Strike || State == Rest && Age < 7)
        {
            int age = State == Strike ? Age : Age + 9;
            Signals.Chime(b, new Vector2(NPC.Center.X, A) - screen, age);
        }
        if (State != Wind)
            return;
        float charge = Math.Clamp(Age / 46f, 0, 1);
        Vector2 core = Tongue - screen;
        Signals.Glint(b, core, Age, true, .32f + charge * .66f);
        // Лёгкие искры поднимаются вдоль верёвки и исчезают у языка.
        for (int i = 0; i < 4; i++)
        {
            float t = (Age + 8 * i) % 32 / 32f;
            float radius = 4 + 16 * (1 - t);
            float dx = MathF.Sin(t * 4.7f + i * 2.4f) * radius;
            Vector2 point = core + new Vector2(dx, 46 * (1 - t));
            Signals.Ember(b, point, Age + 3 * i, MathF.Sin(t * MathHelper.Pi) * (.28f + .72f * charge));
        }
    }
}

// ПЛАКАЛЬЩИК. Raise задаёт время до топота. Kneel задаёт длительность оглушения.
public sealed class Mourner : SpiritMob
{
    // SpiritMob отключает обычную добычу. Осколки создаём только на стороне мира.
    public override bool PreKill()
    {
        if (Host)
        {
            int count = Main.rand.Next(2) + Main.rand.Next(2);
            if (count > 0)
            {
                int shard = ModContent.ItemType<global::gegwdwdw.Content.Items.Materials.ShadowShard>();
                Terraria.Item.NewItem(NPC.GetSource_Loot(), NPC.Hitbox, shard, count);
            }
        }

        return base.PreKill();
    }

    // После двух попаданий в опору вместо топота Плакальщик встаёт на колени.
    internal const int Raise = 54, Kneel = 90;
    protected override int Frames => 28;
    protected override int Pose => State switch
    {
        Wind => 8 + Math.Min(5, Age * 6 / Raise),
        Stun => 14 + Age / 6 % 6,
        Strike => 24 + Age / 3 % 4,
        Special => 20 + Age / 5 % 4,
        Rest => Age < 8 ? 27 : 0,
        _ => Age / 7 % 8
    };
    public override void SetDefaults() => Stats(36, 108, 310, 11, 38, .08f, false);
    // Положение опорной ноги определяет зафиксированная метка удара.
    // Держим выбранную сторону даже при развороте игрока в середине замаха.
    internal Vector2 Knee => NPC.Bottom + new Vector2(-Side * 25, -47);
    // Счётчик ударов по опоре обнуляется перед каждым новым топотом.
    internal int NailHits;
    public override void SendExtraAI(System.IO.BinaryWriter w) => w.Write((byte)NailHits);
    public override void ReceiveExtraAI(System.IO.BinaryReader r)
    {
        NailHits = r.ReadByte();
        NPC.height = State == Stun ? 44 : 108;
    }
    public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
    {
        if (State == Stun)
            // На коленях получает на 45% больше урона.
            modifiers.FinalDamage *= 1.45f;
    }

    // Единый прямоугольник бил бы по пустому месту под плащом.
    // Возвращаем ту часть спрайта, с которой соприкасается игрок.
    public override bool ModifyCollisionData(Rectangle victimHitbox, ref int immunityCooldownSlot,
        ref MultipliableFloat damageMultiplier, ref Rectangle npcHitbox)
    {
        int x = (int)NPC.Bottom.X;
        int y = (int)NPC.Bottom.Y;
        int shift = State == Strike ? 16 : State == Special ? 10 : 0;
        npcHitbox = new Rectangle(x - 21, y - 116 + shift, 42, 48);
        if (npcHitbox.Intersects(victimHitbox))
            return false;

        for (int side = -1; side <= 1; side += 2)
        {
            int lift = State == Special ? 22 : 0;
            if (State == Wind && side == Side)
                lift = Math.Min(40, (Pose - 7) * 10);
            if (State == Seek)
                lift = (int)(14 * Math.Max(0, MathF.Sin(Pose * MathHelper.PiOver4) * side * Side));

            // Во время замаха нога и её хитбокс поднимаются вместе.
            int lateral = side == Side ? 25 : 28;
            var leg = new Rectangle(x + side * lateral - 7, y - 67 + shift, 14, 67 - lift - shift);
            if (leg.Intersects(victimHitbox))
            {
                npcHitbox = leg;
                break;
            }
        }
        return false;
    }

    // После второго попадания в опору прижимаем спрайт к земле, сохраняя точку под ногами.
    internal void Buckle()
    {
        Vector2 foot = NPC.Bottom;
        NPC.height = 44;
        NPC.Bottom = foot;
        Change(Stun);
    }
    protected override void Think(Player p)
    {
        if (State == Wind && Math.Abs(A - NPC.Center.X) > 1)
            Face(A - NPC.Center.X);
        bool ground = Ground;
        float dx = p.Center.X - NPC.Center.X;
        if (State == Seek)
        {
            Face(dx);
            NPC.knockBackResist = .08f;
            float aim = dx + Math.Clamp(p.velocity.X * 11, -35, 35);
            float offset = aim - Side * 32;
            NPC.velocity.X = MathHelper.Lerp(NPC.velocity.X, Math.Clamp(offset * .1f, -2.5f, 2.5f), .14f);
            Gravity();
            // При заходе под ноги сначала отходит, освобождая место для шага.
            if (!Host || !ground || Age < 26)
                return;
            float x = NPC.Center.X + Side * 32;
            if (Math.Abs(offset) < 19 && Math.Abs(NPC.Bottom.Y - p.Bottom.Y) < 70 &&
                Shore.Floor(x, NPC.Bottom.Y, 1, 1, out float floor) &&
                Math.Abs(floor - NPC.Bottom.Y) <= 16 &&
                Shore.Floor(NPC.Center.X - Side * 32, NPC.Bottom.Y, 1, 1, out _) &&
                Shore.Clear(NPC.Bottom - new Vector2(0, 23), new Vector2(x, floor - 12)))
            {
                NPC.velocity = Vector2.Zero;
                NailHits = 0;
                // В A и B остаётся точка будущего удара. Колено на противоположной стороне.
                Change(Wind, x, floor);
                if (!VowMark.Attach(this, Knee, 1))
                    Change(Rest);
            }
            else if (Age > 45 && (NPC.collideX || Math.Abs(dx) > 170 || p.Bottom.Y < NPC.Bottom.Y - 50))
            {
                // Прыжок помогает догнать игрока за преградой. Сначала ищем пол в месте посадки.
                float vx = Math.Clamp(aim / 44, -4.75f, 4.75f);
                if (Shore.Floor(NPC.Center.X + vx * 44, NPC.Bottom.Y, 6, 8, out _) &&
                    Shore.Free(NPC.Top - new Vector2(0, 14), 28, 26))
                {
                    NPC.velocity = new Vector2(vx, -8.1f);
                    Change(Special);
                }
            }
            return;
        }
        NPC.knockBackResist = 0;
        if (State == Special)
        {
            Gravity();
            if (Age > 4 && ground)
                Change(Seek);
            return;
        }
        NPC.velocity = Vector2.Zero;
        if (State == Wind && Age >= Raise)
        {
            var impact = new Vector2(A, B);
            // Удар только под поднятой ходулей. Щепки летят от корпуса, не сквозь ноги.
            MarshStrike.Emit(NPC, Shot.Stamp, impact - new Vector2(0, 20), Vector2.Zero, 24, 21);
            for (int i = 0; i < 3; i++)
                MarshStrike.Emit(NPC, Shot.Splinter, impact + new Vector2(Side * 5, -8),
                    new Vector2(Side * (2.45f + i * 1.2f), -5.3f + i * 1.45f), 16, 14);
            DustBurst(impact, 10, Color.SandyBrown);
            Cue(SoundID.Item14);
            Change(Strike);
        }
        else if (State == Strike && Age >= 12)
            Change(Rest);
        else if (State == Rest && Age >= 27)
            Change(Seek);
        else if (State == Stun && Age >= Kneel)
        {
            Vector2 bottom = NPC.Bottom;
            // Перед подъёмом проверяем, что над плащом достаточно места для полной высоты.
            if (!Shore.Free(bottom - new Vector2(0, 54), 36, 108))
            {
                NPC.EncourageDespawn(30);
                return;
            }
            NPC.height = 108;
            NPC.Bottom = bottom;
            Change(Seek);
        }
    }

    protected override void Cues(SpriteBatch b, Vector2 screen)
    {
        if (State == Stun)
            Signals.BreakFlash(b, Knee - screen, Signals.Gold, Age);
        if (State != Wind)
            return;
        Vector2 toe = new Vector2(A, B) - screen, knee = Knee - screen;
        // Видимая ширина метки совпадает с шириной удара (20 пикселей).
        toe.Y -= 2;
        Signals.Line(b, toe - new Vector2(10, 0), toe + new Vector2(10, 0), Signals.Violet, 3);
        float remaining = 1 - MathHelper.Clamp(Age / (float)Raise, 0, 1);
        Signals.Line(b, toe - new Vector2(10 * remaining, 0), toe + new Vector2(10 * remaining, 0), Color.White, 1);
        Signals.Line(b, toe, toe - new Vector2(0, 42), Signals.Violet * (.22f + .55f * Age / Raise));
        Signals.Ring(b, knee, 10, 10, Signals.Gold);
        for (int i = 0; i < 2 - NailHits; i++)
            Signals.Spark(b, knee + new Vector2(i * 9 - 4, -16), Signals.Gold, 3);
    }
}
