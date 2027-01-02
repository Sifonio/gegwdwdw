using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using static gegwdwdw.RelicBalance;

namespace gegwdwdw;

// Общие свойства инвентаря. Классы ниже отвечают только за отличия от базы.
// Полный путь к спрайтам формирует RelicArt. Имя класса остаётся стабильным ключом предмета.
public abstract class RelicItem : ModItem
{
    // Ключ общей таблицы RelicBalance и каталога текстур Relics/Art.
    internal abstract Relic Id { get; }
    // Путь внутри архива мода без расширения PNG. Имя должно совпадать с ресурсом.
    public override string Texture => RelicArt.Folder(Id) + "/Item";

    // Инвентарь использует только Item.png. Движок сам выбирает и рисует кадр один раз.
    // Повторная отрисовка Item_Glow в том же слоте засвечивает контур и тени.
    // Item_Glow используется в PostDrawInWorld. Носимые спрайты находятся в 13_Shared и Wear.
    // Лента Item вертикальная. У сердца за 12 × 9 тиков проходят оба удара.
    public override void SetStaticDefaults()
    {
        int frames = Profile.frames;
        Main.RegisterItemAnimation(Type, new DrawAnimationVertical(Id == Relic.HollowHeart ? 9 : 4, frames));
        // Этот флаг включает смену кадров и у лежащего на земле предмета.
        ItemID.Sets.AnimatesAsSoul[Type] = true;
        Item.ResearchUnlockCount = 1;
    }

    // Полный размер одного кадра, число кадров и редкость в стандартной палитре Terraria.
    private (int w, int h, int frames, int rarity) Profile => Id switch
    {
        Relic.BarkSplinter => (24, 24, 8, ItemRarityID.Blue),
        Relic.PulseRoot => (32, 32, 16, ItemRarityID.Green),
        Relic.HollowHeart => (26, 28, 12, ItemRarityID.Orange),
        Relic.GlassPupil => (24, 24, 8, ItemRarityID.Blue),
        Relic.PrismLens => (32, 32, 16, ItemRarityID.Green),
        Relic.GlassOculus => (38, 38, 24, ItemRarityID.Pink),
        Relic.LostPage => (24, 24, 8, ItemRarityID.Blue),
        Relic.SpiritQuill => (24, 24, 8, ItemRarityID.Blue),
        Relic.DeadDiary => (32, 32, 16, ItemRarityID.Orange),
        Relic.ErasedLedger => (42, 38, 24, ItemRarityID.LightPurple),
        Relic.ShadowScrap => (24, 24, 8, ItemRarityID.Blue),
        Relic.LostShroud => (32, 32, 16, ItemRarityID.Orange),
        Relic.MourningVeil => (34, 36, 24, ItemRarityID.LightPurple),
        Relic.RustClapper => (24, 24, 8, ItemRarityID.Blue),
        // Первая ступень — пустой бронзовый корпус, вторая — колокол с ободом и язычком.
        // У них разные длины лент. Item и Item_Glow используют один и тот же кадр.
        Relic.BellShell => (28, 28, 16, ItemRarityID.Blue),
        Relic.StillBell => (32, 32, 8, ItemRarityID.Orange),
        // Размер кадра в пикселях. Подвеска мерцает, по граням щита проходит разряд.
        Relic.WispPendant => (26, 30, 12, ItemRarityID.Blue),
        Relic.WispShield => (38, 46, 24, ItemRarityID.Expert),
        Relic.SilentClapper => (28, 38, 24, ItemRarityID.Pink),
        Relic.AbsentCrown => (50, 48, 36, ItemRarityID.Cyan),
        Relic.TemplePendulum => (46, 48, 32, ItemRarityID.Yellow),
        Relic.ProcessionWings => (54, 48, 32, ItemRarityID.Purple),
        _ => throw new System.InvalidOperationException()
    };

    // Профиль хранит размеры одного кадра, а не всей вертикальной ленты. Стоимость зависит от ранга.
    public override void SetDefaults()
    {
        (Item.width, Item.height, _, Item.rare) = Profile;
        Item.accessory = true;
        Item.hasVanityEffects = true;
        Item.value = Item.sellPrice(silver: Info(Id).Rank switch { 1 or 2 => 5, 3 => 35, 4 => 120, _ => 300 });
    }

