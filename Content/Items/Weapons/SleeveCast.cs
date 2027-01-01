using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;
using static gegwdwdw.Content.Items.Weapons.ArmsBalance;
using static gegwdwdw.Content.Items.Weapons.WraithArt;

namespace gegwdwdw.Content.Items.Weapons;

// ЛКМ — две призрачные ладони смыкаются под курсором. ПКМ — заряд и короткий луч.
// Подсветка повторяет малахитовый цвет рукава. До завершения заряда луч не наносит урона. Команду выстрела отправляет только владелец.
public sealed class SleeveCast : HeldSpirit
{
    private const int Charging = 2, Firing = 3;
    public override string Texture => "gegwdwdw/Content/Items/Weapons/EchoSleeve";
    protected override int Weapon => ModContent.ItemType<EchoSleeve>();
    internal float ArmAngle { get; private set; }
    internal int Pose { get; private set; }
    internal Vector2 Hand { get; private set; }

    private Vector2 focus, impact, lastSent;
    private float charge;
    private float beamLength;
    private bool playedRelease;
    private bool BeamActive => Move == Firing && Age >= 1 && Age <= BeamTicks;
    private int GripSide => (Move == 0 ? 1 : -1) * Side;

    public override void SetDefaults()
    {
        base.SetDefaults();
        Projectile.localNPCHitCooldown = PulseInterval;
        Projectile.netImportant = true;
    }

    protected override void UpdatePose(Player p)
    {
        if (Move < Charging)
        {
            Grip(p);
            return;
        }
        // Продлеваем только правую атаку. При смене оружия или оглушении HeldSpirit её завершит.
        p.itemTime = p.itemAnimation = 2;
        if (Move == Charging && IsOwner)
        {
            // Отслеживаем удержание, включая назначенную в игре кнопку взаимодействия.
            if (p.mouseInterface || !(PlayerInput.Triggers.Current.MouseRight || Main.mouseRight))
            {
                Sparks(Age == 1 ? Origin : Hand, 4, 1.4f);
                Projectile.Kill();
                return;
            }
            Vector2 aim = (Main.MouseWorld - Origin).SafeNormalize(Aim);
            Projectile.velocity = aim;
            p.ChangeDir(Side);
            if (Age % 4 == 0 && Vector2.DistanceSquared(aim, lastSent) > .0004f)
            {
                Projectile.netUpdate = true;
                lastSent = aim;
            }
            // На полном заряде ладонь сама раскрывается. Направление после этого фиксировано.
            if (Age >= ChargeTicks)
            {
                Projectile.ai[0] = Firing;
                Projectile.ai[2] = 1f;
                Projectile.netUpdate = true;
            }
        }

        if (Move == Charging) Gather(p);
        else if (Move == Firing && Age <= BeamTicks + Recovery) Fire(p);
        else Projectile.Kill();
    }

    // На первом тике запоминаем место нажатия. Пока ладони сходятся, движение
    // прицела или самого игрока уже не сдвигает хватку с выбранной цели.
    private void Grip(Player p)
    {
        if (Age > Duration)
        {
            Projectile.Kill();
            return;
        }
        Projectile.timeLeft = Duration - Age + 1;
        if (Age == 1 && IsOwner)
        {
            Vector2 delta = Main.MouseWorld - Origin;
            Vector2 axis = delta.SafeNormalize(Aim);
            Projectile.velocity = axis;
            p.ChangeDir(Side);
            Projectile.netUpdate = true;

            float distance = Math.Min(GripReach, delta.Length());
            float free = SpiritContact.Clear(Origin, axis, distance);
            Vector2 center = Origin + axis * (free < distance ? Math.Max(0f, free - 1f) : distance);
            Projectile.NewProjectile(Projectile.GetSource_FromThis(), center, Vector2.Zero,
                ModContent.ProjectileType<WraithRake>(), Projectile.damage,
                Projectile.knockBack, Projectile.owner, GripSide, Origin.X, Origin.Y);
        }

        // Указательный жест, сжатие пальцев в момент захвата, затем возврат к покою.
        float t = Age / (float)Duration;
        float curl = Ease(2f, 7f, Age);
        ArmAngle = Aim.ToRotation() + GripSide * p.gravDir * (.15f - .32f * curl);
        ArmAngle += MathHelper.WrapAngle(SleeveLayer.RestAngle(p) - ArmAngle) * Ease(.58f, 1f, t);
        Pose = Age < 3 ? 5 : Age < 5 ? 1 : Age < 7 ? 2 : t < .58f ? 3 : t < .74f ? 2 : 0;
        Hand = PutHand(p, ArmAngle);
        focus = Hand + ArmAngle.ToRotationVector2() * 14f;
        if (!Main.dedServ) Lighting.AddLight(focus, .045f, .14f, .09f);
    }

