using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.UI;

namespace gegwdwdw;

// В этом файле только связь с игрой. Рамку, градиент и анимацию рисует SpiritMeter.
public sealed class PhaseHud : ModSystem
{
    private SpiritMeter meter;
    private readonly MeterPulse pulse = new();

    // Вставляем индикатор фазы в список слоёв интерфейса Terraria.
    public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
    {
        // Подсказки предметов всегда остаются поверх шкалы.
        int index = layers.FindIndex(layer => layer.Name == "Vanilla: Mouse Text");
        if (index < 0) index = layers.Count;
        layers.Insert(index, new LegacyGameInterfaceLayer("gegwdwdw: Spirit Mode", Draw, InterfaceScaleType.UI));
    }

    // Следим за переходами один раз за игровой тик, независимо от количества кадров.
    public override void PostUpdateEverything()
    {
        if (Main.dedServ || Main.gameMenu || Main.myPlayer >= Main.maxPlayers) return;
        Player player = Main.LocalPlayer;
        if (!player.active || player.dead || player.ghost)
        {
            pulse.Reset();
            return;
        }
        var phase = player.GetModPlayer<PhasePlayer>();
        var c = phase.Clock;
        pulse.Tick(c.Active, c.Ready && !phase.SunLocked && !player.GetModPlayer<PendulumPlayer>().Active);
    }

    // Сбрасываем состояние индикатора, чтобы вспышки не переходили между мирами.
    public override void OnWorldUnload() => pulse.Reset();

    // Освобождаем графические ресурсы индикатора при выгрузке мода.
    public override void Unload()
    {
        // Освобождаем собственные текстуры на графическом потоке при перезагрузке мода.
        SpiritMeter old = meter;
        meter = null;
        if (old != null) Main.QueueMainThreadAction(old.Dispose);
    }

    // Переводим оставшееся время фазы или перезарядки в высоту заполнения шкалы.
    internal static int FilledPixels(PhaseClock c) =>
        SpiritMeter.FilledPixels(c.Active, c.ActiveLeft, c.Duration, c.CooldownLeft, c.Cooldown);

    // Координаты мыши уже в масштабе слоя UI. Верхний кристалл шире самой шкалы.
    private static bool IsHovered(int x, int top, int mouseX, int mouseY)
    {
        int dy = mouseY - top;
        if (dy < -22 || dy >= SpiritMeter.Height + 18) return false;
        int halfWidth = dy < 0 ? 24 : 18;
        return mouseX >= x - halfWidth && mouseX < x + halfWidth;
    }

    // Берём часы локального игрока, вычисляем положение шкалы и выводим нужную фазу анимации.
    private bool Draw()
    {
        if (Main.gameMenu || Main.hideUI || Main.mapFullscreen || Main.LocalPlayer.dead
            || Main.LocalPlayer.ghost) return true;
        var phase = Main.LocalPlayer.GetModPlayer<PhasePlayer>();
        PhaseClock clock = phase.Clock;

        // Слой UI уже перевёл размеры экрана в единицы интерфейса. Делить их повторно нельзя.
        Point pos = SpiritMeter.Position(Main.screenWidth, Main.mapStyle == 1 ? Main.MapScale : 1f);
        // У маятника собственное условие показа. Полный комплект брони для него не нужен.
        HourArt.DrawHud(Main.spriteBatch, Main.LocalPlayer, pos);
        Equinox.SkyArt.SolarTimer(Main.spriteBatch, Main.LocalPlayer);
        if (phase.EquippedDuration <= 0) return true;
        int x = pos.X, y = pos.Y;
        var batch = Main.spriteBatch;
        meter ??= new SpiritMeter(batch.GraphicsDevice);
        // Во время расплаты фаза недоступна даже при полном заряде.
        bool solar = phase.SunLocked;
        bool locked = solar || Main.LocalPlayer.GetModPlayer<PendulumPlayer>().Active;
        meter.Paint(batch, x, y, FilledPixels(clock), clock.Active, clock.Ready && !locked, pulse);

        // Рисуем замок относительно самой шкалы, независимо от масштаба интерфейса и карты.
        if (solar) Equinox.SkyArt.Lock(batch, x, y);

        // Название видно только под курсором. Таймер ниже работает независимо.
        if (IsHovered(x, y, Main.mouseX, Main.mouseY))
        {
            if (locked)
            {
                Terraria.ModLoader.UI.UICommon.TooltipMouseText(solar
                    ? Language.GetTextValue($"Mods.{Mod.Name}.Equinox.Sealed")
                    : PendulumRules.Text("SpiritLock"));
            }
            else
            {
                string key = clock.Active ? "Active" : clock.Ready ? "Ready" : "Cooling";
                string text = Language.GetTextValue($"Mods.{Mod.Name}.Phase.{key}");
                Color title = clock.Active ? new Color(255, 225, 167)
                    : clock.Ready ? new Color(172, 255, 238) : new Color(227, 219, 255);
                Utils.DrawBorderString(batch, text, new Vector2(x - 27, y - 10), title, .84f, 1f, .5f);
            }
        }

        // Отсчёт до десятых долей секунды. Не показываем ноль до полной готовности.
        if (!clock.Ready)
        {
            int left = clock.Active ? clock.ActiveLeft : clock.CooldownLeft;
            string seconds = (Math.Ceiling(left / 6d) / 10d).ToString("0.0", Language.ActiveCulture.CultureInfo);
            Utils.DrawBorderString(batch, seconds, new Vector2(x, y + SpiritMeter.Height + 19),
                Color.White, .85f, .5f, 0f);
        }
        return true;
    }
}