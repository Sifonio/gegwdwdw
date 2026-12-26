using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;
using gegwdwdw.Content.Items.Armor;

namespace gegwdwdw.Common;

public sealed class EchoGlowPlayer : ModPlayer
{
    public override void TransformDrawData(ref PlayerDrawSet drawInfo)
    {
        Player player = drawInfo.drawPlayer;
        if (Main.dedServ || player.invis || drawInfo.shadow != 0f)
            return;

        // Проверяем видимые слоты. Декоративная броня может перекрывать боевую.
        if (player.head != ModContent.GetInstance<EchoHood>().Item.headSlot
            && player.body != ModContent.GetInstance<EchoMantle>().Item.bodySlot
            && player.legs != ModContent.GetInstance<EchoGreaves>().Item.legSlot)
            return;

        var system = ModContent.GetInstance<EchoArmorSystem>();
        var layers = drawInfo.DrawDataCache;
        // Идём с конца, чтобы вставки не меняли индексы ещё не обработанных слоёв.
        for (int i = layers.Count - 1; i >= 0; i--)
        {
            DrawData glow = layers[i];
            if (glow.texture == null || glow.color.A == 0
                || !system.TryGetWornGlow(glow.texture, out var mask))
                continue;

            // Копия DrawData сохраняет кадр, наклон, отражение и краситель.
            // Это работает и для отдельных частей рук на общей текстуре Body.
            glow.texture = mask.Value;
            glow.color = Color.White * (glow.color.A / 255f);
            layers.Insert(i + 1, glow);

            // Сохраняем порядок отрисовки снаряда, который игрок держит в руках.
            if (drawInfo.projectileDrawPosition > i)
                drawInfo.projectileDrawPosition++;
        }
    }
}