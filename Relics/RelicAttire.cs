using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using gegwdwdw.Content.Items.Armor;
using static gegwdwdw.RelicArt;
using static gegwdwdw.RelicBalance;

namespace gegwdwdw;

public sealed partial class RelicPlayer
{
    private const string Shared = Root + "13_Shared/";
    private const int Cycle = 32;

    // Ряды Trinkets. В каждом восемь кадров 32×32. В центре кадра точка крепления.
    private enum Trim
    {
        Band, Bark, Rust, Bronze, Gold, Belt, Cord, Loop, Hood = 8, Collar = 10,
        IceBlade, SunBlade, Ember, Flame, Spark
    }

    private void Wear(List<DrawData> q, Trim row, int frame, Vector2 pin, SpriteEffects flip,
        Relic item, Color light, float rotation = 0, float opacity = 1)
    {
        Pair(q, Shared + "Trinkets", 32, 32, (int)row * 8 + (frame & 7), pin,
            flip, Dyes[(int)item], opacity, rotation, lighting: light);
    }

    private Vector2 Offset(float x, float y) => new(x * Player.direction, y * Player.gravDir);
    private static int FrameRow(Rectangle frame) => frame.Height > 0 ? frame.Y / frame.Height : 0;
    private static bool Raised(int row) => row is 7 or 8 or 9 or 14 or 15 or 16;

    // Положение детали в кадре до зеркального отражения. Масштаб, начало координат
    // и поворот берём из уже сформированной команды отрисовки той же части тела.
    private static Vector2 OnSprite(DrawData part, Rectangle frame, Vector2 local)
    {
        if ((part.effect & SpriteEffects.FlipHorizontally) != 0) local.X = frame.Width - local.X;
        if ((part.effect & SpriteEffects.FlipVertically) != 0) local.Y = frame.Height - local.Y;
        return part.position + ((local - part.origin) * part.scale).RotatedBy(part.rotation);
    }

    private static bool FindSprite(List<DrawData> q, Texture2D texture, out DrawData part, out Rectangle frame,
        int first = 0)
    {
        if (texture != null)
            for (int j = q.Count - 1; j >= first; j--)
            {
                if (q[j].texture != texture || q[j].sourceRect is not Rectangle r || r.IsEmpty) continue;
                part = q[j];
                frame = r;
                return true;
            }
        part = default;
        frame = default;
        return false;
    }

    // Движение обновляется однажды за игровой тик. Отрисовка копий не ускоряет пружину.
    private float fabricWind, bookSwing, bookSpeed, bookLift, bellSwing;
    // Угол свободного края в радианах и скорость его изменения. Обе величины свои у каждого игрока.
    private float neckAngle, neckSpeed;
    private void ResetAttire()
    {
        fabricWind = bookSwing = bookSpeed = bookLift = bellSwing = 0;
        neckAngle = neckSpeed = 0;
        ResetTrail();
    }

