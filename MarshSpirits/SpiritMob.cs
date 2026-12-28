using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.GameContent.Bestiary;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.Audio;
using gegwdwdw.Content.Biomes;

namespace gegwdwdw.MarshSpirits;

// С ЧЕГО НАЧАТЬ. Этот класс объединяет шесть враждебных духов.
// Для правки одного вида открой его Think в Verge.cs, Hunters.cs или Night.cs.
// Для настройки Стеклокрыла сначала открой GlasswingBalance.cs.
// Путь одного тика — AI выбирает игрока, Think обновляет врага, Change переключает фазу.
// FindFrame выбирает кадр, PreDraw рисует его и вызывает Cues для подсказок.

// Общие фазы. Время в тиках, движение в пикселях. 60 тиков = 1 с, 16 пикселей = 1 тайл.
public abstract class SpiritMob : ModNPC
{
    // Seek — поиск позиции, Wind — подготовка, Strike — удар, Rest — передышка.
    // Stun — прерванная атака, Special — перекат или прыжок, Retreat — уход из боя.
    // В NPC.ai[0] хранится номер фазы, а в NPC.ai[1] время с момента перехода.
    internal const int Seek = 0, Wind = 1, Strike = 2, Rest = 3, Stun = 4, Special = 5, Retreat = 9;
    internal int State => (int)NPC.ai[0];
    internal int Age => (int)NPC.ai[1];
    // A и B хранят параметры текущей фазы. Они уходят клиентам вместе с NPC.ai.
    protected ref float A => ref NPC.ai[2];
    protected ref float B => ref NPC.ai[3];
    // Side = 1 при взгляде вправо и -1 при взгляде влево. Так зеркалим точки на спрайте.
    protected int Side => NPC.direction < 0 ? -1 : 1;
    // Host истинен в одиночной игре и на сервере. Только там создаём новые снаряды.
    protected static bool Host => MarshWorld.Host;
    // Количество кадров по вертикали. Высота PNG должна делиться на это число без остатка.
    protected abstract int Frames
    {
        get;
    }
    // Номер кадра в вертикальной ленте PNG, отсчёт с нуля.
    protected abstract int Pose
    {
        get;
    }
    // Сюда наследник получает уже выбранную цель. Для общей логики используй AI ниже.
    protected abstract void Think(Player p);
    // В долгих стойках продолжают двигаться крылья, ткань и верёвка.
    protected int IdleTick => (int)(NPC.localAI[0] % 3600);
    // Эффекты рисуются поверх спрайта. Вычитай screen из мировых координат только один раз.
    protected virtual void Cues(SpriteBatch b, Vector2 screen)
    {
    }
    // Например, для класса Glasswing загрузится MarshSpirits/Art/Glasswing.png.
    public override string Texture => $"{Mod.Name}/MarshSpirits/Art/{Name}";
    public override void SetStaticDefaults() => Main.npcFrameCount[Type] = Frames;
    // Ширина и высота хитбокса, здоровье, защита, базовый урон, отбрасывание и полёт.
    protected void Stats(int w, int h, int life, int defense, int damage, float knock, bool flies)
    {
        NPC.width = w;
        NPC.height = h;
        NPC.lifeMax = life;
        NPC.defense = defense;
        NPC.damage = damage;
        NPC.knockBackResist = knock;
        NPC.aiStyle = -1;
        // Вертикальную скорость задаём в Think. Наземные враги отдельно вызывают Gravity.
        // Флаг flies разрешает проход сквозь тайлы движка. Препятствия проверяет Drift.
        NPC.noGravity = true;
        NPC.noTileCollide = flies;
        NPC.value = 0;
        NPC.lavaImmune = false;
        NPC.HitSound = SoundID.NPCHit5;
        NPC.DeathSound = SoundID.NPCDeath6;
        SpawnModBiomes = new[] { ModContent.GetInstance<AshenBiome>().Type };
    }
    // Разрешаем стандартный вызов таблиц добычи. В Hunters.cs у Плакальщика
    // остаётся отдельный бросок Осколка Тени. Монеты отключены через NPC.value.
    public override void ModifyNPCLoot(NPCLoot npcLoot) => MarshLoot.Register(this, npcLoot);
    public override float SpawnChance(NPCSpawnInfo spawnInfo) => Shore.Spawn(this, spawnInfo);
    public override void SetBestiary(BestiaryDatabase db, BestiaryEntry entry) =>
        entry.Info.Add(new FlavorTextBestiaryInfoElement($"Mods.{Mod.Name}.MarshLore.{Name}"));