    // Обе клавиши Shift раскрывают подробности. В меню персонажа и на сервере локального героя может не быть.
    public override void ModifyTooltips(System.Collections.Generic.List<TooltipLine> tooltips)
    {
        if (Main.gameMenu || Main.dedServ || (uint)Main.myPlayer >= Main.maxPlayers) return;
        bool details = Main.keyState.IsKeyDown(Keys.LeftShift) || Main.keyState.IsKeyDown(Keys.RightShift);
        Main.LocalPlayer.GetModPlayer<RelicPlayer>().Explain(Id, tooltips, details);
    }

    // Скрытый слот участвует в расчёте свойств. Слоты стиля дают только графику.
    public override void UpdateAccessory(Player player, bool hideVisual) =>
        player.GetModPlayer<RelicPlayer>().Equip(Id, hideVisual);
    // Декоративное место активирует только графику, без характеристик и зарядов.
    public override void UpdateVanity(Player player) => player.GetModPlayer<RelicPlayer>().Show(Id);
    // tModLoader сообщает, должен ли предмет быть виден после проверки слотов.
    public override void UpdateVisibleAccessory(Player player, bool hideVisual)
    {
        if (!hideVisual) player.GetModPlayer<RelicPlayer>().Show(Id);
    }

    // Игра сама сопоставляет краситель со слотом, включая дополнительные слоты других модов.
    public override void UpdateItemDye(Player player, int dye, bool hideVisual)
    {
        if (!hideVisual) player.GetModPlayer<RelicPlayer>().Dyes[(int)Id] = dye;
    }

    // В мире нижняя граница спрайта совпадает с низом хитбокса брошенного предмета.
    public override void PostDrawInWorld(SpriteBatch batch, Color lightColor, Color alphaColor,
        float rotation, float scale, int whoAmI)
    {
        var glow = RelicArt.Get(Texture + "_Glow");
        if (glow == null) return;
        Rectangle frame = Main.itemAnimations[Type].GetFrame(glow);
        Vector2 center = Item.Bottom - Main.screenPosition - Vector2.UnitY * frame.Height * .5f;
        batch.Draw(glow, center, frame, Color.White, rotation, frame.Size() / 2f, scale, SpriteEffects.None, 0);
    }
}

// Осколок коры. Характеристики и приоритет задаёт RelicBalance.
public sealed class BarkSplinter : RelicItem
{
    // Связывает предмет с параметрами и графикой в каталоге 19_BarkSplinter.
    internal override Relic Id => Relic.BarkSplinter;
}
// Пульсирующий корень. Характеристики и приоритет задаёт RelicBalance.
public sealed class PulseRoot : RelicItem
{
    // Связывает предмет с параметрами и графикой в каталоге 24_PulseRoot.
    internal override Relic Id => Relic.PulseRoot;
}
// Сердце трухлявого пня. Характеристики и приоритет задаёт RelicBalance.
public sealed class HollowHeart : RelicItem
{
    // Связывает предмет с параметрами и графикой в каталоге 01_HollowHeart.
    internal override Relic Id => Relic.HollowHeart;
}
// Стеклянный зрачок. Характеристики и приоритет задаёт RelicBalance.
public sealed class GlassPupil : RelicItem
{
    // Связывает предмет с параметрами и графикой в каталоге 15_GlassPupil.
    internal override Relic Id => Relic.GlassPupil;
}
// Призматическая линза. Характеристики и приоритет задаёт RelicBalance.
public sealed class PrismLens : RelicItem
{
    // Связывает предмет с параметрами и графикой в каталоге 25_PrismLens.
    internal override Relic Id => Relic.PrismLens;
}
// Око стеклянной моли. Характеристики и приоритет задаёт RelicBalance.
public sealed class GlassOculus : RelicItem
{
    // Связывает предмет с параметрами и графикой в каталоге 06_GlassOculus.
    internal override Relic Id => Relic.GlassOculus;
}
// Потерянная страница. Характеристики и приоритет задаёт RelicBalance.
public sealed class LostPage : RelicItem
{
    // Связывает предмет с параметрами и графикой в каталоге 16_LostPage.
    internal override Relic Id => Relic.LostPage;
}
// Дневник умершего. Характеристики и приоритет задаёт RelicBalance.
public sealed class DeadDiary : RelicItem
{
    // Связывает предмет с параметрами и графикой в каталоге 26_DeadDiary.
    internal override Relic Id => Relic.DeadDiary;
}
// Книга вычеркнутых имён. Характеристики и приоритет задаёт RelicBalance.
public sealed class ErasedLedger : RelicItem
{
    // Связывает предмет с параметрами и графикой в каталоге 07_ErasedLedger.
    internal override Relic Id => Relic.ErasedLedger;
}
// Обрывок тени. Характеристики и приоритет задаёт RelicBalance.
public sealed class ShadowScrap : RelicItem
{
    // Связывает предмет с параметрами и графикой в каталоге 22_ShadowScrap.
    internal override Relic Id => Relic.ShadowScrap;
}
// Саван заблудшего. Характеристики и приоритет задаёт RelicBalance.
public sealed class LostShroud : RelicItem
{
    // Связывает предмет с параметрами и графикой в каталоге 27_LostShroud.
    internal override Relic Id => Relic.LostShroud;

