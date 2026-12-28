using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using static gegwdwdw.PendulumRules;
using static System.MathF;

namespace gegwdwdw;

public sealed partial class PendulumPlayer
{
    // Локальный звон из исходного мода и короткий разлёт искр. Здесь нет атак или сетевых снарядов.
    private void Burst(bool opening)
    {
        if (Main.dedServ || Main.gameMenu) return;
        if (opening)
            SoundEngine.PlaySound(new SoundStyle("gegwdwdw/Relics/Sounds/Requiem")
                { Volume = .82f, Pitch = -.5f, MaxInstances = 2 }, Player.Center);
        if (!Player.GetModPlayer<RelicPlayer>().Shows(Relic.TemplePendulum)) return;
        for (int i=0;i<24;i++)
        {
            Vector2 ray = (i*MathHelper.TwoPi/24).ToRotationVector2();
            Vector2 v = opening ? ray * Main.rand.NextFloat(1.7f,4f) :
                new Vector2(ray.X*.75f,Main.rand.NextFloat(-1.6f,.2f));
            var dust = Dust.NewDustPerfect(Player.Center+ray*(opening ? 16 : 54),
                DustID.TintableDustLighted,v,30,opening && i%3==0 ? Color.Aquamarine : Color.Gold,1.05f);
            dust.noGravity = true;
        }
    }
}

internal sealed partial class HourArt
{
    // Время вычисляется из того же счётчика, который управляет боем.
    internal static void DrawWorld(List<DrawData> queue, Vector2 center, int left, float gravity) =>
        Get(Main.spriteBatch).PaintWorld(queue, center, left, gravity);

    private void PaintWorld(List<DrawData> q, Vector2 center, int left, float gravity)
    {
        int age = Duration-left;
        float t = (float)age/Duration;
        float last = Math.Clamp(1-left/120f,0f,1f);
        float start = Math.Clamp(age/30f,0f,1f);
        float turn = age*.033f + 4f*last*last;
        float sweep = MathHelper.TwoPi*(1-Pow(1-start,3));
        float zoom = .72f + .28f*start + .14f*Sin(start*PI);
        Vector2 hub = center-new Vector2(0,gravity*7);
        Color tint = Color.Lerp(Color.White,new Color(255,87,108),t);
        Color jewel = Color.Lerp(Sea,Ruby,t);
        Color flare = new Color(jewel.R,jewel.G,jewel.B,(byte)0);
        float strength = .73f + .14f*last*Sin(age*.42f);
        // В последнюю пятую долю секунды механизм замирает и растворяется перед вспышкой пыли.
        float exit = Min(1f, left/12f);
        if (exit<1) turn = (Duration-12)*.033f+4f*.9f*.9f;

        // Масштаб применяется только к конечным спрайтам. Мировые координаты и длины
        // не попадают в масштаб, поэтому ни одна деталь не растягивается через экран.
        void Put(Texture2D tex, Vector2 at, Color color, float angle=0, float size=1, int pivot=-1)
        {
            var origin = new Vector2(tex.Width/2f, pivot<0 ? tex.Height/2f : pivot);
            q.Add(new DrawData(tex,at.Floor(),tex.Bounds,color*exit,angle,origin,size,SpriteEffects.None,0));
        }

        // Рваные концы четырёх цепей расходятся от края оправы при запуске.
        if (age<30)
        {
            for (int i=0;i<4;i++)
            for (int j=0;j<5;j++)
            {
                float a = PI/4 + PI/2*i + start*start*(j-2)*.24f;
                Vector2 pos = hub+a.ToRotationVector2()*(22+j*8+start*42);
                Put(link,pos,Color.White*(1-start),a+PI/2+start*j);
            }
        }

        // Начальное резкое вращение против часовой стрелки замедляется до обычного хода.
        Put(dial,hub,tint*strength,0,zoom);
        Put(hand,hub,tint*.94f,-sweep-turn*.35f,.7f*zoom,48);
        Put(hand,hub,Color.White*.92f,-2*sweep-turn-1.6f,zoom,48);
        Put(light,hub,flare*.46f,0,1.7f);

        // Подвес состоит из восьми коротких звеньев и груза. При перевёрнутой гравитации
        // меняется направление подвеса, но циферблат и цифры остаются читаемыми.
        float swing = .88f*Sin(age*.069f+last*last*4)*exit;
        Vector2 axis = new(Sin(swing),Cos(swing)*gravity);
        for (int i=1;i<=8;i++)
            Put(link,hub+axis*(i*6),tint*.92f,-swing*gravity,.78f);
        Vector2 end = hub + axis*55;
        Put(light,end,flare*.72f,0,1.45f);
        Put(weight,end,tint,-swing*gravity);
        Put(shard,end,jewel,-swing*gravity,.68f);

        // Восемь фрагментов, по одному на каждую полную или неполную секунду.
        int pieces = (left+59)/60;
        for (int i=0;i<pieces;i++)
        {
            float a = i*PI/4+turn*.42f;
            float radius = 70*zoom+2*Sin(turn*2+i);
            Vector2 point = hub+a.ToRotationVector2()*radius;
            float fade = i==pieces-1 ? Math.Min(1f,(left-i*60)/12f) : 1f;
            Put(light,point,flare*(fade*.48f),0,1.05f);
            Put(shard,point,jewel*fade,a+PI/2,.84f);
            Put(shard,point,Color.White*(fade*.95f),a+PI/2,.4f);
        }

        // Последние две секунды стекло трескается от края к центру.
        for (int i=0;i<5 && last>i*.18f;i++)
        {
            float a = i*MathHelper.TwoPi/5+.3f;
            Put(fracture,hub+a.ToRotationVector2()*44,new Color(255,174,157)*Min(1,(last-i*.18f)*6),a+PI/2);
        }
    }
}
