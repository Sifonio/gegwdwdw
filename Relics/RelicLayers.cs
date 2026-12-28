using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ModLoader;
using static gegwdwdw.RelicBalance;
using static gegwdwdw.RelicArt;

namespace gegwdwdw;

// Оба слоя пользуются одним набором правил. В этом классе нет изменений урона или скорости.
public sealed partial class RelicPlayer
{
    // Замораживаем копии команд отрисовки, а не второго Player. Позу сохраняем в координатах центра тела.
    private List<DrawData> previousPose, frozenPose;
    private int bodyStart;
    private SpriteEffects exitFlip;
    // Каждому персонажу выделяем собственные списки команд для отражений.
    private void PrepareVisuals()
    {
        previousPose = new List<DrawData>(30);
        frozenPose = new List<DrawData>(30);
    }
    // Сбрасываем обе копии тела при входе в мир и после смерти.
    private void ClearPose() { previousPose?.Clear(); frozenPose?.Clear(); }
    // Копируем уже нарисованную позу в момент выхода из Режима Духа для неподвижного двойника.
    private void FreezePose()
    {
        frozenPose.Clear();
        exitFlip = Player.direction < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        if (Player.gravDir < 0) exitFlip |= SpriteEffects.FlipVertically;
        foreach (DrawData part in previousPose)
        {
            // Отражаем тело и броню без часов, подсветки и крупных спецэффектов.
            if (RelicArt.IsGear(part.texture) || part.texture == TextureAssets.MagicPixel.Value) continue;
            if (Math.Abs(part.position.X) > 32 || Math.Abs(part.position.Y) > 42) continue;
            if ((part.sourceRect?.Width ?? part.texture.Width) > 70 ||
                (part.sourceRect?.Height ?? part.texture.Height) > 84) continue;
            frozenPose.Add(part);
        }
    }

    // Сохраняем только тело между нашими слоями. Вложенное отражение не попадает в следующую копию.
    private void Remember(List<DrawData> data, Vector2 center)
    {
        previousPose.Clear();
        for (int i = bodyStart; i < data.Count && previousPose.Count < 60; i++)
        {
            DrawData d = data[i];
            if (d.texture == null) continue;
            d.position -= center;
            previousPose.Add(d);
        }
    }

    // При зеркальном отражении по вертикали меняются также поворот и положение точки вращения.
    private static void Reflection(List<DrawData> output, List<DrawData> pose, Vector2 center, float opacity, bool mirror)
    {
        foreach (DrawData source in pose)
        {
            DrawData d = source;
            if (d.texture == null || d.texture.IsDisposed) continue;
            if (mirror)
            {
                d.position.Y = -d.position.Y;
                d.origin.Y = (d.sourceRect?.Height ?? d.texture.Height) - d.origin.Y;
                d.effect ^= SpriteEffects.FlipVertically;
                d.rotation = -d.rotation;
            }
            d.position += center;
            d.color = new Color(120, 213, 244, 154) * opacity;
            output.Add(d);
        }
    }

    private void ExitShadow(List<DrawData> q)
    {
        // Все части миража рисуем позади игрока в течение одной секунды после выхода.
        int age = ShadowTicks - VeilFade;
        float t = age / (float)ShadowTicks;
        float opacity = 1f - t * t;
        float slide = Math.Min(1f, t * 3f);
        Vector2 at = (exitOrigin - Main.screenPosition + exitDrift * (.25f + .75f * slide * (2f - slide))).Floor();
        int frame = age * 24 / ShadowTicks;
        // На исходной ленте дымка смещена на восемь пикселей относительно тела.
        float offset = (exitFlip & SpriteEffects.FlipHorizontally) != 0 ? -8f : 8f;
        Pair(q, Shared + "Afterimage_Back", 112, 96, frame, at + Vector2.UnitX * offset,
            exitFlip, 0, (frozenPose.Count == 0 ? .25f : .085f) * opacity);
        Color mist = Color.Lerp(new Color(119, 213, 221, 216), new Color(141, 118, 203, 188), t);
        foreach (DrawData part in frozenPose)
        {
            if (part.texture == null || part.texture.IsDisposed) continue;
            DrawData d = part;
            d.position += at;
            d.shader = 0;
            d.color = mist * (.44f * opacity * (part.color.A / 255f));
            q.Add(d);
        }
        Pair(q, Shared + "Afterimage_Front", 112, 96, frame, at, exitFlip, 0, .18f * opacity);
    }

