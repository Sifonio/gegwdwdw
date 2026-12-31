using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using static System.MathF;
using static gegwdwdw.Content.Items.Weapons.ArmsBalance;
using static gegwdwdw.Content.Items.Weapons.WraithArt;

namespace gegwdwdw.Content.Items.Weapons;

// Оковы Призрака. Кисть держит середину цепи. При замахе сначала выходит
// кинжал, затем кадило догоняет его и натягивает вторую половину цепи.
// Базовый темп и радиус задаются в SpiritArms.cs через CenserTicks и SpinRadius.
public sealed class CenserCast : HeldSpirit
{
    public override string Texture => "gegwdwdw/Content/Items/Weapons/SoulCenser";
    protected override int Weapon => ModContent.ItemType<SoulCenser>();

    // Оба рисунка 36×18 направлены вправо, центр кольца находится в точке (4, 9).
    private static readonly Vector2 Ring = new(4f, 9f);
    private const float EndLength = 32f; // Длина от кольца до конца спрайта в пикселях.
    private const int Finish = 8;         // Тиков на торможение и возврат руки после отпускания ЛКМ.

    // Время разгона в долях замаха Windup. При базовой скорости один замах равен 4 тикам.
    // Чем больше коэффициент, тем дольше конец цепи набирает скорость.
    private const float BladeRamp = 1f;  // Кинжал выходит на рабочую скорость первым.
    private const float WeightRamp = 3f; // Кадило отстаёт при старте.
    private const int SyncTime = 5;      // К этому моменту кадило догоняет кинжал.

    // У каждой половины свои звенья и след, точка хвата hand у них общая.
    private readonly ChainEnd knife = new(true);
    private readonly ChainEnd censer = new(false);
    private Vector2 hand;
    private float radius, opacity; // Фактический радиус попадания и прозрачность при возврате.

    // В ai[0] храним режим. 0 и 1 — вращение, 2 и 3 — возврат с тем же направлением.
    private bool Finishing => Move >= 2;
    private int Turn => (Move & 1) == 0 ? 1 : -1;
    // Плечо включается при замахе и плавно возвращается в исходную позу.
    // Считаем по возрасту атаки, чтобы частота отрисовки не влияла на движение.
    internal float ShoulderWeight => Finishing ? 1f - Ease(1f, Finish, Age) : Ease(0f, 4f, Age);

    // Замах меняется вместе со скоростью атаки, оставаясь в пределах 2–6 тиков.
    private int Windup => Math.Clamp((Duration + 3) / 6, 2, 6);

    public override void SetDefaults()
    {
        base.SetDefaults();
        Projectile.width = Projectile.height = SpinRadius * 2;
        Projectile.netImportant = true;
        // Призрачная цепь проходит сквозь блоки. Под ногами круг не обрезается.
        Projectile.ownerHitCheck = false;
    }

