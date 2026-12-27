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
        var c = player.GetModPlayer<PhasePlayer>().Clock;
        pulse.Tick(c.Active, c.Ready);
    }

    public override void OnWorldUnload() => pulse.Reset();

    public override void Unload()
    {
        // Освобождаем собственные текстуры на графическом потоке при перезагрузке мода.
        SpiritMeter old = meter;
        meter = null;
        if (old != null) Main.QueueMainThreadAction(old.Dispose);
    }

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

    private bool Draw()
    {
        if (Main.gameMenu || Main.hideUI || Main.mapFullscreen || Main.LocalPlayer.dead
            || Main.LocalPlayer.ghost) return true;
        var phase = Main.LocalPlayer.GetModPlayer<PhasePlayer>();
        PhaseClock clock = phase.Clock;
        // Без комплекта скрываем шкалу. Сам откат продолжает идти при смене брони.
        if (phase.EquippedDuration <= 0) return true;

        // Слой UI уже перевёл размеры экрана в единицы интерфейса. Делить их повторно нельзя.
        Point pos = SpiritMeter.Position(Main.screenWidth, Main.mapStyle == 1 ? Main.MapScale : 1f);
        int x = pos.X, y = pos.Y;
        var batch = Main.spriteBatch;
        meter ??= new SpiritMeter(batch.GraphicsDevice);
        meter.Paint(batch, x, y, FilledPixels(clock), clock.Active, clock.Ready, pulse);

        // Название видно только под курсором. Таймер ниже работает независимо.
        if (IsHovered(x, y, Main.mouseX, Main.mouseY))
        {
            string key = clock.Active ? "Active" : clock.Ready ? "Ready" : "Cooling";
            string text = Language.GetTextValue($"Mods.{Mod.Name}.Phase.{key}");
            Color title = clock.Active ? new Color(255, 225, 167)
                : clock.Ready ? new Color(172, 255, 238) : new Color(227, 219, 255);
            Utils.DrawBorderString(batch, text, new Vector2(x - 27, y - 10), title, .84f, 1f, .5f);
        }

        // Отсчёт до десятых долей секунды. Не показываем ноль до полной готовности.
        if (!clock.Ready)
        {
            int left = clock.Active ? clock.ActiveLeft : clock.CooldownLeft;
            string seconds = (Math.Ceiling(left / 6d) / 10d).ToString("0.0");
            Utils.DrawBorderString(batch, seconds, new Vector2(x, y + SpiritMeter.Height + 19),
                Color.White, .85f, .5f, 0f);
        }
        return true;
    }
}