    private void Gather(Player p)
    {
        charge = Math.Min(1f, Age / (float)ChargeTicks);
        // Кисть сжимается, будто удерживает духа, затем выбрасывается вперёд.
        ArmAngle = Aim.ToRotation() + Side * p.gravDir * (.35f - .70f * Ease(.1f, 1f, charge));
        Hand = PutHand(p, ArmAngle);
        Pose = charge < .22f ? 1 : charge < .72f ? 2 : 3;
        focus = Hand + ArmAngle.ToRotationVector2() * 12f;
        if (Main.dedServ) return;
        Lighting.AddLight(focus, new Vector3(.07f, .21f, .13f) * (.15f + charge));
        // Между первым тиком и выстрелом проходит 50/60 с. Запись звучит один раз
        // и затихает к раскрытию ладони. Высота тона постоянна, чтобы не менять длину.
        if (Age == 1) SoundEngine.PlaySound(SleeveSounds.Charge, focus, UpdateChargeSound);
    }

    private bool UpdateChargeSound(ActiveSound sound)
    {
        // Пока игрок целится, источник звука движется вместе с кистью.
        // После смены оружия тот же слот снаряда уже может быть занят другой атакой.
        if (Projectile.active && Projectile.ModProjectile == this && Move == Charging)
        {
            sound.Position = focus;
            return true;
        }

        // При раннем отпускании ПКМ за несколько кадров гасим звук заряда без щелчка.
        sound.Volume *= .4f;
        return sound.Volume > .02f;
    }

    private void Fire(Player p)
    {
        // Отдача поднимает запястье, а не изменяет направление луча.
        float recoil = MathF.Sin(MathHelper.Pi * Math.Min(Age / 10f, 1f));
        float recover = Ease(BeamTicks, BeamTicks + Recovery, Age);
        ArmAngle = Aim.ToRotation() - Side * p.gravDir * recoil * .17f;
        ArmAngle += MathHelper.WrapAngle(SleeveLayer.RestAngle(p) - ArmAngle) * recover;
        Hand = PutHand(p, ArmAngle);
        Pose = BeamActive ? 4 : recover < .55f ? 1 : 0;
        if (!BeamActive) return;
        TraceBeam();
        if (Main.dedServ) return;
        // На другом клиенте луч может впервые появиться уже после первого тика.
        // Звук выпускаем один раз за луч, независимо от числа импульсов урона.
        if (!playedRelease)
        {
            playedRelease = true;
            SoundEngine.PlaySound(SleeveSounds.Release, focus);
        }
        if ((Age - 1) % PulseInterval == 0) Sparks(impact, 5, 2.9f);
        Lighting.AddLight(focus, .08f, .26f, .17f);
        Lighting.AddLight(impact, .10f, .29f, .19f);
    }

    // Проводим луч от ладони, включая её смещение при отдаче. Сначала проверяем
    // короткий участок до пальцев, чтобы в упор луч не перескочил за цель или стену.
    private void TraceBeam()
    {
        Vector2 palm = Hand + ArmAngle.ToRotationVector2() * 14f;
        Vector2 delta = palm - Origin;
        float reach = delta.Length();
        Vector2 axis = delta.SafeNormalize(Aim);
        float free = FirstContact(Origin, axis, reach);
        focus = Origin + axis * free;
        beamLength = free < reach ? 0f : FirstContact(focus, Aim, BeamReach - reach);
        impact = focus + Aim * beamLength;
    }

