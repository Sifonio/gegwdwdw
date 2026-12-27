using System;
using System.IO;
using Balance = gegwdwdw.MarshSpirits.GlasswingBalance;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;

namespace gegwdwdw.MarshSpirits;

// Два охотника хардмода. Сначала идёт Стеклокрыл, ниже — Собиратель имён.
// Параметры моли вынесены в GlasswingBalance.cs. Оба вида используют
// общий цикл SpiritMob.AI, который один раз за тик увеличивает Age.
public sealed class Glasswing : SpiritMob
{
    // A помнит разбитую среднюю иглу, B считает оставшуюся паузу от тени.
    internal const int Deploy = Balance.ChargeTicks;

    // Координаты в пикселях мира. При входе в Wind один раз сохраняем
    // точку у ног игрока. Вне замаха это поле пустое.
    private Vector2? lockedAim;

    // Каналы NPC.ai уже заняты фазой, таймером, разбитой иглой и паузой.
    // Дополнительные данные нужны, чтобы у всех игроков совпадал угол игл,
    // даже если кто-то подключился к игре за мгновение до выстрела.
    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write(lockedAim.HasValue);
        if (lockedAim is Vector2 point)
        {
            writer.Write(point.X);
            writer.Write(point.Y);
        }
    }

    public override void ReceiveExtraAI(BinaryReader reader)
    {
        lockedAim = reader.ReadBoolean() ? new Vector2(reader.ReadSingle(), reader.ReadSingle()) : null;
    }

    internal bool Broken => A != 0;
    internal int Delay => (int)B;
    private int breakAge = 12;
    // 36 кадров в Art/Glasswing.png. 0–7 полёт, 8–25 замах, 26–35 отдача.
    // Художник разметил движение на 48 тиков. Масштабируем только анимацию,
    // чтобы изменение ChargeTicks в настройках не сбивало момент выстрела.
    private int WindFrameTime => Math.Clamp(Age * 48 / Deploy, 0, 48);
    protected override int Frames => 36;
    protected override int Pose => State switch
    {
        Wind when WindFrameTime < 18 => 8 + WindFrameTime / 3,
        Wind when WindFrameTime < 40 => 14 + (WindFrameTime - 18) / 3 % 8,
        Wind => 22 + Math.Min(3, (WindFrameTime - 40) / 2),
        Rest when Age < 20 => 26 + Age / 2,
        Rest => ((Age - 20) / 4 + 4) % 8,
        _ => IdleTick / 4 % 8
    };
    public override void SetDefaults() => Stats(38, 40, Balance.Health, Balance.Defense,
        Balance.ContactDamage, .18f, true);

    // В раскрытом кадре нижние кончики крыльев находятся на 46 пикселей
    // ниже центра. Подвешиваем иглы под ними, сохраняя просвет в 2 пикселя.
    private const float NeedleY = 59f;
    private Vector2 Needle(int side) => NPC.Center + new Vector2(32 * side, NeedleY);
    // Первое попадание в замахе выключает центральную иглу. Дальнейшие
    // удары всё ещё отнимают здоровье, но не убирают боковые иглы.
    public override void HitEffect(NPC.HitInfo hit)
    {
        if (State != Wind || Broken || hit.Damage <= 0)
            return;
        breakAge = 0;
        DustBurst(Crystal(0), 8, Color.Aquamarine);
        if (Host)
        {
            A = 1;
            NPC.netUpdate = true;
        }
    }
    internal void Postpone()
    {
        // Приостановка на 60 тиков добавляется к оставшемуся времени, не стирая сломанную иглу.
        B += 60;
        NPC.netUpdate = true;
    }
    protected override void Think(Player p)
    {
        if (breakAge < 12)
            breakAge++;
        NPC.knockBackResist = State == Seek ? .18f : 0;
        bool waiting = B > 0;
        if (waiting)
        {
            B--;
            // Отменяем только прибавку Age из SpiritMob.AI. При паузе
            // от тени точка остаётся там, где её видел игрок.
            NPC.ai[1]--;
            if (State == Wind)
            {
                NPC.velocity = Vector2.Zero;
                return;
            }
        }
        if (State == Rest)
        {
            NPC.velocity *= .92f;
            if (Age >= Balance.RecoveryTicks && B <= 0)
                Change(Seek);
            return;
        }
        if (State == Wind)
        {
            NPC.velocity = Vector2.Zero;
            // Основной залп выполняется после обновления всех NPC. Страховка
            // на следующем тике сохраняет паузу от тени и не дублирует залп.
            if (Host && Age > Deploy)
                ReleaseIfReady();
            return;
        }
        if (State != Seek)
            return;
        // Даже на подлёте моль не обгоняет игрока по прогнозу. Высоты двух
        // противников отличаются, а заряжать залп одновременно им нельзя.
        int lane = NPC.whoAmI % 2 == 0 ? 1 : -1;
        foreach (var n in Main.ActiveNPCs)
            if (n != NPC && n.type == Type && n.DistanceSQ(NPC.Center) < 360 * 360)
            {
                lane = NPC.whoAmI < n.whoAmI ? -1 : 1;
                break;
            }
        float height = 152 + lane * 32 + 16 * MathF.Sin(Age * .047f);
        Vector2 goal = p.Center - new Vector2(0, height);
        if (!Shore.Clear(p.Center, goal))
            goal = p.Center + new Vector2(-lane * 32, -110);
        Drift(goal, Balance.FlightSpeed, .14f);
        float dy = p.Center.Y - NPC.Center.Y;
        // Проверяем высоту, видимость и свободное место под крыльями.
        // При смене цели старую точку нельзя переносить в следующий залп.
        if (Host && Age >= 32 && !waiting && B <= 0 && dy >= 102 && dy < 266 &&
           Math.Abs(p.Center.X - NPC.Center.X) < 42 && Sight(p)
           && Shore.Free(NPC.Center + new Vector2(0, 40), 88, 66) && !OtherVolley())
        {
            NPC.velocity = Vector2.Zero;
            // Это единственная запись цели за атаку. При смене направления,
            // прыжке и даже телепортации игрока отметка не двигается.
            lockedAim = p.Bottom - Vector2.UnitY * 3;
            Change(Wind);
        }
    }
    // Вторая моль ждёт первый залп и ещё часть отдыха первой моли.
    // Ограничение действует только в пределах сектора из MarshWorld.cs.
    private bool OtherVolley()
    {
        foreach (var n in Main.ActiveNPCs)
            if (n != NPC && n.ModNPC is Glasswing m &&
                (m.State == Wind || m.State == Rest && m.Age < Balance.PairGapTicks) &&
                n.DistanceSQ(NPC.Center) < Shore.Radius * Shore.Radius)
                return true;
        return false;
    }

    // Кристаллы отделяются от нижней пары крыльев и сходятся под телом.
    // К концу замаха их центры точно совпадают с местом создания снарядов.
    private Vector2 Crystal(int side)
    {
        float t = MathHelper.SmoothStep(0, 1, (WindFrameTime - (side == 0 ? 0 : 4)) / 28f);
        float floatY = MathF.Sin(IdleTick * .23f + side) * 2f * Math.Clamp((48 - WindFrameTime) / 10f, 0, 1);
        Vector2 root = NPC.Center + new Vector2(side * 40, side == 0 ? 18 : 28);
        return Vector2.Lerp(root, Needle(side), t) + new Vector2(side * 9 * MathF.Sin(t * MathHelper.Pi), floatY);
    }

    // MarshWorld.PostUpdateNPCs вызывает этот метод после хода Собирателя.
    // При смерти цели снарядов не будет. Сохраняем исходную точку до конца
    // цикла по трём иглам, чтобы все они падали на заранее отмеченную площадку.
    internal void ReleaseIfReady()
    {
        if (!Host || State != Wind || Age < Deploy || Delay > 0)
            return;
        if (NPC.HasValidTarget && lockedAim is Vector2 target)
        {
            for (int i = -1; i <= 1; i++)
            {
                if (i == 0 && Broken)
                    continue;
                Vector2 start = Needle(i);
                MarshStrike.FireNeedle(NPC, start, target.X, i);
            }
        }
        NPC.velocity = Vector2.Zero;
        lockedAim = null;
        // На время отдачи сохраняем информацию о разбитой игле для вспышки.
        Change(Rest, A);
    }

    protected override void Cues(SpriteBatch b, Vector2 screen)
    {
        if (State == Rest && Age < 12)
        {
            for (int i = -1; i <= 1; i++)
                if (i != 0 || !Broken)
                    Signals.Shimmer(b, Needle(i) - screen, Age, false);
            return;
        }
        if (State != Wind)
            return;
        // Свет в точке падения остаётся на месте, пока игрок отбегает.
        // Видимую метку и все три снаряда привязываем к одной координате X.
        if (lockedAim is Vector2 mark)
            Signals.Glint(b, mark - screen, IdleTick, false, Delay > 0 ? .25f : .65f);
        if (Broken && breakAge < 12)
            Signals.Shimmer(b, Crystal(0) - screen, breakAge, false);
        for (int i = -1; i <= 1; i++)
        {
            if (i == 0 && Broken)
                continue;
            float grow = MathHelper.SmoothStep(0, 1, (WindFrameTime - (i == 0 ? 0 : 4)) / 19f);
            if (grow <= 0)
                continue;
            Vector2 pos = Crystal(i) - screen;
            Color tint = Delay > 0 ? new Color(153, 170, 192) : Color.White;
            Vector2 velocity = lockedAim is Vector2 point
                ? MarshStrike.LaunchVelocity(Needle(i), point.X, i)
                : Vector2.UnitY;
            float angle = velocity.ToRotation() - MathHelper.PiOver2;
            float turn = MathHelper.SmoothStep(0, 1, (WindFrameTime - 25f) / 18f);
            float rotation = MathHelper.WrapAngle(angle) * turn;
            Signals.Glint(b, pos, IdleTick + 4 * i + 8, false, .62f * grow);
            MarshStrike.DrawNeedle(b, pos, rotation, tint * grow, .35f + .65f * grow);
            if (WindFrameTime >= 36 && Delay == 0)
                Signals.Glint(b, pos + new Vector2(0, -6).RotatedBy(rotation), Age + 2 * i, false, .9f);
        }
    }
}

