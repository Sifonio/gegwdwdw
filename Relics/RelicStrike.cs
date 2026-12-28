using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using static gegwdwdw.RelicBalance;

namespace gegwdwdw;

// Эти числа передаются в ai[0] снаряда. Линза создаёт до трёх самостоятельных осколков.
internal enum Attack { Wisp, Bell, Needle, Lens, Shard, Crossout, Verdict, Cathedral }

// Формирование дополнительных атак от имени владельца экипировки.
public sealed partial class RelicPlayer
{
    // Одна точка появления атак. В сети попадания своего оружия рассчитывает только его владелец.
    private void Launch(Attack kind, Vector2 center, int damage, NPC target, int pieces = 0)
    {
        if (!Owner) return;
        Vector2 v = Vector2.Zero;
        if (kind == Attack.Wisp)
            v = (target.Center - center).SafeNormalize(Vector2.UnitX) * 7f - Vector2.UnitY * Player.gravDir * 4f;
        if (kind == Attack.Needle) v = (target.Center - center).SafeNormalize(Vector2.UnitX) * 13f;
        // Вторая сетевая ячейка хранит и номер цели, и число осколков линзы.
        // Размер залпа больше не вытесняет номер NPC. ai[2] остаётся возрастом снаряда.
        int slot = target?.whoAmI ?? -1;
        if (kind == Attack.Lens) slot += pieces * Main.maxNPCs;
        int index = Projectile.NewProjectile(Player.GetSource_Misc("MarshRelic"), center, v,
            ModContent.ProjectileType<RelicStrike>(), damage, 0, Player.whoAmI, (int)kind, slot);
        // Поколение NPC нужно только клиенту, который наносит урон. На других машинах номера локальные.
        if (index < Main.maxProjectiles && target != null && Main.projectile[index].ModProjectile is RelicStrike strike)
        {
            strike.TargetGeneration = RelicTarget.Serial(target);
            if (kind == Attack.Verdict)
                State.Book[target.whoAmI].Verdict = strike;
        }
    }
}

// Дополнительная атака не считается оружием в RelicPlayer. Защиту, пробивание и попадание обрабатывает Terraria.
public sealed class RelicStrike : ModProjectile
{
    internal int TargetGeneration;
    private byte[] volley;
    // Тип дополнительной атаки передаётся числом в первом поле AI.
    private Attack Kind => (Attack)(int)Projectile.ai[0];
    // Индекс цели в Main.npc. Сравнение поколения выполняется отдельно в Target.
    private int Slot => (int)Projectile.ai[1] % Main.maxNPCs;
    // Возраст в тиках. По нему выбираются текущий кадр и момент срабатывания.
    private int Age => (int)Projectile.ai[2];
    // Возвращаем только того противника, которому предназначался удар.
    private NPC Target => (uint)Slot < Main.maxNPCs && Main.npc[Slot].active &&
        (TargetGeneration == 0 || RelicTarget.Serial(Main.npc[Slot]) == TargetGeneration) ? Main.npc[Slot] : null;
    // Метка читает возраст того же снаряда, который наносит семь ударов.
    // Ссылка недействительна при повторном использовании слота снаряда или NPC.
    internal int SeriesAge(NPC npc, int owner)
    {
        if (!Projectile.active || Projectile.ModProjectile != this || Projectile.owner != owner
            || Kind != Attack.Verdict || Target != npc) return 0;
        return Math.Clamp(Age,1,LastSlash+8);
    }

    // Путь внутри архива мода без расширения PNG. Имя должно совпадать с ресурсом.
    public override string Texture => RelicArt.Folder(Relic.HollowHeart) + "/Icon";

