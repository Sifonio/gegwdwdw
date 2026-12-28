using System;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.GameInput;

namespace gegwdwdw;

// Все настройки «Часа расплаты» собраны здесь. Пассивные свойства остаются в RelicBalance.
public sealed class PendulumRules : ModSystem
{
    // Откат начинается ПОСЛЕ действия. Всего от одного запуска до другого проходит 53 с.
    public const int DurationSeconds = 8;
    public const int RecoverySeconds = 45;
    public const float HitMultiplier = 1.75f;
    internal const int Duration = DurationSeconds * 60, Recovery = RecoverySeconds * 60;

    // EchoPhase уже использует V. Клавиша G — только начальное назначение нового действия.
    public static ModKeybind AbilityKey { get; private set; }
    public override void Load() =>
        AbilityKey = KeybindLoader.RegisterKeybind(Mod, "HourOfReckoning", Keys.G);

    // Перезагрузка модов создаёт новый объект привязки и новые клиентские текстуры.
    public override void Unload()
    {
        AbilityKey = null;
        HourArt.Release();
    }

    // Не запоминаем текст клавиши навсегда. После переназначения подсказки изменятся сразу.
    internal static string Binding()
    {
        var mode = PlayerInput.UsingGamepad ? InputMode.XBoxGamepad : InputMode.Keyboard;
        var keys = AbilityKey?.GetAssignedKeys(mode);
        return keys == null || keys.Count == 0 ? Language.GetTextValue("Mods.gegwdwdw.Phase.Unbound")
            : string.Join(" / ", keys);
    }

    // Одинаковая локализация у предмета, часов в интерфейсе и эффекта.
    internal static string Text(string key, params object[] args) =>
        Language.GetTextValue("Mods.gegwdwdw.Hour." + key, args);
    internal static string Factor => HitMultiplier.ToString("0.##", Language.ActiveCulture.CultureInfo);
    internal static string Summary => Text("Summary", Factor, DurationSeconds, RecoverySeconds);
    internal static string Seconds(int ticks) =>
        (Math.Ceiling(ticks / 6d) / 10d).ToString("0.0", Language.ActiveCulture.CultureInfo);
}

// Дебафф «Цена времени». Право на урон принадлежит таймеру игрока, а не наличию значка.
// Если выдать значок через консоль, он исчезнет без активации способности.
public sealed class PriceOfTime : ModBuff
{
    // Берём силуэт маятника из исходного мода. Отдельная красная оправа рисуется в PreDraw.
    public override string Texture => Mod.Name + "/Relics/BorrowedTime";

    public override void SetStaticDefaults()
    {
        Main.debuff[Type] = true;
        Main.buffNoSave[Type] = true;
        BuffID.Sets.NurseCannotRemoveDebuff[Type] = true;
        BuffID.Sets.LongerExpertDebuff[Type] = false;
    }

    // Удалить цену правой кнопкой мыши и сохранить прибавку к урону нельзя.
    public override bool RightClick(int buffIndex) => false;

    // У DefenseStat есть итоговый множитель. Он обнуляет и защиту, добавленную позднее.
    // На следующем тике Terraria сама пересчитает броню с учётом смены комплекта и зелий.
    internal static void Apply(Player player) => player.statDefense *= 0f;

    public override void Update(Player player, ref int buffIndex)
    {
        var hour = player.GetModPlayer<PendulumPlayer>();
        if (!hour.Active) { player.DelBuff(buffIndex--); return; }
        Apply(player);
        player.buffTime[buffIndex] = hour.ActiveLeft;
    }

    // Если игрок снял маятник, подсказка больше не обещает бонус к урону.
    public override void ModifyBuffText(ref string buffName, ref string tip, ref int rare)
    {
        bool power = Main.LocalPlayer.GetModPlayer<PendulumPlayer>().Empowered;
        tip = PendulumRules.Text(power ? "Price" : "Forfeit", PendulumRules.Factor);
    }

    public override bool PreDraw(Microsoft.Xna.Framework.Graphics.SpriteBatch batch, int buffIndex,
        ref Terraria.DataStructures.BuffDrawParams drawParams)
    {
        // Отдельная иконка с рубиновым камнем отличает цену от «Времени в долг».
        HourArt.DrawDebuff(batch, drawParams.Position, drawParams.DrawColor);
        return false;
    }
}