    // Отдельные визуальные слоты. Предмет остаётся аксессуаром и не занимает ячейку шлема.
    internal static int OpenHood { get; private set; } = -1;
    internal static int EchoHoodSlot { get; private set; } = -1;

    public override void Load()
    {
        string path = RelicArt.Folder(Id) + "/Wear/";
        OpenHood = EquipLoader.AddEquipTexture(Mod, path + "ShroudHood_Head",
            EquipType.Head, name: "ShroudHood");
        EchoHoodSlot = EquipLoader.AddEquipTexture(Mod, path + "ShroudEcho_Head",
            EquipType.Head, name: "ShroudEcho");
    }

    public override void SetStaticDefaults()
    {
        base.SetStaticDefaults();
        // В открытом варианте лицо и глаза рисует игра. У Эха они уже есть на ткани.
        ArmorIDs.Head.Sets.DrawHead[OpenHood] = true;
        ArmorIDs.Head.Sets.DrawHead[EchoHoodSlot] = false;
        ArmorIDs.Head.Sets.PreventBeardDraw[EchoHoodSlot] = true;
        foreach (int slot in new[] { OpenHood, EchoHoodSlot })
        {
            ArmorIDs.Head.Sets.DrawFullHair[slot] = false;
            ArmorIDs.Head.Sets.DrawHatHair[slot] = false;
            ArmorIDs.Head.Sets.DrawsBackHairWithoutHeadgear[slot] = false;
        }
    }

    public override void Unload() => OpenHood = EchoHoodSlot = -1;
}
// Траурная вуаль. Характеристики и приоритет задаёт RelicBalance.
public sealed class MourningVeil : RelicItem
{
    // Связывает предмет с параметрами и графикой в каталоге 05_MourningVeil.
    internal override Relic Id => Relic.MourningVeil;
}
// Ржавый язычок. Характеристики и приоритет задаёт RelicBalance.
public sealed class RustClapper : RelicItem
{
    // Связывает предмет с параметрами и графикой в каталоге 18_RustClapper.
    internal override Relic Id => Relic.RustClapper;
}
// Корпус звонаря. Отдельная базовая часть колокола без прибавки к скорости.
public sealed class BellShell : RelicItem
{
    internal override Relic Id => Relic.BellShell;
}
// Колокол безмолвия. Характеристики и приоритет задаёт RelicBalance.
public sealed class StillBell : RelicItem
{
    // Связывает предмет с параметрами и графикой в каталоге 28_StillBell.
    internal override Relic Id => Relic.StillBell;
}
// Язык немого колокола. Характеристики и приоритет задаёт RelicBalance.
public sealed class SilentClapper : RelicItem
{
    // Связывает предмет с параметрами и графикой в каталоге 04_SilentClapper.
    internal override Relic Id => Relic.SilentClapper;
}
// Корона отсутствующего бога. Характеристики и приоритет задаёт RelicBalance.
public sealed class AbsentCrown : RelicItem
{
    // Связывает предмет с параметрами и графикой в каталоге 10_AbsentCrown.
    internal override Relic Id => Relic.AbsentCrown;
}
// Маятник затонувшего храма. Характеристики и приоритет задаёт RelicBalance.
public sealed class TemplePendulum : RelicItem
{
    // Связывает предмет с параметрами и графикой в каталоге 09_TemplePendulum.
    internal override Relic Id => Relic.TemplePendulum;
}

// Бирюзовый камень в оправе. За ускорение отвечает общая ветка Gale,
// а за подвеску на персонаже — DrawFittings в RelicAttire.
public sealed class WispPendant : RelicItem
{
    internal override Relic Id => Relic.WispPendant;

    // Первая ступень доступна у обычной наковальни. Мох добывается с Моховика.
    public override void AddRecipes() => CreateRecipe()
        .AddIngredient<MossTuft>(5)
        .AddIngredient(ItemID.Chain)
        .AddIngredient(ItemID.Sapphire)
        .AddTile(TileID.Anvils)
        .Register();
}