    // Локальная неуязвимость не блокирует обычные удары оружия. -1 даёт одно попадание по каждому NPC.
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 10;
        Projectile.friendly = true;
        Projectile.DamageType = Spirit.Instance;
        Projectile.penetrate = -1;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
        Projectile.aiStyle = -1;
        Projectile.timeLeft = 120;
    }

    // Длительность показа независима от тика нанесения урона. Время суда включает последний разрез.
    private int Lifetime => Kind switch
    {
        Attack.Wisp => 80, Attack.Needle => 90, Attack.Bell => 39, Attack.Lens => 42,
        Attack.Shard => 22, Attack.Crossout => 48, Attack.Verdict => LastSlash + 8, _ => 48
    };

    // Сгусток преследует противника. Колокол и линза остаются у цели до срабатывания.
    public override void AI()
    {
        Projectile.ai[2]++;
        if (Age > Lifetime || (uint)Projectile.owner >= Main.maxPlayers || !Main.player[Projectile.owner].active)
        {
            Projectile.Kill();
            return;
        }
        // Если цель исчезла, не оставляем удар или росчерк поверх нового NPC.
        if (Kind is Attack.Crossout or Attack.Verdict && Target == null)
        {
            Projectile.Kill();
            return;
        }
        Projectile.tileCollide = Kind == Attack.Wisp;
        if (Kind == Attack.Verdict) Projectile.localNPCHitCooldown = SlashInterval;
        if (Kind == Attack.Wisp || Kind == Attack.Needle)
        {
            // Начальный изгиб создаёт скорость при выстреле. Коррекция на каждом тике приводит огонёк к цели.
            if (Target is NPC npc)
            {
                Vector2 dir = (npc.Center - Projectile.Center).SafeNormalize(Vector2.UnitX);
                Projectile.velocity = Vector2.Lerp(Projectile.velocity, dir * (Kind == Attack.Wisp ? 10f : 14f), .22f);
            }
            if (!Main.dedServ && Age % 3 == 0)
                Dust.NewDustPerfect(Projectile.Center, DustID.TintableDustLighted,
                    -Projectile.velocity * .08f, 90, Color.Aquamarine, .68f).noGravity = true;
        }
        // Фиксируем центр волны и точку раскола только после подготовки.
        // Иначе бегущий противник успевал покинуть зону, даже когда эффект был виден.
        bool follows = Kind is Attack.Crossout or Attack.Verdict ||
            Kind == Attack.Lens && Age <= LensWait || Kind == Attack.Bell && Age <= 12;
        if (follows && Target is NPC moving) Projectile.Center = moving.Center;
        // Каждый осколок корректирует курс до встречи. Ограничение скорости исключает
        // скачок через карту, если противник мгновенно переместился.
        if (Kind == Attack.Shard && Age <= 8 && Target is NPC aimed)
        {
            Vector2 course = (aimed.Center - Projectile.Center) / (9 - Age);
            Projectile.velocity = course.LengthSquared() <= 24 * 24 ? course : course.SafeNormalize(Vector2.Zero) * 24;
        }
        if (Kind == Attack.Lens && Age == LensWait && Projectile.owner == Main.myPlayer) Split();
        if (Main.dedServ) return;
        // Короткое послезвучие синхронизировано с ударом языка по стенке колокола.
        if ((Kind == Attack.Bell && Age == 12) || (Kind == Attack.Cathedral && Age == 22))
            SoundEngine.PlaySound(new SoundStyle("gegwdwdw/Relics/Sounds/Requiem") { Pitch = Kind == Attack.Bell ? 0f : -.25f, Volume = .72f, MaxInstances = 3 }, Projectile.Center);
        if (Kind == Attack.Lens && Age == LensWait)
            SoundEngine.PlaySound(SoundID.Shatter with { Volume = .48f }, Projectile.Center);
    }

    // Общий счётчик живёт столько же, сколько все дочерние снаряды этого залпа.
    // Векторы рассчитаны на встречу через восемь тиков даже после ухода исходной цели.
    private void Split()
    {
        byte[] counts = new byte[Main.maxNPCs];
        int shards = Math.Clamp((int)Projectile.ai[1] / Main.maxNPCs, 1, ShardCap);
        for (int i = 0; i < shards; i++)
        {
            Vector2 offset = new((i - (shards - 1) * .5f) * 17f, -66f + Math.Abs(i - (shards - 1) * .5f) * 5);
            int k = Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center + offset, -offset / 8,
                Type, Projectile.damage, 0, Projectile.owner, (int)Attack.Shard, Slot);
            if (k < Main.maxProjectiles && Main.projectile[k].ModProjectile is RelicStrike shard)
            {
                shard.TargetGeneration = TargetGeneration;
                shard.volley = counts;
            }
        }
    }

    // Линза полностью декоративна. Радиальные волны активны по одному тику, суд ровно семь раз.
    public override bool? CanDamage() => Kind switch
    {
        Attack.Lens => false,
        Attack.Bell => Age == 12 ? null : false,
        Attack.Cathedral => Age == 22 ? null : false,
        Attack.Crossout => Age == 18 ? null : false,
        Attack.Verdict => SlashAt(Age) ? null : false,
        _ => null
    };

    // Прямоугольник цели может пересекать границу круга, даже когда его центр снаружи.
    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (Kind is not (Attack.Bell or Attack.Cathedral)) return null;
        int radius = Kind == Attack.Bell ? BellRadius : DiveRadius;
        return Vector2.DistanceSquared(Projectile.Center, targetHitbox.ClosestPointInRect(Projectile.Center)) <= radius * radius;
    }

    // Сохраняем привязку к исходной цели и отдельный лимит попаданий одного залпа линзы.
    public override bool? CanHitNPC(NPC target)
    {
        if (Kind is Attack.Verdict or Attack.Crossout && target != Target) return false;
        if (Kind == Attack.Shard && volley != null && volley[target.whoAmI] >= ShardCap) return false;
        return null;
    }

    // Процентная атака не может повторно критовать. Броня и сопротивления NPC остаются в силе.
    public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
    {
        // У мелких ударов частичное пробивание, чтобы броня не сводила каждый осколок к единице.
        modifiers.DefenseEffectiveness *= .35f;
        modifiers.DisableCrit();
        modifiers.DamageVariationScale *= 0;
    }

    // Считаем только подтверждённое попадание. Огонёк, игла и кристалл одноразовые.
    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (Kind == Attack.Shard && volley != null) volley[target.whoAmI]++;
        if (Kind is Attack.Wisp or Attack.Needle or Attack.Shard) Projectile.Kill();
    }

    // Локальные искры не передаются по сети. За один осколок создаётся всего три частицы.
    public override void OnKill(int timeLeft)
    {
        if (Main.dedServ || Kind != Attack.Shard) return;
        for (int i = 0; i < 3; i++)
            Dust.NewDustPerfect(Projectile.Center, DustID.TintableDustLighted,
                Main.rand.NextVector2Circular(2, 2), 60, i == 1 ? Color.Violet : Color.SkyBlue, .85f).noGravity = true;
    }

    // Положение, возраст и тип атаки уже синхронизированы штатным пакетом Projectile.
    public override bool PreDraw(ref Color lightColor)
    {
        if ((uint)Projectile.owner >= Main.maxPlayers) return false;
        var owner = Main.player[Projectile.owner].GetModPlayer<RelicPlayer>();
        // Во время отрисовки NPC мог уже сделать следующий шаг. Центры нимба и метки
        // берём из одной позиции даже у быстро перемещающихся целей.
        Vector2 point = Projectile.Center;
        if (Kind is Attack.Verdict or Attack.Crossout)
        {
            if (Target is not NPC target) return false;
            point = target.Center;
        }
        RelicArt.DrawAttack(Kind, point, Projectile.velocity, Age, Lifetime, owner);
        return false;
    }
}