    protected override void UpdatePose(Player p)
    {
        if (Finishing && Age > Finish)
        {
            Projectile.Kill();
            return;
        }

        // Направление взгляда меняется сразу при переходе курсора на другую сторону.
        // Вращение сохраняет набранную скорость и направление до следующей атаки.
        // Из мыши читаем только у владельца, по сети передаём уже выбранную сторону.
        if (IsOwner && !Finishing && (Age == 1 || p.channel))
        {
            float x = Main.MouseWorld.X - p.MountedCenter.X;
            int face = Abs(x) < 1f ? Side : x < 0f ? -1 : 1;
            if (face != Side)
            {
                Projectile.velocity = Vector2.UnitX * face;
                p.ChangeDir(face);
                Projectile.netUpdate = true;
            }
            if (Age == 1 && Turn != face)
            {
                Projectile.ai[0] = face < 0 ? 1f : 0f;
                Projectile.netUpdate = true;
            }
        }

        // Разгон добавляется только к первому обороту. Даже короткий щелчок
        // заканчивается полным кругом, а при удержании кисть продолжает движение.
        int elapsed = Age - 1; // HeldSpirit прибавляет единицу до вызова UpdatePose.
        int delay = Windup;
        bool fullTurn = elapsed >= delay + Duration && (elapsed - delay) % Duration == 0;
        // Только владелец решает, когда отпущена кнопка. Остальные получают фазу по сети.
        if (IsOwner && !Finishing && fullTurn && !p.channel)
        {
            Projectile.ai[0] += 2f;
            Projectile.ai[2] = 1f;
            Projectile.netUpdate = true;
            elapsed = 0;
        }
        // Поддерживаем позу до конца движения. Запас timeLeft нужен при потере связи.
        p.itemTime = p.itemAnimation = 2;
        if (IsOwner && !Finishing)
        {
            Projectile.timeLeft = 150;
            if (elapsed == 0 || fullTurn) Projectile.netUpdate = true;
        }
        // Не даём дополнительного попадания в удлинённом первом обороте.
        Projectile.localNPCHitCooldown = Duration + Math.Max(0, delay - elapsed);

        // Время каждого конца выражено в тиках. slack = 1 означает полностью
        // провисшую половину цепи, slack = 0 — натянутую. lift задаёт подъём кисти.
        float stop = Finishing ? Ease(0f, Finish, elapsed) : 0f;
        float bladeTime, weightTime, bladeSlack, weightSlack, lift;
        if (Finishing)
        {
            // Кисть тормозит, груз ещё движется по инерции. Урона на возврате нет.
            bladeTime = elapsed * (1f - .5f * elapsed / Finish);
            weightTime = bladeTime + stop * .8f;
            bladeSlack = stop;
            weightSlack = Ease(1f, Finish, elapsed);
            lift = 0f;
        }
        else
        {
            bladeTime = SpinTime(elapsed, delay, true);
            weightTime = SpinTime(elapsed, delay, false);
            // Сначала распрямляется цепь кинжала. Кадило ещё висит под кистью.
            bladeSlack = 1f - Ease(0f, 2f * delay, elapsed);
            weightSlack = 1f - Ease(.5f * delay, WeightRamp * delay, elapsed);
            // Перед броском рука идёт снизу вверх, чуть заходит за верхнюю точку и опускается.
            lift = 1.60f * (1f - Ease(0f, 1.35f * delay, elapsed))
                - .23f * Ease(0f, delay, elapsed) * (1f - Ease(delay, 2.5f * delay, elapsed));
        }

        // Кисть описывает полный круг вокруг плеча и опережает клинок примерно
        // на четверть оборота. Рука подхватывает цепь снизу и хлёстко ведёт её вперёд.
        float rate = MathHelper.TwoPi / Duration;
        float phase = (bladeTime + weightTime) * .5f * rate;
        float up = -MathHelper.PiOver2 * p.gravDir;
        float turn = Turn * p.gravDir;
        float arm = up + turn * (phase + .72f + .18f * Sin(phase) + lift);
        if (Finishing)
        {
            // Отпущенную руку возвращаем к текущей стороне взгляда по короткой дуге.
            float rest = (Side == 1 ? 0f : MathHelper.Pi) + Side * p.gravDir * .88f;
            arm += MathHelper.WrapAngle(rest - arm) * stop;
        }
        Vector2 previous = hand;
        hand = PutHand(p, arm);
        Projectile.Center = hand;

        // Круг урона привязан к фактическому положению кисти. При старте он
        // раскрывается вместе с цепью, на полном обороте сохраняет все шесть блоков.
        knife.Pose(up, turn, bladeTime * rate, bladeSlack);
        censer.Pose(up, turn, weightTime * rate, weightSlack);
        radius = bladeSlack == 0f ? SpinRadius : Min(SpinRadius, Ceiling(Max(knife.Reach, censer.Reach)));

        // Выше рассчитана общая для сервера и клиента геометрия. Далее только эффекты.
        if (Main.dedServ) return;
        opacity = Finishing ? 1f - Ease(1f, Finish - 1f, elapsed) : 1f;
        bool reset = (!Finishing && elapsed == 0) || Vector2.DistanceSquared(previous, hand) > 48f * 48f;
        knife.Track(hand, reset);
        censer.Track(hand, reset);
        // Свист совпадает с выходом клинка на полный радиус и повторяется раз за оборот.
        if (!Finishing && elapsed >= delay * 2 && (elapsed - delay * 2) % Duration == 0)
            SoundEngine.PlaySound(SoundID.Item1 with { Volume = .42f, Pitch = -.22f }, hand);
        // Окружение подсвечивает сама игра. Круглых подложек за оружием нет.
        Lighting.AddLight(knife.LightPoint, new Vector3(.12f, .26f, .40f) * opacity);
        Lighting.AddLight(censer.LightPoint, new Vector3(.22f, .16f, .38f) * opacity);
    }