// В Item.png щит виден спереди. В Item_Shield.png он повёрнут в профиль.
// Здесь 20 кадров 40×56. Рукоять слева, выпуклая сторона справа. Когда герой
// смотрит влево, штатный слой Terraria сам отражает весь кадр вместе с рукой.
[AutoloadEquip(EquipType.Shield)]
public sealed class WispShield : RelicItem
{
    internal override Relic Id => Relic.WispShield;

    // В мастерской соединяем камень подвески с щитом, который даёт рывок.
    // Получаем один аксессуар. Ещё одна подвеска не удвоит ускорение.
    public override void AddRecipes() => CreateRecipe()
        .AddIngredient<WispPendant>()
        .AddIngredient(ItemID.EoCShield)
        .AddTile(TileID.TinkerersWorkbench)
        .Register();

    public override void SetDefaults()
    {
        base.SetDefaults();
        // Игра сама прибавит защиту и покажет её в стандартной строке описания.
        Item.defense = 6;

        // Значения для штатных строк урона, крита и отбрасывания в инвентаре.
        // Базовые 4% крита уже есть у игрока. Прибавка от предмета равна нулю.
        Item.DamageType = DamageClass.Melee;
        Item.damage = 30;
        Item.crit = 0;
        Item.knockBack = 9f;
        Item.noMelee = true; // Щит бьёт при рывке, отдельного взмаха в руке нет.
        Item.expert = true;  // Радужное название и пометка «Эксперт», без запрета в обычном мире.
    }

    public override void UpdateAccessory(Player player, bool hideVisual)
    {
        // Регистрируем боевой слот даже при скрытой модели. В слоте стиля этот хук не вызывается.
        base.UpdateAccessory(player, hideVisual);
        // Тип 2 обрабатывает двойное нажатие, удар, крит, отбрасывание цели,
        // отскок, короткую неуязвимость и откат. Повторно урон здесь не наносим.
        // За дополнительные три блока отвечает ExtendShieldDash в RelicMovement.
        // Другой уже выбранный рывок сохраняет приоритет.
        if (player.dashType == 0)
            player.dashType = 2;
    }
}

// 11. Выделяем настоящий слот крыльев для проверки совместимости и физики Terraria.
// Рисунок стандартного слоя заменяет RelicBackLayer, который умеет читать многорядные атласы.
[AutoloadEquip(EquipType.Wings)]
public sealed class ProcessionWings : RelicItem
{
    // Ключ общей таблицы RelicBalance и каталога текстур Relics/Art.
    internal override Relic Id => Relic.ProcessionWings;

    // Зависание разрешаем с теми же параметрами горизонтального движения.
    public override void SetStaticDefaults()
    {
        base.SetStaticDefaults();
        ArmorIDs.Wing.Sets.Stats[Item.wingSlot] = new WingStats(FlightTicks, FlightSpeed, FlightAccel,
            true, FlightSpeed, FlightAccel);
    }

    // Оттенки витража меняются вдоль названия. Цветовые теги сохраняют контур и масштаб интерфейса.
    public override void ModifyTooltips(System.Collections.Generic.List<TooltipLine> tooltips)
    {
        base.ModifyTooltips(tooltips);
        var line = tooltips.Find(t => t.Mod == "Terraria" && t.Name == "ItemName");
        if (line == null || line.Text.Length == 0) return;
        var name = new System.Text.StringBuilder();
        for (int i = 0; i < line.Text.Length; i++)
        {
            float t = i / (float)System.Math.Max(1, line.Text.Length - 1);
            Color c = Color.Lerp(new Color(179, 133, 255), new Color(100, 243, 227), t);
            if (line.Text[i] == ' ') name.Append(' ');
            else name.Append($"[c/{c.R:X2}{c.G:X2}{c.B:X2}:{line.Text[i]}]");
        }
        line.Text = name.ToString();
    }

    // Собственный автомат поз находится в RelicMovement. Здесь отключаем ванильные взмахи.
    public override bool WingUpdate(Player player, bool inUse) => true;

    // Профиль подъёма настраивается отдельно от ускорения по горизонтали.
    public override void VerticalWingSpeeds(Player player, ref float ascentWhenFalling, ref float ascentWhenRising,
        ref float maxCanAscendMultiplier, ref float maxAscentMultiplier, ref float constantAscend)
    {
        ascentWhenFalling = .95f;
        ascentWhenRising = .16f;
        maxCanAscendMultiplier = 1.1f;
        maxAscentMultiplier = 3.2f;
        constantAscend = .15f;
    }
}