    // При переходе время фазы сбрасывается. Change(Rest) также обнуляет A и B.
    // Если точка нужна и в следующей фазе, передай её явно, например Change(Rest, A, B).
    internal void Change(int state, float a = 0, float b = 0)
    {
        NPC.ai[0] = state;
        NPC.ai[1] = 0;
        A = a;
        B = b;
        if (Host)
            NPC.netUpdate = true;
    }
    protected void Face(float dx)
    {
        if (Math.Abs(dx) > 1)
            NPC.direction = dx > 0 ? 1 : -1;
    }
    // Плавный полёт к goal. speed ограничивает скорость, а response задаёт,
    // какую долю разницы между текущей и желаемой скоростью берём за тик.
    protected void Drift(Vector2 goal, float speed, float response = .1f)
    {
        Vector2 delta = goal - NPC.Center;
        Vector2 desired = delta.SafeNormalize(Vector2.Zero) * Math.Min(speed, delta.Length() * .16f);
        Vector2 next = Vector2.Lerp(NPC.velocity, desired, response);
        // Проверяем путь отдельно по осям. При препятствии ищем проход выше или ниже.
        if (!Shore.Free(NPC.Center + next, NPC.width, NPC.height))
        {
            next = Collision.TileCollision(NPC.position, next, NPC.width, NPC.height, true, true);
            if (Math.Abs(next.X) < .05f && Math.Abs(delta.X) > 10)
            {
                float vertical = (Age / 65) % 2 == 0 ? -speed : speed;
                if (Shore.Free(NPC.Center + new Vector2(0, vertical), NPC.width, NPC.height))
                    next.Y = vertical;
            }
        }
        NPC.velocity = next;
    }
    // Проверяем пол под ногами даже у стоящего врага, когда collideY ещё не выставлен.
    protected bool Ground => NPC.velocity.Y >= 0 && (NPC.collideY ||
        Collision.SolidCollision(NPC.Bottom - new Vector2(NPC.width / 2, 0), NPC.width, 2));
    protected void Gravity(float g = .36f) => NPC.velocity.Y = Math.Min(10, NPC.velocity.Y + g);
    protected bool Sight(Player p) => Shore.Clear(NPC.Center, p.Center);
    protected void Cue(Terraria.Audio.SoundStyle sound)
    {
        if (!Main.dedServ)
            SoundEngine.PlaySound(sound, NPC.Center);
    }
    // Локальные частицы при попадании или посадке. Они не имеют хитбокса.
    protected void DustBurst(Vector2 center, int amount, Color color)
    {
        if (Main.dedServ)
            return;
        for (int i = 0; i < amount; i++)
        {
            Vector2 v = (i * MathHelper.TwoPi / amount).ToRotationVector2() * 2.2f;
            Dust.NewDustPerfect(center, DustID.TintableDustLighted, v, 80, color, 1.15f).noGravity = true;
        }
    }

