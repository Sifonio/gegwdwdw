using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Localization;
using Terraria.ModLoader;
using static gegwdwdw.RelicBalance;

namespace gegwdwdw;

// Динамическая часть подсказки. Описание самой механики хранится в двух файлах Localization.
// Подсказка только читает боевое состояние владельца, её открытие не запускает эффекты.
public sealed partial class RelicPlayer
{
    // Выбор языка оставляем tModLoader. Числа и название заменяющей вещи подставляем отдельно.
    private static string Hint(string key, params object[] args) =>
        Language.GetTextValue("Mods.gegwdwdw.RelicInfo." + key, args);

    // Таймер округляем вверх до десятых. До фактической готовности не показываем ноль.
    private static string TimeLeft(int ticks) => ticks <= 0 ? Hint("Ready")
        : Hint("Seconds", (Math.Ceiling(ticks / 6d) / 10d).ToString("0.0", Language.ActiveCulture.CultureInfo));

    // Вызывается для реликвии под курсором. В игровом мире источник данных всегда Main.LocalPlayer.
    internal void Explain(Relic id, List<TooltipLine> lines, bool expanded)
    {
        Color good = new(133, 239, 177), warning = new(255, 192, 106), note = new(154, 209, 250);
        // В длинной подсказке каждую строку регистрируем отдельно, чтобы игра верно измерила её высоту.
        void Add(string text, Color color)
        {
            foreach (string row in text.Split('\n'))
                lines.Add(new TooltipLine(Mod, "SpiritInfo" + lines.Count, row) { OverrideColor = color });
        }

        Node node = Info(id);
        Branch branch = node.Family;
        bool veil = branch is Branch.Veil or Branch.Pendulum;
        bool bell = branch is Branch.Bell or Branch.Pendulum;
        // Активное умение не требует брони или оружия Spirit. Показываем его и у предмета в сумке.
        var hour = Player.GetModPlayer<PendulumPlayer>();
        if (branch == Branch.Pendulum)
        {
            string key = PendulumRules.Text("Title", PendulumRules.Binding());
            Add(Enabled(id) ? key + " • " + hour.Status() : key, new Color(255, 219, 131));
            Add(PendulumRules.Summary, new Color(255, 147, 147));
            Add(PendulumRules.Text("Risk"), warning);
        }
        Relic leader = Select(equipped, branch);
        if (leader != Relic.None && leader != id && Info(leader).Rank > node.Rank)
        {
            // Выводим конкретное имя, чтобы было понятно, какой слот можно освободить.
            string name = Language.GetTextValue("Mods.gegwdwdw.Items." + leader + ".DisplayName");
            Add(Hint("Suppressed", name), warning);
        }
        else if (!Enabled(id)) Add(Hint(Shows(id) ? "Vanity" : "Equip"), note);
        else
        {
            // У подвески нет постоянного бонуса. Для этой ветки ниже выводим
            // состояние режима вместо безусловной надписи «Действует».
            if (branch != Branch.Gale) Add(Hint("Active"), good);
            if (!Player.HeldItem.DamageType.CountsAsClass(Spirit.Instance))
            {
                if (bell && !State.WardReady) Add(Hint("WardWeapon"), warning);
                else if (branch is Branch.Pulse or Branch.Book or Branch.Glass or Branch.Crown)
                    Add(Hint("Hold"), warning);
            }
            switch (branch)
            {
                case Branch.Pulse:
                    Add(Hint("Pulse", State.Heart, Hits(node.Rank)) +
                        (State.HeartLock > 0 ? " • " + TimeLeft(State.HeartLock) : ""), note);
                    break;
                case Branch.Glass:
                    Add(Hint("Glass", TimeLeft(State.LensLock)), note);
                    break;
                case Branch.Book:
                    int marks = State.LastTarget >= 0 ? State.Book[State.LastTarget].Count : 0;
                    Add(Hint("Book", marks), note);
                    if (State.CrossoutLock > 0) Add(Hint("Crossout", TimeLeft(State.CrossoutLock)), note);
                    break;
                case Branch.Crown:
                    Add(State.VerdictLock > 0 ? Hint("Court", TimeLeft(State.VerdictLock)) :
                        Hint("Judgment", State.Witnesses), note);
                    break;
                case Branch.Bell:
                case Branch.Pendulum:
                    if (State.WardReady) Add(Hint("WardReady"), good);
                    else Add(Hint("WardHits", State.WardHits, WardGoal), note);
                    break;
                case Branch.Flight:
                    Add(Hint("Dive", TimeLeft(State.DiveLock)), note);
                    break;
            }
            // Пассивные свойства остаются активны, даже когда персонаж без полного комплекта.
            if (veil || branch is Branch.Flight or Branch.Gale)
            {
                // Солнечная печать мешает входу, уже запущенная форма действует до конца.
                var phase = Player.GetModPlayer<PhasePlayer>();
                if (phase.EquippedDuration == 0) Add(Hint("Armor"), warning);
                else if (hour.Active) Add(PendulumRules.Text("SpiritLock"), warning);
                else if (Clock.Active) Add(Hint("Inside", TimeLeft(Clock.ActiveLeft)), good);
                else if (phase.SunLocked) Add(Language.GetTextValue($"Mods.{Mod.Name}.Equinox.Sealed"), warning);
                else Add(Hint("Phase", TimeLeft(Clock.CooldownLeft)), note);
                if (veil && State.EscapeLeft > 0) Add(Hint("Step", TimeLeft(State.EscapeLeft)), good);
                if (veil && State.EchoLeft > 0) Add(Hint("Power", TimeLeft(State.EchoLeft)), good);
            }
        }

        // Подробные правила не загромождают короткое описание при обычном наведении.
        if (!expanded) { Add(Hint("Shift"), Color.LightGray); return; }
        if (node.Stats.Damage > 0) Add(Hint("Minimum"), note);
        // Shift раскрывает правило выбора камня, обе оси движения и действие щита вне фазы.
        if (branch == Branch.Gale)
        {
            if (id == Relic.WispShield) Add(Hint("WispDash"), note);
            Add(Hint("Gale"), note);
        }
        else if (id is Relic.LostPage or Relic.SpiritQuill) Add(Hint("PagePair"), note);
        else if (id is Relic.RustClapper or Relic.BellShell) Add(Hint("BellPair"), note);
        else if (node.Rank < 5) Add(Hint("Stack"), note);
        if (branch == Branch.Book) Add(Hint("Pages"), note);
        if (bell) Add(Hint("Ward"), note);
        if (veil) Add(Hint("Veil"), note);
        if (branch == Branch.Crown) Add(Hint("Crown"), note);
        if (branch == Branch.Pendulum) Add(Hint("Clock"), note);
        if (branch == Branch.Flight) Add(Hint("Landing"), note);
        if (branch is Branch.Pulse or Branch.Book or Branch.Glass or Branch.Crown) Add(Hint("Damage"), Color.LightGray);
    }
}