// СОБИРАТЕЛЬ ИМЁН. На замахе оставляет у цели одну неподвижную тень.
// VowMark.cs обрабатывает разрыв тени, MarshStrike.cs проверяет радиус разреза.
public sealed class NameStealer : SpiritMob
{
    // Одна бирка за каждые 14 тиков. В фазе Wind параметры A и B — координаты тени.
    internal const int Countdown = 84;
    protected override int Frames => 24;
    protected override int Pose => State switch
    {
        Wind when Age >= 35 => 13 + IdleTick / 6 % 3,
        Wind => 8 + Age / 5,
        Strike => 16 + Math.Min(7, Age / 3),
        Stun when Age < 18 => 13 - Age / 3,
        _ => IdleTick / 6 % 8
    };
    public override void SetDefaults() => Stats(36, 68, 665, 25, 66, .14f, true);
    // Вызывается из VowMark.HitEffect. В Stun разрез уже не создаётся.
    internal void Torn() => Change(Stun, A, B);
    protected override void Think(Player p)
    {
        NPC.knockBackResist = State == Seek ? .14f : 0;
        if (State == Seek)
        {
            // Меняем фланг не чаще чем раз в 0,7 с. Игрок может развернуться и поймать охотника.
            if (Host && (Age % 42 == 1 || A == 0))
            {
                A = -p.direction;
                B = Math.Clamp(p.velocity.Y * 8, -46, 42);
                NPC.netUpdate = true;
            }
            Face(p.Center.X - NPC.Center.X);
            var goal = p.Center + new Vector2(A * 168 + Math.Clamp(p.velocity.X * 11, -78, 78), -46 + B + 20 * MathF.Sin(Age * .069f));
            if (!Shore.Clear(p.Center, goal))
                goal = p.Center + new Vector2(A * 76, -112);
            Drift(goal, 6.7f, .12f);
            float dist = NPC.Distance(p.Center);
            if (!Host || Age < 46 || dist < 74 || dist > 314 || !Sight(p) || VowMark.Marked(p.whoAmI))
                return;
            if ((NPC.Center.X - p.Center.X) * p.direction > 0 && Age < 106)
                return;
            Vector2 at = p.Center;
            NPC.velocity = Vector2.Zero;
            Change(Wind, at.X, at.Y);
            if (!VowMark.Attach(this, at, 2))
            {
                Change(Rest);
                return;
            }
            // Новая тень задерживает только ближайшую моль в пределах 35 тайлов.
            Glasswing nearest = null;
            float best = Shore.Radius * Shore.Radius;
            foreach (var n in Main.ActiveNPCs)
            {
                if (n.ModNPC is not Glasswing m || m.State == Retreat)
                    continue;
                float r = n.DistanceSQ(at);
                if (r <= best)
                {
                    nearest = m;
                    best = r;
                }
            }
            nearest?.Postpone();
            return;
        }
        NPC.velocity = Vector2.Zero;
        if (State == Wind)
        {
            // Тень стоит в точке (A, B), пока её хозяин смещается вбок.
            // Касание самого Собирателя остаётся опасным до оглушения.
            Vector2 stamp = new Vector2(A, B);
            int side = NPC.Center.X < stamp.X ? -1 : 1;
            var flank = stamp + new Vector2(side * 116, -64 - 28 * MathF.Sin(Age * MathHelper.Pi / Countdown));
            if (Shore.Clear(NPC.Center, flank))
                Drift(flank, 3.8f, .42f);
            if (Age == 1)
                Cue(SoundID.Item8);
            if (Age >= Countdown)
            {
                NPC.velocity = Vector2.Zero;
                Cue(SoundID.Item71);
                MarshStrike.Emit(NPC, Shot.Cut, new Vector2(A, B), Vector2.Zero, 42, 36);
                Change(Strike);
            }
        }
        else if (State == Strike && Age >= 24)
            Change(Rest);
        else if ((State == Rest && Age >= 34) || (State == Stun && Age >= 71))
            Change(Seek);
    }
    protected override void Cues(SpriteBatch b, Vector2 screen)
    {
        if (State == Stun)
            Signals.BreakFlash(b, new Vector2(A, B) - screen, Signals.Red, Age);
        if (State != Wind)
            return;
        // Шесть бирок гаснут через каждые 14 тиков.
        for (int i = 0; i < 6; i++)
        {
            // Бирки рисуются один раз поверх раскрывающейся подкладки.
            // Нить и ярлык движутся вместе с соответствующей стороной пальто.
            float open = MathHelper.Clamp((Age + 3) / 18f, .22f, 1f);
            float dx = (i - 2.5f) * 7 * open;
            float sway = MathF.Sin(IdleTick * .16f + i);
            var tie = NPC.Bottom - screen + new Vector2(Side * dx, -56 + Math.Abs(dx) * .55f);
            var tag = (tie + new Vector2(2 * sway, 6 + sway)).Floor();
            bool lit = i >= Age / 14;
            Signals.Line(b, tie, tag, new Color(176, 115, 70), 1);
            Signals.Line(b, tag, tag + new Vector2(0, 9), new Color(49, 18, 30), 6);
            Signals.Line(b, tag + Vector2.UnitY, tag + new Vector2(0, 8),
                lit ? Color.Wheat : new Color(95, 43, 53), 4);
            Signals.Line(b, tag + new Vector2(-1, 4), tag + new Vector2(1, 4), new Color(101, 57, 55), 1);
        }
    }
}