    // Оболочка состоит из дымки позади тела и тонкой кромки перед ним.
    // В обоих атласах Ward RGB уже умножены на альфу каждого пикселя.
    // Сохраняем это при экспорте, иначе полупрозрачная кромка засветит фон.
    // Кадры листаются раз в два тика. Таймеры меняют масштаб только при переходе.
    private void DrawWard(List<DrawData> q, Vector2 center, SpriteEffects flip, int tick, bool front)
    {
        if (!State.WardReady && State.WardFade == 0) return;
        float rise = State.WardRise / (float)WardTransition;
        float fade = State.WardFade / (float)WardTransition;
        float alpha = State.WardReady ? 1f - .55f * rise : fade * fade;
        float scale = State.WardReady ? 1f - .15f * rise * rise : 1f + .18f * (1f - fade);
        string folder = Folder(Relic.SilentClapper);
        Pair(q, folder + (front ? "/VFX/Ward_Front" : "/VFX/Ward_Back"),
            64, 80, tick / 2, center, flip, 0, alpha, scale: scale);
        if (!front || !State.WardReady) return;

        // У венца уже есть украшения над головой. Поднимаем знак чуть выше них.
        float lift = Shows(Relic.AbsentCrown) ? 52f : Shows(Relic.GlassOculus) ? 44f : 34f;
        Vector2 top = center - Vector2.UnitY * Player.gravDir * (lift + 1.4f * MathF.Sin(tick * .06545f));
        Pair(q, folder + "/Parts/Bell", 64, 64, tick / 4, top, flip, 0, alpha * .52f,
            rotation: .09f * MathF.Sin(tick * .06545f), scale: .32f);
    }

    // Не рисуем штатную ленту из четырёх поз поверх своих крыльев. Чужие крылья оставляем в покое.
    public override void HideDrawLayers(PlayerDrawSet drawInfo)
    {
        if (Player.wings == EquipLoader.GetEquipSlot(Mod, nameof(ProcessionWings), EquipType.Wings))
            PlayerDrawLayers.Wings.Hide();
    }

    // Публичный снимок позволяет проверить выбор формы даже на сервере без видеокарты.
    // Битовые маски уже собраны после UpdateVisibleAccessory и UpdateVanity.
    public string VisibleForm
    {
        get
        {
            bool crown = Shows(Relic.AbsentCrown), clock = Shows(Relic.TemplePendulum);
            if (Shows(Relic.ProcessionWings))
            {
                if (clock) return crown ? "Eclipse" : "ClockFlight";
                if (crown && WingPose is "Idle" or "Walk") return "Throne";
            }
            else if (crown && clock) return "StoppedHour";
            return string.Empty;
        }
    }

    // В формах с маятником витраж остаётся открытым в состоянии покоя.
    // Выбор выполняется для обеих половин кадра независимо от наличия брони и шкалы фазы.
    public string VisibleWingsPose => VisibleForm is "ClockFlight" or "Eclipse"
        && WingPose is "Idle" or "Walk" ? "Glide" : WingPose;

    // На земле и в воздухе используется одна лицевая накладка. На обычных кадрах
    // Run и Charge есть только кисти рук, поэтому их нельзя использовать вместо маски.
    // Это свойство одновременно проверяет видимость слотов и выбирает файл для рисования.
    public string CrownMaskPath => Shows(Relic.AbsentCrown) && Shows(Relic.ProcessionWings)
        ? Root + "12_Forms/Throne_Front" : null;

    // Высота головы меняется по кадрам бега. Применяем смещение только к деталям головы,
    // поэтому взлёт и раскрытие крыльев не сдвигают капюшон и маску престола.
    private Vector2 HeadAnchor(Vector2 center)
    {
        int row = Player.bodyFrame.Height > 0 ? Player.bodyFrame.Y / Player.bodyFrame.Height : 0;
        Vector2 offset = (uint)row < Main.OffsetsPlayerHeadgear.Length ? Main.OffsetsPlayerHeadgear[row] : Vector2.Zero;
        offset.Y *= Player.gravDir;
        return center + offset + Player.headPosition;
    }