    // Пройденную часть оборота вычисляем по времени с начала атаки. Пропущенные
    // кадры отрисовки не меняют позу оружия и момент окончания оборота.
    private float SpinTime(int t, int delay, bool dagger)
    {
        // После разгона оба конца движутся в общем ритме без повторных остановок.
        int sync = SyncTime * delay;
        if (t >= sync) return (t - delay) % Duration;
        float ramp = (dagger ? BladeRamp : WeightRamp) * delay;
        float s = t / ramp;
        // Скорость плавно растёт от нуля до единицы. За время разгона конец
        // проходит половину пути, который прошёл бы при постоянной скорости.
        float time = s < 1f ? t * s * s * (1f - .5f * s) : t - .5f * ramp;
        // Постепенно убираем разницу в пройденном пути, чтобы не было рывка на стыке.
        float catchUp = Ease(delay, sync, t);
        return time + (.5f * ramp - delay) * catchUp;
    }

    // Передаём фактическую длительность с учётом бонусов скорости владельца.
    // По времени и фазе другие клиенты самостоятельно восстанавливают положение звеньев.
    public override void SendExtraAI(System.IO.BinaryWriter writer) => writer.Write((byte)Duration);
    public override void ReceiveExtraAI(System.IO.BinaryReader reader)
    {
        Projectile.ai[1] = Math.Clamp((int)reader.ReadByte(), 10, 120);
        Projectile.timeLeft = 150;
    }

    // Как только начинается возврат руки, видимая цепь перестаёт наносить урон.
    public override bool? CanDamage() => !Finishing && radius > 0f ? null : false;

    // Достаточно, чтобы ближайший край врага попал внутрь круга с центром в кисти.
    // Свечение и следы на размер этого круга не влияют.
    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
        => !Finishing && radius > 0f && Vector2.DistanceSquared(hand,
            targetHitbox.ClosestPointInRect(hand)) <= radius * radius;

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        => Sparks(target.Hitbox.ClosestPointInRect(hand), 3, 1.8f, true);

    private sealed class ChainEnd
    {
        private const int Links = 10; // Количество звеньев от кисти до одного кольца.
        private const float Step = (SpinRadius - EndLength) / Links; // Длина одного звена.
        private readonly bool dagger;
        // joints хранит смещения от кисти. Нулевой узел всегда в руке, последний — в кольце.
        private readonly Vector2[] joints = new Vector2[Links + 1];
        private readonly Vector2[] trail;
        private int history; // Сколько отрезков действительно пройдено после появления или телепортации.
        private float rotation, taut; // Наклон самого предмета и степень натяжения цепи.
        private float pulse, glint;   // Яркость взмаха и положение блика на звеньях.
        private Color Tint => dagger ? new Color(74, 175, 255) : new Color(166, 115, 255);
        private Color Edge => dagger ? new Color(193, 248, 255) : new Color(209, 195, 255);
        internal Vector2 LightPoint => trail[0];
        private bool ready;
        internal Vector2 Tip { get; private set; }
        internal float Reach => Tip.Length();

        internal ChainEnd(bool dagger)
        {
            this.dagger = dagger;
            // Клинок оставляет длинный тонкий росчерк, кадило — короткий шлейф пламени.
            trail = new Vector2[dagger ? 8 : 6];
        }