    private void UpdateCloth()
    {
        float speed = Math.Abs(Player.velocity.X);
        float target = Math.Abs(Player.velocity.Y) > 1f ? 2 : speed > 1.4f ? 1 : 0;
        fabricWind = MathHelper.Lerp(fabricWind, target, .22f);

        int row = FrameRow(Player.legFrame);
        float stride = row is >= 6 and <= 19 ? MathF.Sin((row - 6) * MathHelper.TwoPi / 14) : 0;
        float run = Math.Min(1, speed / 4f);
        float drift = Math.Clamp(Player.velocity.X * Player.direction / 6f, -1, 1);
        float air = Math.Clamp(Player.velocity.Y * Player.gravDir / 8f, -1, 1);
        // Шаг раскачивает ткань, поток воздуха при падении поднимает свободный край.
        // Лёгкая волна сохраняет движение в полёте, когда кадр ног не меняется.
        // 0.17 — жёсткость, 0.72 — доля сохранённой скорости. При остановке угол плавно затухает.
        float wave = MathF.Sin((Main.GameUpdateCount % 36) * (MathHelper.TwoPi / 36));
        float bend = .07f * drift + .09f * air + .10f * stride * run + .05f * wave * Math.Max(run, Math.Abs(air));
        neckSpeed = (neckSpeed + (bend - neckAngle) * .17f) * .72f;
        neckAngle = Math.Clamp(neckAngle + neckSpeed, -.22f, .22f);

        float pull = .14f * drift + .18f * stride * run + .12f * air;
        bookSpeed = (bookSpeed + (pull - bookSwing) * .19f) * .76f;
        bookSwing = Math.Clamp(bookSwing + bookSpeed, -.36f, .36f);
        bookLift = MathHelper.Lerp(bookLift, run * stride * stride * 1.8f + air * 1.4f, .34f);
        bellSwing = MathHelper.Lerp(bellSwing, Math.Clamp(.5f * drift - stride * run + .3f * air, -1, 1), .36f);
        UpdateTrail();
    }

    private Vector2 Torso(Vector2 center)
    {
        int row = FrameRow(Player.bodyFrame);
        float step = (uint)row < Main.OffsetsPlayerHeadgear.Length ? Main.OffsetsPlayerHeadgear[row].Y : 0;
        return center + Player.bodyPosition + Offset(0, step);
    }

    private static bool CanDress(in PlayerDrawSet d) => !Main.dedServ && !d.headOnlyRender
        && !d.hideEntirePlayer && !d.drawPlayer.dead && !d.drawPlayer.ghost && d.shadow == 0;

    // Проверяем именно видимую голову после выбора слота стиля. Так шляпа поверх Эха
    // опустит ткань, а видимый Капюшон Эха поверх обычной брони сохранит старый вид.
    private bool EchoHelmet => Player.head > 0 && (Player.head == LostShroud.EchoHoodSlot
        || Player.head == EquipLoader.GetEquipSlot(Mod, nameof(EchoHood), EquipType.Head));

    // Некоторые маски Terraria заменяют голову, хотя не занимают слот шлема.
    // Обычные очки, серьги и цветы сами по себе не опускают капюшон.
    private bool FaceReplacesHead => Player.faceHead > 0 || (Player.face > 0
        && Player.face < ArmorIDs.Face.Sets.OverrideHelmet.Length && ArmorIDs.Face.Sets.OverrideHelmet[Player.face]);

    // OpenHood — поднятый капюшон самого Савана. Не считаем его вторым головным убором.
    private bool LowerCloth => !EchoHelmet && (FaceReplacesHead
        || (Player.head > 0 && Player.head != LostShroud.OpenHood));

    // Время в игровых тиках. Без попадания щит у руки, с одним лёгким толчком.
    // Дуга после удара длится треть секунды и завершается даже после конца отскока.
    private const int ShieldNudgeTicks = 12, ShieldRiseTicks = 8, ShieldReturnTicks = 12;
    private const int ShieldArcTicks = ShieldRiseTicks + ShieldReturnTicks;
    private int shieldNudgeLeft, shieldArcLeft;
    private bool wasShieldDashing, wasShieldHit;

    // Сброс отдельно от одежды. Скрытый щит тоже виден при таране, поэтому
    // сброс невидимых аксессуаров в ResetAttire не должен прерывать его движение.
    private void ResetShieldPose()
    {
        shieldNudgeLeft = shieldArcLeft = 0;
        wasShieldDashing = wasShieldHit = false;
    }