    // Поиск ближайшего касания с учётом ширины. Манекены тоже участвуют.
    // Возвращаем именно расстояние до края цели, а не до её центра.
    private float FirstContact(Vector2 start, Vector2 axis, float limit)
    {
        float length = SpiritContact.Clear(start, axis, limit, BeamWidth * .5f);
        foreach (NPC n in Main.ActiveNPCs)
        {
            if (n.friendly || n.dontTakeDamage || n.life <= 0 ||
                (n.type != NPCID.TargetDummy && !n.CanBeChasedBy(Projectile))) continue;
            float hit = SpiritContact.Entry(n.Hitbox, start, axis, length, BeamWidth * .5f);
            length = Math.Min(hit, length);
        }
        return length;
    }

    // Один снаряд для потока и всплеска. Главная цель не получает два попадания
    // за один импульс. Линия и её конечная точка совпадают с рисунком SleeveLight.
    public override bool? CanDamage() => BeamActive ? null : false;

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (!BeamActive) return false;
        float entry = SpiritContact.Entry(targetHitbox, focus, Aim, beamLength, BeamWidth * .5f);
        if (!float.IsPositiveInfinity(entry)) return true;
        Vector2 closest = targetHitbox.ClosestPointInRect(impact);
        return Vector2.DistanceSquared(closest, impact) <= BurstRadius * BurstRadius
            && SpiritContact.Visible(impact, closest);
    }

    // Рука игрока отрисовывается один раз в SleeveLayer. Рядом с целью рисует WraithRake.
    public override bool PreDraw(ref Color lightColor)
    {
        if (Move == Charging) SleeveLight.Gather(focus, ArmAngle, charge, Age);
        else if (BeamActive) SleeveLight.Beam(focus, impact, Aim, Age);
        return false;
    }
}

// Звуки «Призрачной раны» лежат рядом в папке Sounds.
// В путях tModLoader расширение .wav указывать не нужно.
internal static class SleeveSounds
{
    private const string Root = "gegwdwdw/Content/Items/Weapons/Sounds/";

    // ЛКМ. Три разных взмаха идут по кругу, чтобы при зажатой кнопке
    // один и тот же звук не повторялся дважды подряд.
    private static readonly SoundStyle[] Grips =
    {
        Grip("SleeveGrip"), Grip("SleeveGrip2"), Grip("SleeveGrip3")
    };
    private static int nextGrip;

    internal static SoundStyle NextGrip()
    {
        SoundStyle sound = Grips[nextGrip];
        nextGrip = (nextGrip + 1) % Grips.Length;
        return sound;
    }

    private static SoundStyle Grip(string file) => new(Root + file)
    {
        Volume = .37f,
        PitchVariance = .03f, // Небольшой разброс тона сохраняет момент удара.
        // Общий предел для всех вариантов. При интервале в 10 тиков
        // одновременно могут звучать основной удар и два затухающих отголоска.
        Identifier = Root + "SleeveGrip",
        MaxInstances = 3,
        SoundLimitBehavior = SoundLimitBehavior.IgnoreNew
    };

    // ПКМ. Тихое нарастание при удержании, затем более громкий выход луча.
    // У каждого этапа свой предел наложения, чтобы заряд не заглушал выстрел.
    internal static readonly SoundStyle Charge = new(Root + "SleeveCharge")
    {
        Volume = .225f,
        MaxInstances = 2,
        SoundLimitBehavior = SoundLimitBehavior.IgnoreNew
    };

    internal static readonly SoundStyle Release = new(Root + "SleeveRelease")
    {
        Volume = .42f,
        PitchVariance = .02f,
        MaxInstances = 2,
        SoundLimitBehavior = SoundLimitBehavior.IgnoreNew
    };
}
