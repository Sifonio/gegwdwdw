using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;
using static gegwdwdw.RelicBalance;

namespace gegwdwdw;

// Единый декодер всех предоставленных атласов. Игра владеет текстурами, мы храним только ссылки.
// Файлы запрашиваем по мере использования. На выделенном сервере графический код не вызывается.
public sealed class RelicArt : ModSystem
{
    internal const string Root = "gegwdwdw/Relics/Art/";
    private static readonly Dictionary<string, Asset<Texture2D>> cache = new();
    // Эти текстуры сохраняют собственную прозрачность при переходе в режим Духа.
    private static readonly HashSet<Texture2D> equipment = new();
    // Отмеченные текстуры сохраняют собственную прозрачность при затухании тела в Режиме Духа.
    internal static bool IsGear(Texture2D tex) => tex != null && equipment.Contains(tex);
    private static readonly string[] folders = BuildPaths();
    // Индексы совпадают с Relic. Неиспользуемые номера не передаются в загрузчик текстур.
    private static string[] BuildPaths()
    {
        var result = new string[Slots];
        for (int i = 1; i < result.Length; i++) result[i] = $"{Root}{i:00}_{(Relic)i}";
        return result;
    }
    // Возвращаем общий префикс путей к значкам, экипировке и эффектам предмета.
    internal static string Folder(Relic id) => folders[(int)id];
    // Не вызываем Dispose у ресурсов tModLoader, только отпускаем собственные ссылки.
    public override void Unload()
    {
        cache.Clear();
        RelicPlayer.ClearEyeCache();
        equipment.Clear();
    }

    // У некоторых поз есть только задний или передний слой. Отсутствие второго запоминаем один раз.
    internal static Texture2D Get(string path)
    {
        if (Main.dedServ) return null;
        if (!cache.TryGetValue(path, out var asset))
        {
            asset = ModContent.HasAsset(path) ? ModContent.Request<Texture2D>(path, AssetRequestMode.AsyncLoad) : null;
            cache[path] = asset;
        }
        return asset != null && asset.IsLoaded ? asset.Value : null;
    }

    // Кадры идут слева направо, затем сверху вниз. Число столбцов разное даже у поз одних крыльев.
    internal static Rectangle Frame(Texture2D tex, int w, int h, int index)
    {
        int cols = tex.Width / w;
        int n = Math.Max(0, index) % (cols * (tex.Height / h));
        return new Rectangle(n % cols * w, n / cols * h, w, h);
    }

    // Если есть список DrawData, движок применяет краситель и все трансформации игрока сам.
    // Мировые эффекты снарядов уже рисуются в SpriteBatch и не требуют изменения его состояния.
    internal static void Pair(List<DrawData> queue, string path, int w, int h, int frame, Vector2 center,
        SpriteEffects flip, int dye, float alpha = 1, float rotation = 0, float scale = 1, Color? lighting = null,
        Vector2? pin = null, Vector2? stretch = null)
    {
        if (alpha <= 0) return;
        Texture2D body = Get(path), glow = Get(path + "_Glow");
        if (body == null) return;
        Rectangle source = Frame(body, w, h, frame);
        // pin — точка крепления в исходном кадре (вправо, обычная гравитация).
        // При отражении спрайта отражаем и крепление. Без pin остаётся прежний центр.
        // stretch сжимает ткань по осям до поворота, одинаково для основы и подсветки.
        Vector2 origin = pin ?? new Vector2(w / 2f, h / 2f);
        if (pin.HasValue)
        {
            if ((flip & SpriteEffects.FlipHorizontally) != 0) origin.X = w - origin.X;
            if ((flip & SpriteEffects.FlipVertically) != 0) origin.Y = h - origin.Y;
        }
        Vector2 size = (stretch ?? Vector2.One) * scale;
        center = center.Floor();
        // Цвет базового слоя и яркость свечения раздельные. Нулевая альфа маски даёт мягкое сложение RGB.
        for (int i = 0; i < 2; i++)
        {
            Texture2D texture = i == 0 ? body : glow;
            if (texture == null) continue;
            Color tint = i == 0 ? (lighting ?? Color.White) * alpha : new Color(200, 200, 200, 0) * (.63f * alpha);
            if (queue == null)
                Main.spriteBatch.Draw(texture, center, source, tint, rotation, origin, size, flip, 0);
            else
            {
                equipment.Add(texture);
                queue.Add(new DrawData(texture, center, source, tint, rotation, origin, size, flip, 0) { shader = dye });
            }
        }
    }