        internal void Pose(float up, float turn, float phase, float slack)
        {
            // Движение чередует резкий взмах и свободное скольжение. Все добавки
            // периодичны, поэтому на границе оборотов нет скачка скорости или угла.
            float beat = phase * 2f - .65f;
            float sweep = phase - .66f + .14f * Sin(phase) - .095f * Sin(beat);
            float lag = dagger ? .085f : MathHelper.Pi - .18f + .115f * Sin(beat - .8f);
            float axis = up + turn * (sweep + lag);
            taut = 1f - slack;
            pulse = .5f - .5f * Cos(beat);
            glint = ((phase / MathHelper.TwoPi + (dagger ? .02f : .52f)) % 1f) * (Links + 3f) - 1f;

            // Удар кисти проходит от руки к кольцу. В начале цепь собрана в петлю,
            // затем натягивается. При разгоне кадило тянет за собой более длинную дугу.
            float drag = (dagger ? .14f : .23f) + .13f * Sin(beat - .4f);
            float bend = MathHelper.Lerp(drag, dagger ? 1.86f : 2.12f, slack);
            for (int i = 0; i < Links; ++i)
            {
                float u = (i + .5f) / Links;
                float wave = (.13f + slack * .22f) * Sin(beat - 4.2f * u) * Sin(MathHelper.Pi * u);
                float tangent = axis + turn * (bend * (1f - 2f * u) + wave);
                joints[i + 1] = joints[i] + tangent.ToRotationVector2() * Step;
            }

            // Клинок легче и раньше выпрямляется по касательной к последнему звену.
            // У кадила шарнир запаздывает и мягко покачивается после рывка.
            float hinge = dagger ? -.53f * drag + .12f * Sin(beat - .65f)
                : -.68f * drag + .19f * Sin(beat - 1.35f);
            float tilt = MathHelper.Lerp(hinge, dagger ? -.48f : .66f, slack)
                - (dagger ? .50f : 1.35f) * taut * slack;
            rotation = axis + turn * tilt;
            Tip = joints[Links] + rotation.ToRotationVector2() * EndLength;
        }

        // След строится в мире по реальному движению клинка и огня внутри кадила.
        // Обновление идёт по игровым тикам, при телепортации история сбрасывается.
        internal void Track(Vector2 pivot, bool reset)
        {
            Vector2 point = pivot + joints[Links] + rotation.ToRotationVector2() * (dagger ? 29f : 15f);
            if (!ready || reset || Vector2.DistanceSquared(point, trail[0]) > 80f * 80f)
            {
                Array.Fill(trail, point);
                history = 0;
            }
            else
            {
                history = Math.Min(history + 1, trail.Length - 1);
                for (int i = history; i > 0; --i) trail[i] = trail[i - 1];
            }
            trail[0] = point;
            ready = true;
        }

        // По истории движения строим две сходящиеся дуги. Светлая кромка идёт
        // по траектории острия, а внутренний край изгибается в сторону кисти.
        internal void DrawTrail(Vector2 pivot, int duration, float opacity)
        {
            if (!ready || opacity <= 0f || taut < .08f) return;
            Color mist = Tint, edge = Edge;
            float strength = opacity * taut * (.74f + .26f * pulse);
            // При высокой скорости не даём следу замкнуться в сплошное кольцо.
            int count = Math.Min(history, Math.Max(2, (int)Round(duration * (dagger ? .31f : .22f))));
            Vector2 previous = trail[0], inner = previous;
            for (int i = 0; i < count; ++i)
            {
                Vector2 a = trail[Math.Max(0, i - 1)], d = trail[Math.Min(count, i + 2)];
                for (int j = 1; j <= 3; ++j)
                {
                    float t = j / 3f;
                    Vector2 next = Vector2.CatmullRom(a, trail[i], trail[i + 1], d, t);
                    float u = (i + t) / count;
                    float fade = strength * (1f - u * .94f);
                    float width = (dagger ? 9f : 13f) * Sin(MathHelper.Pi * u) * (1.2f - .6f * u);
                    Vector2 side = (pivot - next).SafeNormalize(Vector2.Zero);
                    Vector2 inside = next + side * width;

                    // Цветная полоса повторяет дугу острия и сужается к хвосту.
                    // Рисуем только вдоль пути, чтобы у концов не возникали цветные диски.
                    Vector2 bandStart = Vector2.Lerp(previous, inner, .22f);
                    Vector2 bandEnd = Vector2.Lerp(next, inside, .22f);
                    Line(bandStart, bandEnd, 1.4f + .43f * width, mist * (.32f * fade));
                    Line(previous, next, (dagger ? 2.2f : 2.8f) * (1f - .65f * u), edge * (.96f * fade));
                    if (u < .86f) Line(inner, inside, 1.25f, edge * (.48f * fade));
                    previous = next;
                    inner = inside;
                }
            }
        }

