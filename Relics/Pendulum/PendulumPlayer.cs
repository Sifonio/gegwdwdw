using System;
using Terraria;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using static gegwdwdw.PendulumRules;

namespace gegwdwdw;

// Игрок хранит цену и перезарядку независимо от слота. Перестановка предмета не сбросит таймер.
public sealed partial class PendulumPlayer : ModPlayer
{
    public int ActiveLeft { get; private set; }
    public int CooldownLeft { get; private set; }
    public bool Active => ActiveLeft > 0;
    public bool Ready => !Active && CooldownLeft == 0;
    private bool requested, keepsPower;
    private bool Alive => Player.active && !Player.dead && !Player.ghost;
    private bool InSpirit => Player.GetModPlayer<PhasePlayer>().Clock.Active;
    private bool Equipped => Player.GetModPlayer<RelicPlayer>().Wears(Relic.TemplePendulum);
    public bool Empowered => Active && keepsPower && Alive && !InSpirit;

    // Обрабатываем фронт нажатия. Зажатая кнопка не включает способность при каждой готовности.
    public override void ProcessTriggers(TriggersSet triggersSet)
    {
        if (Player.whoAmI != Main.myPlayer || !Alive || !Ready || InSpirit
            || AbilityKey?.JustPressed != true) return;
        if (Main.netMode == NetmodeID.MultiplayerClient) SendRequest();
        else QueueRequest();
    }

    // Не опрашиваем маску экипировки до UpdateAccessory. В начале тика она ещё может быть пустой.
    internal void QueueRequest()
    {
        if (Main.netMode != NetmodeID.MultiplayerClient && Alive && Ready && !InSpirit)
            requested = true;
    }

    // Terraria вызывает PreUpdate также у мёртвого игрока. Считаем откат только здесь.
    public override void PreUpdate()
    {
        if (!Alive) requested = false;
        if (Active)
        {
            if (!Alive || ActiveLeft == 1) Finish();
            else ActiveLeft--;
        }
        else if (CooldownLeft > 0)
        {
            CooldownLeft--;
            if (CooldownLeft == 0) SendState();
        }
    }

    // Фаза запускается в PostUpdateEquips. Если обе кнопки нажаты одновременно, первой
    // разрешается фаза. К этому моменту все боевые слоты, включая скрытые, уже учтены.
    public override void PostUpdateMiscEffects()
    {
        bool start = requested;
        requested = false;
        if (!Alive) return;
        if (start && Ready && Equipped && !InSpirit && Main.netMode != NetmodeID.MultiplayerClient)
        {
            ActiveLeft = Duration;
            keepsPower = true;
            Burst(true);
            SendState();
        }
        if (!Active) return;

        // Снятие финального маятника прерывает ТОЛЬКО усиление. Вернуть его переодеванием нельзя.
        // Решение принимает сервер, чтобы задержка синхронизации слотов не сбила союзнику умение.
        if (keepsPower && !Equipped && Main.netMode != NetmodeID.MultiplayerClient)
        {
            keepsPower = false;
            SendState();
        }

        // В первый тик UpdateBuffs уже прошёл. Восстанавливаем значок после внешней очистки.
        // Даже при заполненном списке эффектов ограничение защиты остаётся обязательным.
        int type = ModContent.BuffType<PriceOfTime>();
        if (!Player.HasBuff(type)) Player.AddBuff(type, ActiveLeft, quiet: true);
        int index = Player.FindBuffIndex(type);
        if (index >= 0) Player.buffTime[index] = ActiveLeft;
        PriceOfTime.Apply(Player);
    }

    // Один общий хук tModLoader для ударов оружием, снарядов, миньонов и Spirit.
    // Множитель применяется после защиты цели. SourceDamage остаётся исходным, поэтому
    // сгустки и осколки, рассчитанные из него, не получают двойное усиление.
    public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
    {
        if (Empowered && !target.friendly) modifiers.FinalDamage *= HitMultiplier;
    }

    // Естественное окончание и смерть запускают полный откат ровно один раз.
    private void Finish()
    {
        if (!Active) return;
        ActiveLeft = 0;
        keepsPower = false;
        CooldownLeft = Recovery;
        Player.ClearBuff(ModContent.BuffType<PriceOfTime>());
        if (Alive) Burst(false);
        SendState();
    }

    public override void UpdateDead()
    {
        requested = false;
        Finish();
    }

    // В одиночной игре при выходе сохраняем время ожидания. Бесплатного повторного запуска нет.
    public override void SaveData(TagCompound tag)
    {
        int left = Active ? Recovery : CooldownLeft;
        if (left > 0) tag["PendulumRecovery"] = left;
    }

    public override void LoadData(TagCompound tag) =>
        CooldownLeft = Math.Clamp(tag.GetInt("PendulumRecovery"), 0, Recovery);

    public override void OnEnterWorld()
    {
        requested = false;
        // На клиенте входящий снимок сервера важнее локальной копии персонажа.
        if (Main.netMode == NetmodeID.MultiplayerClient) return;
        if (Active) CooldownLeft = Recovery;
        ActiveLeft = 0;
        keepsPower = false;
    }

    // Используем только при наведении на часы или при открытой подсказке предмета.
    internal string Status() => Active ? Text(keepsPower ? "Running" : "Lost", Seconds(ActiveLeft))
        : CooldownLeft > 0 ? Text("Rest", Seconds(CooldownLeft))
        : InSpirit ? Text("Blocked") : Text("Ready");
}
