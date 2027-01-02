using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace gegwdwdw.Content.Items.Armor;

public sealed class WhisperHoodAnimation : ModPlayer
{
    private static Asset<Texture2D> fabric;
    private const int FrameWidth = 40;
    private const int Cycle = WhisperHelmet.FrameCount * WhisperHelmet.FrameTicks;
    private float extraTicks;

    public override void Load()
    {
        if (!Main.dedServ)
            fabric = ModContent.Request<Texture2D>($"{Mod.Name}/Content/Items/Armor/WhisperHelmet_Flow");
    }

    public override void Unload() => fabric = null;

    // На бегу волна идёт быстрее. Накапливаем только прибавку к общему времени:
    // при остановке фаза сохраняется, а копии персонажа не ускоряют анимацию.
    public override void PostUpdate()
    {
        if (Main.dedServ || Player.head <= 0 ||
            Player.head != EquipLoader.GetEquipSlot(Mod, nameof(WhisperHelmet), EquipType.Head)) return;

        extraTicks = (extraTicks + Math.Min(1f, Math.Abs(Player.velocity.X) / 6f)) % Cycle;
    }

    public override void TransformDrawData(ref PlayerDrawSet drawInfo)
    {
        int slot = drawInfo.drawPlayer.head;
        if (fabric == null || !fabric.IsLoaded || slot <= 0 ||
            slot != EquipLoader.GetEquipSlot(Mod, nameof(WhisperHelmet), EquipType.Head)) return;

        var helmet = TextureAssets.ArmorHead[slot];
        if (helmet == null || !helmet.IsLoaded) return;
        int tick = (int)(Main.GameUpdateCount % Cycle) + (int)extraTicks;
        int column = tick / WhisperHelmet.FrameTicks % WhisperHelmet.FrameCount;

        // Столбец задаёт изгиб ткани, строку и обрезку кадра оставляем игре.
        // Сохраняются повороты, красители, отражение и прозрачность режима духа.
        var cache = drawInfo.DrawDataCache;
        for (int i = cache.Count - 1; i >= 0; i--)
        {
            DrawData part = cache[i];
            if (part.texture != helmet.Value || part.sourceRect is not Rectangle frame ||
                frame.Width != FrameWidth || frame.X != 0) continue;

            frame.X = column * FrameWidth;
            part.texture = fabric.Value;
            part.sourceRect = frame;
            cache[i] = part;
        }
    }
}