    // Ось поворота головы в экранных координатах. Та же привязка, что у слоя
    // лица Terraria. torsoOffset нужен сидя, +4 — отступ кадра от нижней границы игрока.
    // Смещение шага уже записано внутри кадра глаз, здесь его добавлять нельзя.
    private Vector2 HeadPivot(in PlayerDrawSet d)
    {
        Rectangle frame = Player.bodyFrame;
        Vector2 screen = d.Position - Main.screenPosition;
        Vector2 top = new((int)(screen.X - frame.Width / 2 + Player.width / 2),
            (int)(screen.Y + d.torsoOffset + Player.height - frame.Height + 4));
        return top + Player.headPosition + d.headVect;
    }

    // На каждой позиции есть только один победитель. У старших вещей не дублируем
    // прежние подвески поверх уже отрисованной композиции.
    internal bool VisibleLeader(Relic id) => Shows(id) && Select(visible, Info(id).Family) == id;

    // Данные атласов привязаны к центру игрока. Сторона и знак гравитации задаются флагами SpriteEffects.
    internal void DrawGear(ref PlayerDrawSet d, bool front)
    {
        if (!CanDress(d) || State == null) return;
        // Заряд щита виден даже при скрытой косметике. Декоративный слот его не создаёт.
        if (visible == 0 && !State.WardReady && State.WardFade == 0) return;
        var q = d.DrawDataCache;
        Vector2 center = (d.Position + Player.Size * .5f - Main.screenPosition).Floor();
        SpriteEffects flip = d.playerEffect;
        int tick = (int)(Main.GameUpdateCount % 172800);
        string side = front ? "_Front" : "_Back";
        bool spirit = Clock.Active;
        bool wings = Shows(Relic.ProcessionWings);
        var hour = Player.GetModPlayer<PendulumPlayer>();
        bool reckoning = Shows(Relic.TemplePendulum) && hour.Empowered;
        string form = VisibleForm;
        bool combined = form is "Eclipse" or "ClockFlight";
        bool veil = Select(visible, Branch.Veil) != Relic.None;
        bool moving = Player.velocity.LengthSquared() > .1f;
        int time = spirit ? Clock.Duration - Clock.ActiveLeft : 0;
        float charge = Clock.Ready ? 1f : spirit ? 0f : 1f - Clock.CooldownLeft / (float)Math.Max(1, Clock.Cooldown);
        if (front && (veil || wings))
            Remember(q, center);

        // Обе копии рисуем за телом, не включая их в следующий снимок.
        if (!front)
        {
            DrawWard(q, center, flip, tick, false);
            // У Вуали копия появляется только при выходе, в том числе в сочетании с крыльями.
            if (wings && spirit && !veil)
                Reflection(q, previousPose, center + Vector2.UnitY * Player.gravDir * 48, .53f, true);
            if (!spirit && VeilFade > 0 && Shows(veilAtEntry)) ExitShadow(q);
        }

        // Порядок от дальнего плана к ближнему — перья, циферблат, тело, подвес.
        // Старый престол применяется только к паре без маятника. В тройке он не закрывает часы.
        if (wings && !front && form != "Throne")
        {
            string pose = VisibleWingsPose;
            int speed = pose switch { "Takeoff" or "Land" or "Flight" => 1, "Walk" => 3, _ => 2 };
            Pair(q, Folder(Relic.ProcessionWings) + "/Wear/" + pose + "_Back", 224, 176,
                WingFrame / speed, center, flip, Dyes[(int)Relic.ProcessionWings]);
        }
        // У престола этот проход рисует только спинку. Лицевой слой ниже общий для всех поз.
        if (form.Length != 0 && !(front && form == "Throne"))
        {
            bool stopped = form == "StoppedHour";
            Relic dye = form switch
            {
                "Throne" => Relic.ProcessionWings,
                "StoppedHour" => front ? Relic.AbsentCrown : Relic.TemplePendulum,
                "Eclipse" when !front => Relic.AbsentCrown,
                _ => Relic.TemplePendulum
            };
            // 48 кадров по три тика. Стрелки работают и на полностью заряженной фазе.
            Pair(q, Root + "12_Forms/" + form + side, stopped ? 112 : 224, stopped ? 128 : 176,
                tick / 3, center, flip, Dyes[(int)dye], reckoning && !front ? (stopped ? .18f : .68f) : 1f);
            // У активного циферблата уже есть стрелки и восемь осколков.
            if (front && stopped && !reckoning) Hands(q, center, charge, ReadyFlash, Player.gravDir);
            if (front && combined)
            {
                // На циферблате фазы отдельный указатель заряда. Не выключаем движение самих часов.
                float angle = charge * MathHelper.TwoPi - MathHelper.PiOver2;
                float radius = form == "Eclipse" ? 50 : 44;
                Vector2 dial = center - new Vector2(0, 6 * Player.gravDir);
                Vector2 pin = dial + new Vector2(MathF.Cos(angle)*Player.direction,
                    MathF.Sin(angle)*Player.gravDir) * radius;
                Pixel(q, pin, 6, 6, Color.DarkSlateBlue, Dyes[9]);
                Pixel(q, pin, 4, 4, Color.LightCyan, Dyes[9]);
                // Подсветка свидетелей привязана к семи камням внешней диадемы.
                if (form == "Eclipse")
                    for (int j = 0; j < State.Witnesses; j++)
                    {
                        float a = (j - 3) * .276f;
                        Vector2 mark = dial + new Vector2(66 * MathF.Sin(a) * Player.direction,
                            -62 * MathF.Cos(a) * Player.gravDir);
                        Pixel(q, mark, 4, 4, Color.White, Dyes[10]);
                    }
            }
        }
        // Эффект умения располагается за героем, над спинкой крыльев. Копии позы
        // уже сохранены без этого слоя, поэтому часы не размножаются в следе.
        if (!front && reckoning)
        {
            HourArt.DrawWorld(q, center, hour.ActiveLeft, Player.gravDir);
            if (moving)
            {
                Vector2 lag = Vector2.Clamp(Player.velocity * 1.8f, new Vector2(-20), new Vector2(20));
                Reflection(q, previousPose, center-lag*1.6f, .16f, false);
                Reflection(q, previousPose, center-lag, .29f, false);
            }
        }
        if (wings && !front && PhaseExit > 0)
            Pair(q, Folder(Relic.ProcessionWings) + "/VFX/SpiritExit", 224, 176, 22 - PhaseExit, center, flip, Dyes[11]);

        if (wings && !front && !combined)
        {
            string folder = Folder(Relic.ProcessionWings);
            // Заряд венца у крыльев без маятника.
            if (Shows(Relic.AbsentCrown))
                for (int i = 0; i < Eyes; i++)
                {
                    float t = (i - 3) * .38f + (spirit ? time * .018f : 0);
                    Vector2 pos = center + new Vector2(83 * MathF.Sin(t), -Player.gravDir * 61 * MathF.Cos(t));
                    Pixel(q, pos, 4, 4, i < State.Witnesses ? Color.White : Color.Orchid, Dyes[10]);
                }
            // Один маленький дух завершает круг за 1,5 с и появляется снова через несколько секунд.
            int walk = tick % 360;
            if (Still > 120 && walk < 90 && !spirit)
            {
                var offset = new Vector2(34, 0).RotatedBy(MathHelper.TwoPi * walk / 90f);
                Pair(q, folder + "/Parts/VotiveSpirit", 64, 64, walk / 3, center + offset, flip, Dyes[11],
                    MathF.Sin(MathHelper.Pi * walk / 90f), 0, .48f);
            }
        }

        // Одинаковая поправка для подола, воротника и головы при посадке.
        Vector2 upperBody = center + Vector2.UnitY * d.torsoOffset;
        Cloak(q, upperBody, flip, tick, front);

        // Оставляем исходные полотна и темп Вуали с любым головным убором.
        // Оба слоя вращаются вокруг одной оси головы. Размер шляпы и её собственное
        // смещение не должны сдвигать ленту, разрывая стык у розы.
        if (VisibleLeader(Relic.MourningVeil))
        {
            string pose = spirit ? "Spirit" : Player.velocity.Y * Player.gravDir > 1 ? "Fall" : moving ? "Run" : "Idle";
            Vector2 at = HeadAnchor(upperBody);
            if (Player.headRotation != 0)
            {
                Vector2 pivot = HeadPivot(d);
                at = pivot + (at - pivot).RotatedBy(Player.headRotation);
            }
            Pair(q, Folder(Relic.MourningVeil) + "/Wear/" + pose + side, 112, 96,
                tick / (moving || spirit ? 2 : 3), at, flip, Dyes[5], rotation: Player.headRotation);
        }

        // Только два старших предмета используют полные атласы Wear.
        bool halo = false;
        for (Relic id = Relic.TemplePendulum; id <= Relic.AbsentCrown; id++)
        {
            if (!Shows(id) || (reckoning && id == Relic.TemplePendulum)) continue;
            if ((combined || form == "StoppedHour") && id is (Relic.AbsentCrown or Relic.TemplePendulum)) continue;
            // Передняя часть престола уже содержит и маску, и обе кисти. Не удваиваем кисти
            // при взлёте, а за спиной в полёте оставляем обычную корону с её зарядами.
            if (id == Relic.AbsentCrown && (form == "Throne" || (front && wings))) continue;
            string pose = moving ? "Run" : "Idle";
            int frame = moving ? tick / 3 : tick / 5;
            Vector2 at = center;
            // Приоритет статусов над циклом ожидания. Для зарядов индекс — это количество накопленных единиц.
            int level = id switch
            {
                Relic.TemplePendulum when !Clock.Ready => Math.Clamp((int)(charge * 12), 0, 12),
                Relic.AbsentCrown when State.Witnesses > 0 => State.Witnesses,
                _ => -1
            };
            if (level >= 0) { pose = "Charge"; frame = level; }
            if (spirit)
            {
                pose = halo ? "SpiritSolo" : "Spirit";
                halo = true;
                frame = time / 3;
            }
            string folder = Folder(id);
            Pair(q, folder + "/Wear/" + pose + side, 112, 96, frame, at, flip, Dyes[(int)id]);
        }
        Daggers(q, upperBody, flip, tick, front);
        DrawBursts(q, center, flip, side, time);
        if (front)
        {
            Details(q, center, tick, form == "Eclipse");
            Charms(q, center, flip, tick);

            // Ни смена позы, ни счётчик свидетелей не перезапускают 36-кадровую ленту.
            // Рисуем её ровно один раз поверх тела, в том числе у формы с Маятником.
            if (CrownMaskPath is string mask)
                Pair(q, mask, 224, 176, tick / 3, HeadAnchor(center), flip, Dyes[(int)Relic.AbsentCrown]);
            EyesAndLenses(d, tick);
            DrawWard(q, center, flip, tick, true);
        }
        if (!front) bodyStart = q.Count;
    }