        internal void Draw(Vector2 pivot, float opacity)
        {
            if (!ready || opacity <= 0f) return;
            // Чередуем размеры соседних звеньев, чтобы показать поворот колец цепи.
            for (int i = 0; i < Links; ++i)
            {
                Vector2 a = pivot + joints[i], b = pivot + joints[i + 1];
                Line(a, b, 2.5f, Deep * opacity);
                Vector2 mid = (a + b) * .5f;
                Sprite(Link, 1, 0, mid, new Vector2(5f, 3f), (b - a).ToRotation(),
                    i % 2 == 0 ? 1f : .8f, Color.White * opacity);
                // Короткий блик идёт вдоль звена и не выходит за его края.
                float shine = 1f - Abs(glint - i) * .64f;
                if (shine > 0f)
                {
                    Vector2 half = (b - a) * .24f;
                    Line(mid - half, mid + half, 1.3f, Edge * (shine * opacity * taut));
                }
            }
            Sprite(dagger ? Blade : Lantern, 1, 0, pivot + joints[Links], Ring, rotation, 1f, Color.White * opacity);
        }
    }

    public override bool PreDraw(ref Color lightColor)
    {
        // Сперва рисуем оба следа за оружием, затем сами цепи и закреплённые на них предметы.
        knife.DrawTrail(hand, Duration, opacity);
        censer.DrawTrail(hand, Duration, opacity);
        censer.Draw(hand, opacity);
        knife.Draw(hand, opacity);
        return false;
    }
}

// Terraria вращает руку и рисует наплечник отдельным слоем. При вращении Оков
// двигаем штатный слой плеча, сохраняя положение кисти, цепи и круга урона.
public sealed class CenserShoulderPlayer : ModPlayer
{
    // Учитываем оружие конкретного игрока. После смены предмета или завершения
    // атаки используются обычные параметры отрисовки без сохранённого смещения.
    private static float Weight(ref PlayerDrawSet d)
    {
        Player p = d.drawPlayer;
        if (d.headOnlyRender || d.hideEntirePlayer || d.isSleeping || !d.usesCompositeTorso
            || d.hideCompositeShoulders || p.dead || p.ghost || !p.compositeFrontArm.enabled
            || (uint)p.heldProj >= Main.maxProjectiles) return 0f;
        Projectile held = Main.projectile[p.heldProj];
        return held.active && held.owner == p.whoAmI && held.ModProjectile is CenserCast cast
            ? cast.ShoulderWeight : 0f;
    }

    public override void ModifyDrawInfo(ref PlayerDrawSet d)
    {
        float weight = Weight(ref d);
        if (weight <= 0f) return;

        // Берём угол уже выставленной руки. Точка у верхней части рукава описывает
        // небольшую дугу вокруг сустава. Размеры заданы в пикселях спрайта игрока.
        Player p = d.drawPlayer;
        Vector2 sleeve = new(-1.9f * p.direction, 2.2f * p.gravDir);
        Vector2 offset = new Vector2(1.9f * p.direction, -.45f * p.gravDir)
            + sleeve.RotatedBy(d.compositeFrontArmRotation);
        // Добавляем к смещению брони, чтобы сохранить анимацию бега и прыжка.
        d.frontShoulderOffset += offset.RotatedBy(p.bodyRotation) * weight;
    }

    public override void TransformDrawData(ref PlayerDrawSet d)
    {
        // Наклоняем только наплечник надетой брони. Плечо без брони уже движется
        // через frontShoulderOffset. Угол ограничен, чтобы накладка не переворачивалась.
        Player p = d.drawPlayer;
        if (p.body <= 0) return;
        float weight = Weight(ref d);
        if (weight <= 0f) return;

        float arm = d.compositeFrontArmRotation;
        float tilt = (.30f * Sin(arm) + .13f * (1f - Cos(arm)) * p.direction * p.gravDir) * weight;
        var armor = TextureAssets.ArmorBodyComposite[p.body].Value;
        Rectangle shoulder = d.compFrontShoulderFrame;
        // Маска свечения расположена на четыре ряда ниже основного кадра.
        Rectangle glow = shoulder;
        glow.Y += 4 * shoulder.Height;
        for (int i = 0; i < d.DrawDataCache.Count; i++)
        {
            DrawData part = d.DrawDataCache[i];
            if (part.texture != armor || (part.sourceRect != shoulder && part.sourceRect != glow)) continue;
            part.rotation += tilt;
            d.DrawDataCache[i] = part;
        }
    }
}