    // Вызывается один раз за тик игрока. Повторный рендер теней время не меняет.
    private void UpdateShieldPose()
    {
        if (!Wears(Relic.WispShield) || Player.dead || Player.ghost)
        {
            ResetShieldPose();
            return;
        }

        // eocHit равен -1 до удара. Ноль — действительный индекс первой цели.
        // В течение отскока один и тот же индекс сохраняется несколько тиков.
        bool hit = Player.eocDash > 0 && Player.eocHit >= 0;
        bool dash = Player.eocDash > 0 && (Player.dash == 2 || hit);
        if (shieldNudgeLeft > 0) shieldNudgeLeft--;
        if (shieldArcLeft > 0) shieldArcLeft--;
        if (dash && !wasShieldDashing && !hit && shieldArcLeft == 0)
            shieldNudgeLeft = ShieldNudgeTicks;
        if (hit && !wasShieldHit)
            shieldArcLeft = ShieldArcTicks;

        wasShieldDashing = dash;
        wasShieldHit = hit;
    }

    // Координаты для взгляда вправо и обычной гравитации. При простом рывке
    // один мягкий импульс длиной до пикселя. При попадании он плавно затухает.
    private void GetShieldPose(out Vector2 shift, out float tilt)
    {
        float pulse = MathF.Sin(MathHelper.Pi * shieldNudgeLeft / ShieldNudgeTicks);
        float nudge = pulse * pulse;
        int age = ShieldArcTicks - shieldArcLeft;
        float t = age <= ShieldRiseTicks ? age / (float)ShieldRiseTicks
            : shieldArcLeft / (float)ShieldReturnTicks;
        // Скорость равна нулю на старте, на вершине и в конце движения.
        float lift = t * t * (3f - 2f * t);
        nudge *= 1f - lift;

        // Кисть описывает окружность вокруг локтя. В покое рукоять на 6 пикселей
        // впереди и на 7 ниже локтя. Щит выносится вперёд и поднимается на 12 пикселей.
        float angle = 1.42f * lift;
        float sin = MathF.Sin(angle), cos = MathF.Cos(angle);
        float x = 6f * (cos - 1f) + 7f * sin + .90f * nudge;
        float y = 7f * (cos - 1f) - 6f * sin - .40f * nudge;
        shift = Offset(x, y);
        // Лёгкий наклон на середине дуги. На вершине щит снова вертикален.
        tilt = .10f * MathF.Sin(MathHelper.Pi * lift) * Player.direction * Player.gravDir;
    }

    // Скрытый аксессуар остаётся виден до конца возврата, включая последние
    // кадры, когда штатный таймер eocDash уже обнулился.
    private bool WispShieldBash => Wears(Relic.WispShield) && (shieldArcLeft > 0 ||
        shieldNudgeLeft > 0 || (Player.eocDash > 0 && (Player.dash == 2 || Player.eocHit >= 0)));

    // Terraria сама выбирает кадр головы, поворот и положение относительно глаз.
    // Реальные слоты брони и надетые предметы не меняются. Чужой шлем сохраняет приоритет.
    public override void FrameEffects()
    {
        if (Player.dead || Player.ghost) return;

        // Как у Щита Ктулху, скрытый щит появляется на время тарана.
        // Оставляем видимый щит из слота стиля, если игрок уже выбрал его.
        if (WispShieldBash && Player.shield <= 0)
            Player.shield = EquipLoader.GetEquipSlot(Mod, nameof(WispShield), EquipType.Shield);

        if (!VisibleLeader(Relic.LostShroud)) return;
        if (Player.head <= 0 && !FaceReplacesHead) Player.head = LostShroud.OpenHood;
        else if (EchoHelmet) Player.head = LostShroud.EchoHoodSlot;
    }