    // Короткие сцены показываем только во время своего окна. Их длительность не задаёт боевой таймер.
    private void DrawBursts(List<DrawData> q, Vector2 at, SpriteEffects flip, string side, int time)
    {
        if (VisibleLeader(Relic.HollowHeart) && State.HeartFlash > 0)
            Pair(q, Folder(Relic.HollowHeart) + "/VFX/HeartWisp" + side, 208, 176, HeartFrames - State.HeartFlash, at, flip, Dyes[1]);
        if (Shows(Relic.TemplePendulum) && Clock.Active && time < 45)
            Pair(q, Folder(Relic.TemplePendulum) + "/VFX/BorrowedTime" + side, 208, 176, Math.Max(0, time - 9), at, flip, Dyes[9]);
    }

    // Две короткие стрелки не пересекают лицо. На перевёрнутой гравитации их ось переворачивается.
    private static void Hands(List<DrawData> q, Vector2 center, float charge, int flash, float gravity)
    {
        Vector2 hub = center - new Vector2(0, 24 * gravity);
        for (int i = 1; i <= 2; i++)
        {
            float angle = MathHelper.TwoPi * (1f - charge) * i * gravity - gravity * MathHelper.PiOver2;
            q.Add(new DrawData(TextureAssets.MagicPixel.Value, hub, new Rectangle(0, 0, 1, 1),
                Color.Lerp(Color.Gold, Color.White, flash / 16f), angle, new Vector2(0, .5f),
                new Vector2(i == 1 ? 12 : 8, flash > 0 ? 3 : 1), SpriteEffects.None, 0));
        }
    }
}
