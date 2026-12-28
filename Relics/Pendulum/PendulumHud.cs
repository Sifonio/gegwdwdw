using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader.UI;
using static gegwdwdw.PendulumRules;
using static System.MathF;

namespace gegwdwdw;

internal sealed partial class HourArt
{
    // Показываем символ цены в обычном списке дебаффов. Оставшееся время рисует сама игра.
    internal static void DrawDebuff(SpriteBatch batch, Vector2 position, Color tint) =>
        batch.Draw(Get(batch).price, position, tint);

    // Положение привязано к той же шкале, которая уже учитывает карту и ширину экрана.
    // Отдельная проверка нужна, чтобы часы работали и без брони Режима Духа.
    internal static void DrawHud(SpriteBatch batch, Player player, Point anchor)
    {
        var hour = player.GetModPlayer<PendulumPlayer>();
        if (!player.GetModPlayer<RelicPlayer>().Wears(Relic.TemplePendulum) && hour.Ready) return;
        var center = new Vector2(anchor.X-51, anchor.Y+SpiritMeter.Height/2);
        bool blocked = player.GetModPlayer<PhasePlayer>().Clock.Active;
        var art = Get(batch);
        art.PaintWatch(batch, center, hour, blocked);

        // Постоянных надписей нет. Название, кнопка и числовой таймер появляются под курсором.
        if (Vector2.DistanceSquared(center, new Vector2(Main.mouseX,Main.mouseY)) <= 24*24)
            UICommon.TooltipMouseText(Text("Title", Binding()) + "\n" + hour.Status() + "\n" + Summary);
    }

    private void PaintWatch(SpriteBatch batch, Vector2 c, PendulumPlayer hour, bool blocked)
    {
        // При запуске камни гаснут по одному в секунду, при восстановлении загораются по кругу.
        float part = hour.Active ? (float)hour.ActiveLeft/Duration : 1f-(float)hour.CooldownLeft/Recovery;
        float beat = .5f+.5f*Sin((float)(Main.GameUpdateCount%3600)*.09f);
        Color gem = blocked ? Color.SlateGray : hour.Active ? Ruby : hour.Ready ? Sea : new Color(166,154,255);
        if (!blocked && (hour.Active || hour.Ready))
            batch.Draw(light, c, null, gem*(.38f+.25f*beat),0,new Vector2(16),2.6f,SpriteEffects.None,0);
        batch.Draw(watch,c,null,blocked ? Color.Gray : Color.White,0,new Vector2(22,26),1,SpriteEffects.None,0);
        for (int i=0;i<8;i++)
        {
            Vector2 point=c+(i*MathHelper.PiOver4-MathHelper.PiOver2).ToRotationVector2()*17;
            batch.Draw(shard,point.Floor(),null,i<part*8 ? gem : Ink,i*MathHelper.PiOver4,
                new Vector2(6,10),.35f,SpriteEffects.None,0);
        }
        // При готовности стрелка чуть покачивается. Во время действия движется в обратную сторону.
        float angle = hour.Ready ? (beat-.5f)*.42f : part*MathHelper.TwoPi;
        batch.Draw(hand,c,null,Color.White,angle,new Vector2(6,48),.29f,SpriteEffects.None,0);
        batch.Draw(hand,c,null,gem,-angle*.5f-1.08f,new Vector2(6,48),.20f,SpriteEffects.None,0);
        batch.Draw(shard,c,null,gem,0,new Vector2(6,10),.56f,SpriteEffects.None,0);
        if (hour.Ready && !blocked)
            batch.Draw(light,c,null,new Color(142,255,255,0)*(.38f+.25f*beat),0,new Vector2(16),.75f,SpriteEffects.None,0);
    }
}