    // Не меняем цель во время замаха, прыжка, падения или восстановления.
    public sealed override void AI()
    {
        // Локальный таймер нужен для анимации. Сетевой таймер фазы хранится в NPC.ai[1].
        NPC.localAI[0] = (NPC.localAI[0] + 1) % 3600;
        NPC.ai[1]++;
        if (Host && State == Seek && (!NPC.HasValidTarget || Age % 20 == 1))
            NPC.TargetClosest(false);
        if (!NPC.HasValidTarget && State == Seek)
        {
            NPC.velocity *= .92f;
            NPC.EncourageDespawn(30);
            return;
        }
        if (NPC.target < 0 || NPC.target >= Main.maxPlayers)
        {
            if (Host)
            {
                NPC.TargetClosest(false);
                if (!NPC.HasValidTarget)
                    NPC.EncourageDespawn(30);
            }
            return;
        }
        if (Host && !NPC.HasValidTarget && this is NameStealer && State == Wind)
            Change(Rest);
        var p = Main.player[NPC.target];
        if (Host && State == Seek && Age % 30 == 1 && this is Glasswing or NameStealer)
        {
            // В секторе помещаются до двух молей или один Собиратель. Лимиты считаются по видам.
            int cap = this is Glasswing ? 2 : 1;
            // После сближения двух групп лишний охотник отступает и исчезает вне боя.
            if (!Shore.Space(Type, NPC.Center, cap, NPC.whoAmI) ||
                (NPC.DistanceSQ(p.Center) < Shore.Radius * Shore.Radius && !Shore.Space(Type, p.Center, cap, NPC.whoAmI)))
                Change(Retreat, NPC.Center.X < p.Center.X ? -1 : 1);
        }
        if (State == Retreat)
        {
            NPC.velocity = new Vector2(A * 5, -3);
            NPC.alpha = Math.Min(255, Age * 5);
            if (Host && Age >= 51)
            {
                MarshWorld.Vanish(NPC);
            }
            return;
        }
        Think(p);
        if (!Main.dedServ && State == Wind)
            Lighting.AddLight(NPC.Center, .16f, .24f, .28f);
    }

    // Штатный контактный урон Terraria. Игра проверит пересечение, броню,
    // кадры неуязвимости и активную фазу. Вызов Player.Hurt из AI не нужен.
    public sealed override bool CanHitPlayer(Player target, ref int cooldownSlot)
    {
        if (State == Stun || State == Retreat)
            return false;
        // Можно безопасно добить Моховика, пока он застрял пятками вверх.
        return this is not Mossling || State != Rest;
    }

    // При пересечении слабого места с телом приоритет у языка или опоры.
    public override bool? CanBeHitByProjectile(Projectile shot) =>
        State == Wind && (this is Ringer or Mourner) && VowMark.Covers(NPC, shot) ? false : null;
    public override bool CanHitNPC(NPC target) => false;
    // Игровое состояние меняет только AI. Отрисовка и бестиарий читают готовый кадр.
    private int FrameNumber => NPC.IsABestiaryIconDummy
        ? (int)(NPC.frameCounter / 6) % 8
        : Math.Clamp(Pose, 0, Frames - 1);

    public sealed override void FindFrame(int frameHeight)
    {
        if (NPC.IsABestiaryIconDummy)
            NPC.frameCounter = (NPC.frameCounter + 1) % 48;
        NPC.frame.Y = FrameNumber * frameHeight;
    }
    public override bool PreDraw(SpriteBatch batch, Vector2 screenPos, Color drawColor)
    {
        // Привязываем кадр к нижней точке NPC. Так ноги остаются на земле при смене позы.
        Texture2D tex = TextureAssets.Npc[Type].Value;
        int fh = tex.Height / Frames;
        Vector2 pos = (NPC.Bottom - screenPos).Floor();
        // У моли узкое тело находится по центру атласа, а не у кончиков крыльев.
        if (this is Glasswing)
            pos.Y += 26;
        Color tint = Color.Lerp(drawColor, Color.White, State == Wind ? .72f : .42f) * NPC.Opacity;
        batch.Draw(tex, pos, new Rectangle(0, FrameNumber * fh, tex.Width, fh), tint, 0f,
            new Vector2(tex.Width / 2, fh), 1f, Side < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0);
        if (!NPC.IsABestiaryIconDummy)
            Cues(batch, screenPos);
        return false;
    }
}