    // Штатный слой уже выбрал кадр, освещение и краситель. Перемещаем только
    // готовый рисунок нашего щита, без второй копии и без изменения хитбокса.
    public override void TransformDrawData(ref PlayerDrawSet drawInfo)
    {
        if (Main.dedServ || drawInfo.headOnlyRender || Player.dead || Player.ghost
            || (shieldArcLeft == 0 && shieldNudgeLeft == 0) || !Wears(Relic.WispShield)) return;

        int slot = EquipLoader.GetEquipSlot(Mod, nameof(WispShield), EquipType.Shield);
        if ((uint)slot >= TextureAssets.AccShield.Length || Player.shield != slot) return;
        var shield = TextureAssets.AccShield[slot];
        if (shield == null || !shield.IsLoaded) return;

        GetShieldPose(out Vector2 shift, out float tilt);
        var cache = drawInfo.DrawDataCache;
        for (int i = 0; i < cache.Count; ++i)
        {
            DrawData part = cache[i];
            if (part.texture != shield.Value) continue;
            // Вращаем вокруг рукояти на ленте Item_Shield, сохраняя исходные
            // масштаб, отражение и поворот тела. Вторая копия щита не нужна.
            Vector2 delta = (shift * part.scale).RotatedBy(part.rotation);
            if (tilt != 0f && part.sourceRect is Rectangle frame)
            {
                int row = FrameRow(frame);
                Vector2 grip = new(row is >= 1 and <= 4 ? 24f : 26f,
                    row == 5 || Raised(row) ? 36f : 38f);
                Vector2 pivot = OnSprite(part, frame, grip);
                part.position = pivot + (part.position - pivot).RotatedBy(tilt);
                part.rotation += tilt;
            }
            part.position += delta;
            cache[i] = part;
        }
    }

    public override void ModifyDrawInfo(ref PlayerDrawSet d)
    {
        // Не трогаем цвет и волосы чужого шлема, в том числе при скрытии аксессуара.
        if (Player.head <= 0 || (Player.head != LostShroud.OpenHood && Player.head != LostShroud.EchoHoodSlot)
            || !VisibleLeader(Relic.LostShroud)) return;
        d.cHead = Dyes[(int)Relic.LostShroud];
        d.hideHair = true;
        d.fullHair = d.hatHair = d.backHairDraw = d.drawsBackHairWithoutHeadgear = false;
    }

    private void Cloak(List<DrawData> q, Vector2 center, SpriteEffects flip, int tick, bool front)
    {
        Relic item = Select(visible, Branch.Veil);
        if (item is not (Relic.ShadowScrap or Relic.LostShroud)) return;
        int dye = Dyes[(int)item], frame = tick / 3 % Cycle;
        if (!front)
        {
            int pose = Math.Clamp((int)MathF.Round(fabricWind * 4f), 0, 8);
            int start = item == Relic.LostShroud ? 9 : 0;
            Pair(q, Shared + "Mantles", 88, 56, (start + pose) * Cycle + frame, Torso(center), flip, dye);
        }
        else if (item == Relic.ShadowScrap && !LowerCloth)
        {
            // Без шлема и на Эхе оставляем исходную маску над рукой, как в версии 0.3.15.
            Pair(q, Shared + "Collars", 40, 36, frame, Torso(center) + Offset(0, -6), flip, dye);
        }
    }