    // Мелкие летящие объекты читаются из Parts, крупные постановочные сцены из VFX.
    internal static void DrawAttack(Attack kind, Vector2 point, Vector2 speed, int age, int life, RelicPlayer owner)
    {
        Vector2 center = point - Main.screenPosition;
        if (center.X < -160 || center.Y < -160 || center.X > Main.screenWidth + 160 || center.Y > Main.screenHeight + 160) return;
        if (kind is Attack.Wisp or Attack.Shard)
        {
            var (id, part) = kind switch
            {
                Attack.Wisp => (Relic.HollowHeart, "Wisp"),
                _ => (Relic.GlassOculus, "Shard")
            };
            float angle = speed.ToRotation() - (kind == Attack.Shard ? MathHelper.PiOver2 : 0f);
            Pair(null, Folder(id) + "/Parts/" + part, 64, 64, age / 2, center, SpriteEffects.None, 0,
                1, angle, kind == Attack.Shard ? .6f : .8f);
            return;
        }

        // Один росчерк на одно срабатывание. Никаких плашек и текста поверх меток.
        if (kind == Attack.Crossout)
        {
            Pair(null, Root + "13_Shared/Crossout", 112, 80, Math.Clamp(age-1,0,47),
                center, SpriteEffects.None, 0);
            return;
        }

        // Для линзы фаза разлёта начинается только в момент Split, у суда — в момент первого разреза.
        var (item, effect, frames) = kind switch
        {
            Attack.Lens => (Relic.GlassOculus, "Refraction", 30),
            Attack.Verdict => (Relic.AbsentCrown, "SevenWitnesses", 36),
            _ => (Relic.ProcessionWings, "CathedralFall", 36)
        };
        int frame = (age - 1) * frames / life;
        if (kind == Attack.Lens)
            frame = age < LensWait ? age * 21 / LensWait : 21 + (age - LensWait) * 9 / (life - LensWait + 1);
        if (kind == Attack.Verdict)
            frame = age < VerdictWait ? age * 11 / VerdictWait : 11 + (age - VerdictWait) * 25 / (life - VerdictWait + 1);
        SpriteEffects flip = SpriteEffects.None;
        if (kind == Attack.Cathedral)
        {
            center.Y -= 20 * owner.Player.gravDir;
            if (owner.Player.gravDir < 0) flip = SpriteEffects.FlipVertically;
        }
        string path = Folder(item) + "/VFX/" + effect;
        Pair(null, path + "_Back", 208, 176, frame, center, flip, 0, .78f);
        Pair(null, path + "_Front", 208, 176, frame, center, flip, 0);
    }
}

// Раздельные слои дают крыльям оставаться за телом, а маске и глазу — над шлемом.
// Вставляемся рядом с фиксированными слоями. HeldItem меняет положение в зависимости от позы.
public sealed class RelicBackLayer : PlayerDrawLayer
{
    // Размещаем заднюю графику между хвостом и штатным слоем крыльев.
    public override Position GetDefaultPosition() => new Between(PlayerDrawLayers.Tails, PlayerDrawLayers.Wings);
    // Передаём false, чтобы рисовать только детали позади тела.
    protected override void Draw(ref PlayerDrawSet d) => d.drawPlayer.GetModPlayer<RelicPlayer>().DrawGear(ref d, false);
}

// Передний слой отвечает за маску, подвески и светящиеся детали над персонажем.
public sealed class RelicFrontLayer : PlayerDrawLayer
{
    // После руки маска остаётся видимой при взмахах и использовании предметов.
    public override Position GetDefaultPosition() => new Between(PlayerDrawLayers.ArmOverItem, PlayerDrawLayers.HandOnAcc);
    // Передаём true для второго прохода после отрисовки тела.
    protected override void Draw(ref PlayerDrawSet d) => d.drawPlayer.GetModPlayer<RelicPlayer>().DrawGear(ref d, true);
}