    // Опущенные детали рисуем после шлема, но под ближней рукой. Подол уже нарисован
    // за спиной в Cloak. На шее и плечах используется поворот туловища, а не головы.
    internal void DrawNeckCloth(ref PlayerDrawSet d)
    {
        if (!CanDress(d) || visible == 0) return;
        Relic item = Select(visible, Branch.Veil);
        if (item is not (Relic.ShadowScrap or Relic.LostShroud)) return;

        Vector2 center = (d.Position + Player.Size * .5f - Main.screenPosition).Floor();
        center.Y += d.torsoOffset;
        Vector2 torso = Torso(center);
        float mirror = Player.direction * Player.gravDir;
        int dye = Dyes[(int)item];
        if (item == Relic.ShadowScrap)
        {
            if (!LowerCloth) return;
            // У верхнего края маски закрепляем точку (26,14). В покое маска на 4 пикселя
            // ниже лицевой. Меняйте -6 для высоты, 0.60 для амплитуды качания.
            Vector2 pin = torso + Offset(6, -6).RotatedBy(Player.bodyRotation);
            Pair(d.DrawDataCache, Shared + "Collars", 40, 36, (int)(Main.GameUpdateCount / 3 % Cycle),
                pin, d.playerEffect, dye, rotation: Player.bodyRotation + .60f * neckAngle * mirror,
                pin: new Vector2(26, 14));
            return;
        }

        if (LowerCloth)
        {
            // Ряд 8 Trinkets содержит открытый капюшон без лица. Поворачиваем его
            // вырезом вверх и складываем вдвое по глубине. Получается складка 24×12.
            // Точка (16,22) лежит у застёжки, поэтому задний край свободно колышется.
            Vector2 pin = torso + Offset(0, -2).RotatedBy(Player.bodyRotation);
            float angle = Player.bodyRotation + (neckAngle - MathHelper.PiOver2) * mirror;
            Pair(d.DrawDataCache, Shared + "Trinkets", 32, 32, (int)Trim.Hood * 8, pin,
                d.playerEffect, dye, rotation: angle, lighting: d.colorArmorBody,
                pin: new Vector2(16, 22), stretch: new Vector2(.5f, 1));
        }

        // Пряжка видна ровно один раз и при поднятом, и при опущенном капюшоне.
        int frame = (int)(Main.GameUpdateCount / 6 % 8);
        Wear(d.DrawDataCache, Trim.Collar, frame, torso + Offset(0, -1), d.playerEffect,
            Relic.LostShroud, d.colorArmorBody, Player.bodyRotation);
    }

    // Координаты голеней на ленте 40×56. Ряды 0–4 — стойка, 5 — прыжок, 6–19 — шаги.
    private static readonly int[] NearShin = {18,18,18,18,18,14,20,18,18,18,18,18,20,22,24,24,24,24,24,22};
    private static readonly int[] FarShin  = {24,24,24,24,24,26,20,24,24,24,24,24,20,16,16,16,16,16,16,16};

    private Vector2 Shin(in PlayerDrawSet d, Vector2 center, bool near)
    {
        int row = FrameRow(Player.legFrame);
        if ((uint)row >= NearShin.Length) row = 0;
        int x = (near ? NearShin : FarShin)[row];
        int y = Raised(row) ? 40 : 42;
        if (Player.legs > 0 && Player.legs < TextureAssets.ArmorLeg.Length
            && TextureAssets.ArmorLeg[Player.legs] is { IsLoaded: true } armor
            && FindSprite(d.DrawDataCache, armor.Value, out var part, out var rect)
            && rect.Width == 40 && rect.Height == 56)
            return OnSprite(part, rect, new Vector2(x, y));
        return center + Player.legPosition + Offset(x - 20, y - 31).RotatedBy(Player.legRotation);
    }

    // Слой между поясом и шеей. Рука, оружие и щит естественно перекрывают снаряжение.
    internal void DrawFittings(ref PlayerDrawSet d)
    {
        if (!CanDress(d) || visible == 0 || d.isSleeping) return;
        var q = d.DrawDataCache;
        var flip = d.playerEffect;
        Vector2 center = (d.Position + Player.Size * .5f - Main.screenPosition).Floor();
        Vector2 body = Torso(center) + Vector2.UnitY * d.torsoOffset;
        int tick = (int)(Main.GameUpdateCount % 172800);
        int frame = tick / 6 % 8;
        Relic heart = Select(visible, Branch.Pulse);
        Relic bell = Select(visible, Branch.Bell);
        // Обе части занимают одно крепление. При совместном ношении показываем
        // Корпус, пока он видим. Отдельно надетый язычок сохраняет свою модель.
        if (bell == Relic.None) bell = Select(visible, Branch.Clapper);
        Relic book = Select(visible, Branch.Book);
        if (!d.isSitting && !Player.mount.Active && !Player.wearsRobe)
        {
            if (heart == Relic.BarkSplinter)
            {
                Vector2 pin = Shin(d, center, true);
                Wear(q, Trim.Band, 0, pin, flip, heart, d.colorArmorLegs, Player.legRotation);
                Wear(q, Trim.Bark, frame, pin, flip, heart, d.colorArmorLegs, Player.legRotation);
            }
            if (bell is Relic.RustClapper or Relic.BellShell or Relic.StillBell or Relic.SilentClapper)
            {
                Vector2 pin = Shin(d, center, false);
                Trim style = bell switch
                {
                    Relic.BellShell or Relic.StillBell => Trim.Bronze,
                    Relic.RustClapper => Trim.Rust,
                    _ => Trim.Gold
                };
                float sway = .34f * MathF.Sin(tick * .056f) - bellSwing;
                int tilt = Math.Clamp((int)MathF.Round(3.5f + 3.5f * sway), 0, 7);
                Wear(q, Trim.Band, 0, pin, flip, bell, d.colorArmorLegs, Player.legRotation);
                Wear(q, style, tilt, pin, flip, bell, d.colorArmorLegs, Player.legRotation);
                // У собранного Колокола поверх бронзы видны золотой обод и бирюзовый язычок.
                // Обе части используют один кадр качания, точку крепления и краситель.
                if (bell == Relic.StillBell)
                    Wear(q, Trim.Gold, tilt, pin, flip, bell, d.colorArmorLegs, Player.legRotation);
            }
        }
        if (heart == Relic.PulseRoot)
            Wear(q, Trim.Belt, frame, body + Offset(0, 5), flip, heart, d.colorArmorBody, Player.bodyRotation);
        if (heart == Relic.HollowHeart)
            Wear(q, Trim.Cord, frame, body + Offset(0, -3), flip, heart, d.colorArmorBody, Player.bodyRotation);

        // Если видны оба предмета, камень уже вставлен в щит. Отдельная подвеска
        // крепится на груди и повторяет поворот тела, направление и гравитацию.
        if (VisibleLeader(Relic.WispPendant))
        {
            Vector2 pin = body + Offset(4, -3).RotatedBy(Player.bodyRotation);
            Pair(q, Folder(Relic.WispPendant) + "/Wear/Charm", 14, 16, tick / 4,
                pin, flip, Dyes[(int)Relic.WispPendant], rotation: Player.bodyRotation,
                lighting: d.colorArmorBody);
        }

        if (book is Relic.DeadDiary or Relic.ErasedLedger)
        {
            // Ремешок закреплён на поясе. Книжка вращается вокруг верхнего края, а не вокруг центра.
            Vector2 loop = body + Offset(-7, 5);
            Wear(q, Trim.Loop, 0, loop, flip, book, d.colorArmorBody);
            float angle = bookSwing * Player.direction * Player.gravDir;
            float lift = MathF.Round(bookLift);
            Vector2 at = loop + Offset(0, 8 - lift).RotatedBy(angle);
            int row = book == Relic.DeadDiary ? 3 : 4;
            Pair(q, Shared + "Fasteners", 20, 20, row * Cycle + tick / 3 % Cycle,
                at, flip, Dyes[(int)book], rotation: angle, lighting: d.colorArmorBody);
        }
    }

}

public sealed class RelicClothingLayer : PlayerDrawLayer
{
    public override Position GetDefaultPosition() => new Between(PlayerDrawLayers.WaistAcc, PlayerDrawLayers.NeckAcc);
    protected override void Draw(ref PlayerDrawSet d) => d.drawPlayer.GetModPlayer<RelicPlayer>().DrawFittings(ref d);
}

public sealed class RelicHoodLayer : PlayerDrawLayer
{
    public override Position GetDefaultPosition() => new Between(PlayerDrawLayers.Head, PlayerDrawLayers.MountFront);
    protected override void Draw(ref PlayerDrawSet d) => d.drawPlayer.GetModPlayer<RelicPlayer>().DrawNeckCloth(ref d);
}
